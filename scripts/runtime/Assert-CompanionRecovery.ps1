# What a companion's death and the party's rest must show (cavalier-plans/recovery-*.json). A rest counts only as the game's own party rest that came to
# its end; a companion counts as recovered only if this rest brought back the very animal that lay finally dead before it, and it stayed up.
# The stock companion that dies and rests beside Mounted Combat's own animal in one run is held to the same rules by the same lines.
$script:RecoveryAreas = @{ field = '15204920895b4c54a9ac88c58cff10bf'; olegs = 'ead426a6c23d39548a670ee515d77df4' }
# And where a run begins, with the door by which the driver enters each of the three.
$script:RecoveryPlaces = @{ home = 'c49315fe499f0e5468af6f19242499a2'; field = $script:RecoveryAreas.field; olegs = $script:RecoveryAreas.olegs }
$script:RecoveryDoors = @{ home = '43c280d4c00933545a3ae91372f4efda'; field = '929dc89f0dcb5124aafb0b6dd933034f'; olegs = 'fd225a93828d26449803a4847947f8c1' }
$script:RecoveryKeeps = @('id','blueprint','name','customName','portrait','level','experience','features','equipment','master','pet','petsOfMaster')

$script:RecoveryDisabled = @('Paralyzed','DeathDoor','Petrified','Prone','Sleeping','CantMove','Stunned','Helpless','CantAct','Unconscious','CanNotAttack','MovementBan','Cowering')

# A number that was written down. PowerShell makes a zero of what is not there, so no record is counted with before this.
function Test-RecoveryNumber($Value) { return (Test-KmcPlanNumber $Value) -and -not [double]::IsNaN([double]$Value) -and -not [double]::IsInfinity([double]$Value) }
# A place: three numbers.
function Test-RecoveryPlace($Value) { return $Value -is [array] -and $Value.Count -eq 3 -and -not @($Value | Where-Object { -not (Test-RecoveryNumber $_) }).Count }
function Get-RecoveryApart($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A[0] - [double]$B[0], 2) + [Math]::Pow([double]$A[2] - [double]$B[2], 2)) }
# What a camp says of the clock and the rations, before it is counted with.
function Assert-RecoveryMeasured($Result, [string]$Camp) {
    foreach ($field in 'gameHoursBefore','gameHoursAfter') { if (-not (Test-RecoveryNumber (Get-KmcPlanField $Result $field))) { throw "$Camp does not say what time it was ($field)." } }
    if ([string]$Result.at -cne 'field') { return }
    foreach ($field in 'needed','before','after') { $of = Get-KmcPlanField (Get-KmcPlanField $Result 'rations') $field; if (-not (Test-KmcPlanInteger $of) -or $of -lt 0) { throw "$Camp does not say how many rations there were ($field)." } }
}

# One look at one unit. A companion's look carries its owner's of the same moment (field 'owner'), where one was taken.
function Get-RecoveryLife($Rows, [string]$Unit, [string]$What) {
    $life = Get-KmcPlanField $Rows $Unit
    if ($null -eq $life -or $life -isnot [pscustomobject]) { throw "$What says nothing of $Unit." }
    if ((Get-KmcPlanField $life 'missing') -eq $true) { throw "$What finds $Unit gone from the world." }
    foreach ($field in 'conscious','dead','finallyDead','deathDoor','controllable','inGame','inState','view','isPet','party','listed','awake') { if ((Get-KmcPlanField $life $field) -isnot [bool]) { throw "$What does not say of $Unit whether it is '$field'." } }
    foreach ($field in 'n','frame','hp','damage','nonLethal','maxHp','constitution','negativeLevels','resurrectOnRest','level','experience','attributeDamage','attributeDrain') { if (-not (Test-KmcPlanInteger (Get-KmcPlanField $life $field))) { throw "$What has no '$field' of $Unit." } }
    if (-not (Test-RecoveryNumber (Get-KmcPlanField $life 'seconds'))) { throw "$What has no 'seconds' of $Unit." }
    if ($Unit -clike '*Mount') { $life | Add-Member -NotePropertyName owner -NotePropertyValue (Get-KmcPlanField $Rows ($Unit -creplace 'Mount$', '')) -Force }
    return $life
}
function Get-RecoverySeen($Run, [string]$Step, [string]$Unit) { return Get-RecoveryLife (Get-KmcPlanRow $Run $Step).result.life $Unit $Step }
# The size one look found the animal in. The size it was bound with is of its owner's first level, before any lasting growth.
function Get-RecoverySize($Run, [string]$Step, [string]$Unit) {
    $seen = @(@((Get-KmcPlanRow $Run $Step).result.units) | Where-Object { [string](Get-KmcPlanField $_ 'unit') -ceq $Unit })
    if ($seen.Count -ne 1 -or (Get-KmcPlanField $seen[0] 'size') -isnot [string] -or -not $seen[0].size) { throw "$Step does not say what size $Unit is." }
    return [string]$seen[0].size
}
# The run as it was before a retraining: the companion the rider had then under the companion's name. The record names the one he has at the end.
function Get-RecoveryBefore($Run, [string]$Retrain) {
    $row = Get-KmcPlanRow $Run $Retrain; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq $Retrain })[0]; $pet = [string]$want.actor + 'Mount'
    $ids = @(Get-KmcPlanField $row.result 'mount'); if ($ids.Count -ne 2 -or @($ids | Where-Object { $_ -isnot [string] -or -not $_ }).Count) { throw "$Retrain does not name the companion before it and the one after it." }
    if ([string]$ids[1] -cne [string]$Run.units.$pet.id) { throw "$Retrain ends with another companion than the rider has at the end of the run." }
    # The game's retraining sends the old animal away and grants a new one; the same animal kept is another outcome, and no answer to this question.
    if ([string]$ids[0] -ceq [string]$ids[1]) { throw "$Retrain kept the companion the rider had: nothing was granted anew." }
    $units = [ordered]@{}; foreach ($one in $Run.units.PSObject.Properties) { $units[$one.Name] = $one.Value }
    $old = [ordered]@{}; foreach ($one in $Run.units.$pet.PSObject.Properties) { $old[$one.Name] = $one.Value }; $old.id = [string]$ids[0]; $units[$pet] = [pscustomobject]$old
    $then = [ordered]@{}; foreach ($one in $Run.PSObject.Properties) { $then[$one.Name] = $one.Value }; $then.units = [pscustomobject]$units
    return [pscustomobject]$then
}
function Get-RecoveryKeep($Life) { return ConvertTo-Json -Compress -Depth 4 -InputObject @(foreach ($field in $script:RecoveryKeeps) { ,@($field, (Get-KmcPlanField $Life $field)) }) }

# The same one animal of the same owner, with everything it is and wears. Its buffs are not compared: a rest and a death end some of them by the game's rules.
function Assert-RecoverySameAnimal($Before, $After, [string]$What) {
    foreach ($field in $script:RecoveryKeeps) {
        $was = ConvertTo-Json -Compress -Depth 4 -InputObject @(Get-KmcPlanField $Before $field); $is = ConvertTo-Json -Compress -Depth 4 -InputObject @(Get-KmcPlanField $After $field)
        if ($was -cne $is) { throw "$What changed its ${field}: $was became $is." }
    }
}
# Alive, on its feet, in the world and in the game's rosters, able to act, its player's to command, and its living owner's only companion: each knows the other.
# -New: an animal that came into the world this very moment. The game lists who is awake once a tick (SleepingUnitsController), so it may not stand on that list yet.
function Assert-RecoveryAlive($Run, $Life, [string]$Unit, [string]$What, [switch]$New) {
    if ($Life.conscious -ne $true -or $Life.dead -ne $false -or $Life.finallyDead -ne $false -or [string]$Life.life -cne 'Conscious' -or $Life.hp -lt 1) { throw "$What is $($Life.life) with $($Life.hp) hit points (finally dead: $($Life.finallyDead))." }
    if ($Life.inGame -ne $true -or $Life.inState -ne $true -or $Life.view -ne $true -or (Get-KmcPlanField $Life 'hidden') -ne $false) { throw "$What is not in the world." }
    if ($Life.listed -ne $true -or $Life.party -ne $true) { throw "$What is not among the party's characters." }
    $held = @(Get-KmcPlanField $Life 'conditions' | Where-Object { $script:RecoveryDisabled -ccontains [string]$_ })
    if ($held.Count -or ($Life.awake -ne $true -and -not ($New -and $Life.awake -is [bool]))) { throw "$What lives but cannot act ($($held -join ', '), awake: $($Life.awake))." }
    $master = [string]$Run.units.($Unit -creplace 'Mount$', '').id; $owner = Get-KmcPlanField $Life 'owner'
    if ([string]$Life.id -cne [string]$Run.units.$Unit.id -or $Life.isPet -ne $true -or [string]$Life.master -cne $master -or @($Life.petsOfMaster).Count -ne 1 -or [string]@($Life.petsOfMaster)[0] -cne [string]$Life.id) { throw "$What is not its owner's one companion." }
    if ($null -eq $owner -or (Get-KmcPlanField $owner 'missing') -eq $true -or [string]$owner.id -cne $master) { throw "$What has no owner beside it." }
    if ([string]$owner.pet -cne [string]$Life.id) { throw "The owner of $Unit does not know it any more: $What." }
    if ($owner.conscious -ne $true -or $owner.dead -ne $false -or $owner.party -ne $true) { throw "$What has an owner who is $($owner.life)." }
    if ($Life.controllable -ne $true) { throw "$What is not the player's to command." }
}
function Assert-RecoveryLying($Life, [string]$What) {
    if ($Life.dead -ne $true -or $Life.finallyDead -ne $true -or $Life.conscious -ne $false -or [string]$Life.life -cne 'Dead') { throw "$What does not lie finally dead: $($Life.life), finally dead $($Life.finallyDead)." }
}

# Both of a pair as one look inside the game's own call found them (the record's 'is' and 'other'): the companion under its owner's name, the owner with it,
# and the owner awake. A look that is missing or failed is no evidence, whatever later looks say.
function Assert-RecoveryPair($Run, $Is, $Other, [string]$Unit, [string]$What, [bool]$OwnerAwake = $true) {
    $owner = $Unit -creplace 'Mount$', ''
    foreach ($look in @(@($Is, $Unit), @($Other, $owner))) {
        if ($look[0] -isnot [pscustomobject]) { throw "$What does not show $($look[1])." }
        if ($null -ne (Get-KmcPlanField $look[0] 'fault')) { throw "$What could not read $($look[1]): $($look[0].fault)." }
        if ([string](Get-KmcPlanField $look[0] 'id') -cne [string]$Run.units.($look[1]).id) { throw "$What shows another than $($look[1])." }
        foreach ($field in 'conscious','dead','finallyDead','isPet','party','listed') { if ((Get-KmcPlanField $look[0] $field) -isnot [bool]) { throw "$What does not say of $($look[1]) whether it is '$field'." } }
    }
    if ($Is.isPet -ne $true -or [string](Get-KmcPlanField $Is 'master') -cne [string]$Other.id) { throw "$What finds $Unit without its owner." }
    if ([string](Get-KmcPlanField $Other 'pet') -cne [string]$Is.id) { throw "$What finds an owner who does not know $Unit." }
    if ($Is.listed -ne $true -or $Is.party -ne $true -or $Other.party -ne $true) { throw "$What finds $Unit or its owner outside the party." }
    if ($OwnerAwake -and ($Other.conscious -ne $true -or $Other.dead -ne $false)) { throw "$What finds the owner of $Unit $(Get-KmcPlanField $Other 'life')." }
}

# The death settings the plan declared were the effective ones, and the game itself says the same wherever it is asked: in every attack roll and as each camp begins, also one that is closed again.
function Assert-RecoveryPolicy($Run, [string]$Step, [bool]$TrueDeath, [bool]$Door) {
    $held = (Get-KmcPlanRow $Run $Step).result.policy.effective
    if ($held.trueDeath -ne $TrueDeath -or $held.deathDoorCondition -ne $Door) { throw "$Step did not hold the declared death settings." }
    foreach ($roll in @(Get-KmcPlanField $Run 'events')) { if ($null -eq $roll -or [string]$roll.k -cne 'roll') { continue }; $says = Get-KmcPlanField (Get-KmcPlanField $roll 'calculation') 'trueDeath'
        if ($says -isnot [bool] -or $says -ne $TrueDeath) { throw "The attack of $($roll.by) in frame $($roll.f) was made with permanent death '$says', and the plan declares $TrueDeath." } }
    foreach ($row in @($Run.steps)) { if ([string]$row.do -cne 'camp') { continue }; $rule = Get-KmcPlanField $row.result 'difficulty'
        foreach ($one in @('trueDeath',$TrueDeath,'permanent death'), @('deathDoor',$Door,"Death's Door")) { $says = Get-KmcPlanField $rule $one[0]; if ($says -isnot [bool] -or $says -ne $one[1]) { throw "$($row.id) began with $($one[2]) '$says', and the plan declares $($one[1])." } } }
}

# The one ordered record of the lives (CompanionRecoveryLog.cs): whole, unbroken and without a fault of its own.
function Get-RecoveryLog($Run) {
    $log = Get-KmcPlanField $Run 'life'
    if ($null -eq $log -or $log.rows -isnot [array]) { throw 'The run keeps no record of the lives.' }
    if ($log.overflow -ne $false -or $null -ne (Get-KmcPlanField $log 'fault')) { throw "The record of the lives is cut or faulted ($(Get-KmcPlanField $log 'fault'))." }
    $n = 0; $f = 0
    foreach ($row in $log.rows) { $n++; if ($row.n -ne $n -or $row.f -lt $f) { throw "The record of the lives is out of order at row $n." }; $f = $row.f }
    return ,$log.rows
}
function Select-RecoveryRows($Rows, [string]$Kind, [string]$Unit = '', [int]$After = 0, [int]$Until = [int]::MaxValue) {
    return @($Rows | Where-Object { [string]$_.k -ceq $Kind -and $_.n -gt $After -and $_.n -le $Until -and (-not $Unit -or [string](Get-KmcPlanField $_ 'unit') -ceq $Unit) })
}
# Who lies finally dead when this rest begins: whom the plan has killed since the rest before it, or who lay so in the save it loaded.
# Giving a unit class levels, the game applies its rest rule to that one unit (AddClassLevels, LevelUpController: RestController.ApplyRest): spells, resources and
# fatigue, no hit point and no revival. So a declared level-up may leave one such row for each of the two it levels, if that one is alive; nothing else is a rest there.
# A companion also takes the levels its owner's rank allows when an area loads (AddPet.OnAreaDidLoad): one such row in a journey, if the journey itself shows
# this one animal alive before and after it and higher in level afterwards.
function Test-RecoveryLevelRest($Run, $Log, $Row) {
    $step = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$Row.step -and [string]$_.do -cin 'levelUp','travel' }); $unit = [string](Get-KmcPlanField $Row 'unit')
    if ([string]$Row.k -cne 'rest' -or $step.Count -ne 1) { return $false }
    if ([string]$step[0].do -ceq 'travel') {
        if ($unit -cnotlike '*Mount') { return $false }
        $journey = (Get-KmcPlanRow $Run ([string]$Row.step)).result; $was = Get-KmcPlanField (Get-KmcPlanField $journey 'before') $unit; $now = Get-KmcPlanField (Get-KmcPlanField $journey 'after') $unit
        foreach ($look in $was, $now) { if ($look -isnot [pscustomobject] -or [string]$look.id -cne [string]$Run.units.$unit.id -or $look.conscious -ne $true -or $look.finallyDead -ne $false -or -not (Test-KmcPlanInteger $look.level)) { return $false } }
        if ([string](Get-KmcPlanField $Row 'id') -cne [string]$now.id -or $now.level -le $was.level) { return $false }
    }
    elseif (@([string]$step[0].actor, ([string]$step[0].actor + 'Mount')) -cnotcontains $unit) { return $false }
    $is = Get-KmcPlanField $Row 'is'; if ($null -eq $is -or $is.conscious -ne $true -or $is.finallyDead -ne $false -or (Get-RecoveryFallen $Run ([string]$Row.step)).Contains($unit)) { return $false }
    return @($Log | Where-Object { [string]$_.step -ceq [string]$Row.step -and [string]$_.k -ceq 'rest' -and [string]$_.unit -ceq $unit }).Count -eq 1
}
# Animals whose owner lost them before this rest, by the name the plan had for them: nobody's companion any more, and judged apart (Assert-RecoveryFormer).
function Get-RecoveryReleased($Run, [string]$Camp) {
    $gone = [ordered]@{}
    foreach ($step in $Run.plan.steps) {
        if ([string]$step.id -ceq $Camp) { break }
        if ([string]$step.do -cne 'inject' -or -not (Get-KmcPlanField $step 'remove')) { continue }
        $id = Get-KmcPlanField (Get-KmcPlanRow $Run ([string]$step.id)).result 'released'; if ($null -ne $id) { $gone[[string]$step.unit + 'Mount'] = [string]$id }
    }
    return $gone
}
function Get-RecoveryFallen($Run, [string]$Camp) {
    $fallen = [ordered]@{}; $permanent = $false; $door = $false; $once = @{}   # With Death's Door only the second death between two rests is final.
    foreach ($unit in @(Get-KmcPlanField $Run 'loadedDead')) { if ($unit) { $fallen[[string]$unit] = 'load' } }
    foreach ($step in $Run.plan.steps) {
        if ([string]$step.id -ceq $Camp) { return $fallen }
        if ([string]$step.do -ceq 'policy') { $permanent = [string](Get-KmcPlanField $step 'death') -cin 'permanent','door'; $door = [string](Get-KmcPlanField $step 'death') -ceq 'door' }
        elseif ([string]$step.do -ceq 'camp') { if ((Get-KmcPlanField $step 'cancel') -ne $true) { $fallen = [ordered]@{}; $once = @{} } }   # A camp that was closed again is no rest.
        elseif ([string]$step.do -ceq 'retrain') { $fallen.Remove([string]$step.actor + 'Mount') }   # The game sends the old animal away and grants another.
        elseif ([string]$step.do -ceq 'inject' -and (Get-KmcPlanField $step 'remove')) { if ((Get-RecoveryReleased $Run $Camp).Contains([string]$step.unit + 'Mount')) { $fallen.Remove([string]$step.unit + 'Mount') } }
        elseif ((Get-KmcPlanField $step 'kills') -eq $true -and $permanent) {
            $dies = [string]$(if ($step.do -ceq 'inject') { $step.unit } else { $step.target }); if ($dies -clike 's-*') { continue }; if ($door -and -not $once[$dies]) { $once[$dies] = $true } else { $fallen[$dies] = [string]$step.id }
        }
    }
    throw "The plan has no rest $Camp."
}

# The blow that killed one unit, followed from the hostile's order to the death. The last damage to the unit in the step is that hostile's own, by an attack it
# was ordered to make and whose roll hit; the unit lived with the hit points before that damage and not with those after it (the game's threshold: its
# constitution below zero); and the game's life controller called it dead in the same frame, right after, with no other change of its life in the step.
# A hit that left it alive beside a death of another cause is no such blow. -Rider: who sat on it when the attack met its armor, by the roll's own look at
# the pair; without it nobody did.
function Assert-RecoveryBlow($Run, [string]$Step, [string]$Unit, [string]$By, $Dead, [string]$Rider = '') {
    $id = [string]$Run.units.$Unit.id
    $deals = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'deal' -and [string]$_.to -ceq $Unit -and -not $_.fake } | Sort-Object n)
    if ($deals.Count -lt 1 -or [string]$deals[-1].by -cne $By -or [int]$deals[-1].roll -eq 0 -or [int]$deals[-1].damage -lt 1) { throw "$Step holds no blow of $By that hurt $Unit." }
    $last = $deals[-1]; if (-not (Test-KmcPlanInteger (Get-KmcPlanField $last 'hp')) -or -not (Test-KmcPlanInteger $Dead.constitution) -or $Dead.constitution -lt 1) { throw "$Step does not say what the blow left $Unit." }
    if ($last.hp -gt -$Dead.constitution -or $last.hp + $last.damage -le -$Dead.constitution) { throw "The blow of $By in $Step took $Unit from $($last.hp + $last.damage) to $($last.hp) hit points: it did not kill it." }
    if ($Dead.hp -ne $last.hp) { throw "$Unit lies with $($Dead.hp) hit points in $Step, the blow left $($last.hp)." }
    $roll = @(Get-KmcPlanEvents $Run $Step 'roll' @{ by = $By; to = $Unit } | Where-Object { $_.id -eq $last.roll -and $_.hit -eq $true -and $_.n -lt $last.n })
    if ($roll.Count -ne 1) { throw "The death of $Unit in $Step is not the blow's: its damage belongs to no hit of $By." }
    $swing = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = $By; to = $Unit } | Where-Object { $_.id -eq $last.attack -and $_.opportunity -eq $false }); $order = @($(if ($swing.Count -eq 1) { $Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.phase -ceq 'act' -and [string]$_.unit -ceq $By -and [string]$_.to -ceq $Unit -and $_.command -eq $swing[0].order -and [string](Get-KmcPlanField $_ 'result') -ceq 'Success' } }))
    if ($swing.Count -ne 1 -or $order.Count -lt 1) { throw "The hit of $By in $Step is no attack it was ordered to make on $Unit." }
    $falls = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'life' -and [string](Get-KmcPlanField $_ 'unit') -ceq $Unit } | Sort-Object n)
    if ($falls.Count -ne 1 -or [string]$falls[0].state -cne 'Dead' -or $falls[0].n -le $last.n -or $falls[0].f -ne $last.f) { throw "$Unit did not fall dead under the blow of ${Step}: $(@($falls | ForEach-Object { "$($_.state) $($_.f - $last.f) frame(s) after it" }) -join ', ')." }
    $was = @((Get-KmcPlanRow $Run $Step).before | Where-Object { [string]$_.unit -ceq $Unit }); $foe = @((Get-KmcPlanRow $Run $Step).before | Where-Object { [string]$_.unit -ceq $By })
    if ($was.Count -ne 1 -or $foe.Count -ne 1 -or $was[0].combat -ne $true -or $foe[0].combat -ne $true -or [string]$was[0].life -cne 'Conscious') { throw "$Step does not show $Unit alive in combat with $By before the blow." }
    $sum = 0; foreach ($one in $deals) { $sum += [int]$one.damage }
    if ($was[0].hp - $sum -ne $last.hp) { throw "$Unit had $($was[0].hp) hit points before $Step, which dealt it $sum and left it $($last.hp)." }
    $on = Get-KmcPlanField $roll[0] 'around'
    if (-not $Rider) { if ($null -ne $on) { throw "$Unit carried $($on.rider) when the blow of $Step fell, which nothing says." }; return }
    if ($null -eq $on -or [string]$on.rider -cne $Rider -or [string]$on.mount -cne $id) { throw "The blow of $Step did not meet $Unit under ${Rider}: $(if ($null -eq $on) { 'nobody sat on it' } else { "$($on.rider) sat on $($on.mount)" })." }
}
# From its death (row $Since of the record of the lives) to row $Until nothing brought this one back, not for one frame: no change of its life, no attempt, no
# revival, by name or by identity, and every look the run took at it on the way finds the same animal finally dead. The looks of a journey count too.
function Assert-RecoveryStayed($Run, [string]$Unit, [int]$Since, [int]$Until, [string]$Before) {
    $id = [string]$Run.units.$Unit.id
    $log = Get-RecoveryLog $Run
    foreach ($one in $log) {
        if ($one.n -le $Since -or $one.n -gt $Until -or ([string](Get-KmcPlanField $one 'unit') -cne $Unit -and [string](Get-KmcPlanField $one 'id') -cne $id)) { continue }
        if ([string]$one.k -cin 'resurrected','try' -or ([string]$one.k -ceq 'life' -and ([string]$one.state -cne 'Dead' -or $Since))) { throw "$Unit was brought back before $Before ($($one.k) in $($one.step), row $($one.n))." }
    }
    # The dead heal nothing and lose nothing: every look of every recorded run, over a camp that was closed again too, finds the hit points and the damage of the death.
    $frame = 0; $health = $null
    foreach ($step in $Run.steps) { foreach ($name in 'killed','left','life','before','after','later','lives') {
        $looks = Get-KmcPlanField $step.result $name; if ($name -ceq 'killed') { $looks = [pscustomobject]@{ $Unit = $looks }; if ([string](Get-KmcPlanField $looks.$Unit 'id') -cne $id) { continue } }
        if ($looks -isnot [pscustomobject]) { continue }; $look = Get-KmcPlanField $looks $Unit; if ($look -isnot [pscustomobject] -or -not (Test-KmcPlanInteger (Get-KmcPlanField $look 'n')) -or $look.n -lt $Since -or $look.n -gt $Until) { continue }
        # The look before a rest is judged by the rest itself; those after its first call are no longer of this death.
        $look = Get-RecoveryLife $looks $Unit "$($step.id) ($name)"; Assert-RecoveryLying $look "$Unit in $($step.id)$(if ($name -cne 'life') { " ($name)" })"
        if ([string]$look.id -cne $id) { throw "$($step.id) ($name) shows another animal than the dead $Unit." }; if ($look.frame -lt $frame) { throw "The looks at $Unit before $Before are out of order ($($step.id))." }; $frame = $look.frame
        $is = "$($look.hp) hit points and $($look.damage) damage"; if ($null -eq $health) { $health = $is } elseif ($health -cne $is) { throw "The dead $Unit went from $health to $is before $Before ($($step.id), $name)." }
    } }
}

# One native death. By a hostile: its own blow (Assert-RecoveryBlow). The game's life controller reported the death once, in this step.
function Assert-RecoveryDeath($Run, [string]$Step, [string]$Unit, [string]$By, [bool]$Permanent = $true, [string]$Rider = '') {
    $row0 = Get-KmcPlanRow $Run $Step; $row = $row0
    $dead = Get-RecoveryLife ([pscustomobject]@{ $Unit = (Get-KmcPlanField $row.result 'killed') }) $Unit "The death in $Step"
    if ([string]$dead.id -cne [string]$Run.units.$Unit.id -or $dead.dead -ne $true) { throw "$Step did not kill $Unit." }
    if ($Permanent) { Assert-RecoveryLying $dead "$Unit after $Step" } elseif ($dead.finallyDead -ne $false) { throw "$Unit is finally dead after $Step under settings that spare it." }
    # A loading run keeps no trace of attacks and dice; its record of the lives stands for it below.
    $falls = @(if (-not (Get-KmcPlanField $Run 'loading')) { Get-KmcPlanEvents $Run $Step 'life' @{ unit = $Unit } | Where-Object { [string]$_.state -ceq 'Dead' } })
    if ($falls.Count -ne 1 -and -not (Get-KmcPlanField $Run 'loading')) { throw "$Step shows $($falls.Count) deaths of $Unit." }
    if ($By) { $mine = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]; Assert-RecoveryBlow $Run $Step $Unit $By $dead $(if (Get-KmcPlanField $mine 'unseats') { $Unit -creplace 'Mount$', '' }) }
    # The record of the lives says the same, of this unit in this step and nowhere else; nobody dies who was not declared to.
    $log = Get-RecoveryLog $Run
    $said = @(Select-RecoveryRows $log 'life' $Unit | Where-Object { [string]$_.step -ceq $Step -and [string]$_.state -ceq 'Dead' })
    if ($said.Count -ne 1 -or [string]$said[0].id -cne [string]$dead.id) { throw "The record of the lives has $($said.Count) deaths of $Unit in $Step." }
    foreach ($one in $said + @(Select-RecoveryRows $log 'finally' $Unit | Where-Object { [string]$_.step -ceq $Step })) { Assert-RecoveryPair $Run (Get-KmcPlanField $one 'is') (Get-KmcPlanField $one 'other') $Unit "The death in $Step (row $($one.n))" $false }
    if (@(Select-RecoveryRows $log 'finally' $Unit | Where-Object { [string]$_.step -ceq $Step }).Count -ne [int]$Permanent) { throw "The game did not call $Unit $(if ($Permanent) { 'finally dead' } else { 'only dead' }) in $Step." }
    foreach ($row in $log) {
        if ([string]$row.k -cne 'finally' -and -not ([string]$row.k -ceq 'life' -and [string]$row.state -ceq 'Dead') -or [string]$row.unit -clike 't-*' -or [string]$row.step -ceq 'load') { continue }
        $at = @($Run.plan.steps | Where-Object { $_.id -ceq [string]$row.step })
        if ($at.Count -ne 1 -or (Get-KmcPlanField $at[0] 'kills') -ne $true -or [string]$(if ($at[0].do -ceq 'inject') { $at[0].unit } else { $at[0].target }) -cne [string]$row.unit) { throw "$($row.unit) died in $($row.step), which declares no death of it." }
    }
    $hurt = Get-KmcPlanField $row0.result 'hurt'; $left = Get-KmcPlanField $row0.result 'left'
    foreach ($look in @(@($hurt, "The wound in $Step"), @($left, "The end of $Step"))) { $two = Get-RecoveryLife $look[0] $Unit $look[1]; if ($null -eq $two.owner -or [string]$two.owner.pet -cne [string]$two.id) { throw "$($look[1]) does not show $Unit beside its owner." } }
    # Whose rider was thrown: once, by the game's one landing check.
    $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]
    if (Get-KmcPlanField $want 'unseats') {
        if ((Get-KmcPlanField $row0.result 'unseated') -ne $true) { throw "$Step did not end the mounted pair." }
        $rider = $Unit -creplace 'Mount$', ''
        if (@(Get-KmcPlanEvents $Run $Step 'skill' @{ by = $rider } | Where-Object { [string]$_.stat -ceq 'SkillMobility' }).Count -ne 1) { throw "$Step is not one landing check of $rider." }
    }
}
# The landing of a thrown rider: safe and unhurt, or failed and hurt once by its own fall.
function Assert-RecoveryLanding($Run, [string]$Step, [string]$Rider, [bool]$Safe) {
    $check = @(Get-KmcPlanEvents $Run $Step 'skill' @{ by = $Rider } | Where-Object { [string]$_.stat -ceq 'SkillMobility' })
    if ($check.Count -ne 1 -or $check[0].passed -ne $Safe) { throw "The landing of $Rider in $Step is not the declared one." }
    $hurt = @(Get-KmcPlanEvents $Run $Step 'deal' @{ by = $Rider; to = $Rider })
    if ($hurt.Count -ne [int](-not $Safe)) { throw "The fall in $Step hurt $Rider $($hurt.Count) time(s)." }
    if (-not $Safe -and ($hurt[0].fake -ne $false -or -not ($hurt[0].damage -ge 1))) { throw "The fall in $Step did $Rider no harm (damage '$($hurt[0].damage)', fake $($hurt[0].fake))." }
}

# The rest itself, whoever it brings back: the declared area, the whole party, and the game's own route from its first call to its end, read from the
# record of the lives. In the field that is one recovery of the dead in the evening of the player's camp, one night given to everybody alive, and the
# rest's own end. At Oleg's the scene starts one scripted rest and is over; its one night and the rest's own end follow. Every dead companion of the plan lay
# finally dead when it began, and from its death to the game's own recovery call nothing had brought it back, not for one frame.
# Nobody else was brought back or tried, from this rest's start to the next one's or the end of the run: each row by itself, the very animal by its id.
function Assert-RecoveryOnlyDead($Run, [string]$Camp) {
    $log = Get-RecoveryLog $Run; $fallen = Get-RecoveryFallen $Run $Camp; $gone = Get-RecoveryReleased $Run $Camp; $from = (Get-KmcPlanRow $Run $Camp).result.from
    $next = @($Run.steps | Where-Object { [string]$_.do -ceq 'camp' } | ForEach-Object { Get-KmcPlanField $_.result 'from' } | Where-Object { (Test-KmcPlanInteger $_) -and $_ -gt $from } | Sort-Object)
    foreach ($one in $log) {
        if ([string]$one.k -cnotin 'try','resurrected' -or $one.n -le $from -or ($next.Count -and $one.n -gt $next[0])) { continue }
        $unit = [string](Get-KmcPlanField $one 'unit'); if ($unit -and $gone.Contains($unit) -and [string](Get-KmcPlanField $one 'id') -ceq $gone[$unit]) { continue }
        if (-not $unit -or -not $fallen.Contains($unit)) { throw "$Camp revived somebody who was alive: '$($one.k)' of $(if ($unit) { $unit } else { 'a stranger' }) in $($one.step) (row $($one.n))." }
        if ([string](Get-KmcPlanField $one 'id') -cne [string]$Run.units.$unit.id) { throw "$Camp revived another animal than $unit (row $($one.n))." }
    }
}
# The game's own rests happen in the declared camps and nowhere else, also in a run that has no camp: no recovery, no night, and nobody's single rest. The two
# that the game gives by itself, with a level, are known (Test-RecoveryLevelRest).
function Assert-RecoveryRested($Run) {
    $log = Get-RecoveryLog $Run
    foreach ($one in $log) { if ([string]$one.k -cin 'recover','interval','scene','finished','night','rest') { if (@($Run.steps | Where-Object { [string]$_.do -ceq 'camp' -and [string]$_.id -ceq [string]$one.step }).Count -ne 1 -and -not (Test-RecoveryLevelRest $Run $log $one)) { throw "The game rested in $($one.step), outside every declared rest." } } }
    # And in a camp they lie in the part of the record that is this camp's rest: nothing of a rest comes before it or while the party is still watched after it.
    foreach ($one in $log) { if ([string]$one.k -cnotin 'recover','interval','scene','finished','night','rest','try','resurrected') { continue }
        $camp = @($Run.steps | Where-Object { [string]$_.do -ceq 'camp' -and [string]$_.id -ceq [string]$one.step }); if (-not $camp.Count) { continue }
        $begin = Get-KmcPlanField $camp[0].result 'from'; $end = Get-KmcPlanField $camp[0].result 'to'
        if (-not (Test-KmcPlanInteger $begin) -or -not (Test-KmcPlanInteger $end) -or $one.n -le $begin -or $one.n -gt $end) { throw "$($one.step) has a '$($one.k)' (row $($one.n)) outside its own rest, which is the rows after $begin up to $end." } }
}
# Whom each recovery of the dead looked at. In all recorded games that is the whole party, as it began and as it was over, and nobody without a name. Somebody else
# may be among them, but nobody of this run: no companion that an owner lost, no creature called up, and nobody of the party under another heading.
function Assert-RecoveryRoster($Run) {
    $ids = @($Run.units.PSObject.Properties | ForEach-Object { [string]$_.Value.id })
    # A name was another animal's before a retraining: whose it is in each step, and every identity that anybody of the run ever had.
    $line = @{}; $place = @{}; $k = 0; foreach ($row in $Run.steps) { $k++; $place[[string]$row.id] = $k; if ([string]$row.do -cne 'retrain') { continue }; $two = Get-KmcPlanField $row.result 'mount'; if ($null -eq $two) { continue }; $two = @($two)
        $pet = [string]@($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0].actor + 'Mount'; $ids += @($two | Where-Object { $_ } | ForEach-Object { [string]$_ }); $line[$pet] = @($line[$pet] | Where-Object { $null -ne $_ }) + [pscustomobject]@{ step = $k; was = [string]$two[0] } }
    $log = Get-RecoveryLog $Run; foreach ($call in @($log | Where-Object { [string]$_.k -ceq 'recover' })) { $what = "The recovery of $($call.step) (row $($call.n))"
        $lost = Get-RecoveryReleased $Run ([string]$call.step); $due = @($Run.party | Where-Object { -not $lost.Contains([string]$_) } | Sort-Object) -join ', '
        foreach ($list in 'roster','ended') { $has = @(Get-KmcPlanField $call $list | Where-Object { $null -ne $_ } | ForEach-Object { [string]$_.unit }); $own = @($has | Where-Object { $_ -cnotlike 's-*' } | Sort-Object) -join ', '
            if ($own -cne $due) { throw "$what looked at '$own' as it $(if ($list -ceq 'roster') { 'began' } else { 'was over' }), and the party is '$due'." }
            foreach ($one in @(Get-KmcPlanField $call $list)) { $name = [string]$one.unit; $later = @($line[$name] | Where-Object { $null -ne $_ -and $_.step -gt $place[[string]$call.step] }); $its = $(if ($later.Count) { $later[0].was } else { [string]$Run.units.$name.id }); if ([string]$one.id -cne $its) { throw "$what calls $($one.id) $name, who is $its." } } }
        # The first drivers wrote the count alone; of nobody that is the whole answer.
        $more = $call.PSObject.Properties['strangers']; $more = $(if ($null -ne $more) { ,$more.Value } else { ,@() }); if ($more -isnot [array] -or -not (Test-KmcPlanInteger (Get-KmcPlanField $call 'others')) -or $call.others -ne $more.Count) { throw "$what does not say who else it looked at: '$(Get-KmcPlanField $call 'others')' others, $(@($more | Where-Object { $null -ne $_ }).Count) named." }
        $met = @{}; foreach ($one in $more) { $id = [string](Get-KmcPlanField $one 'id'); if (-not $id -or $met[$id]) { throw "$what lists somebody else without an identity of its own ('$id')." }; $met[$id] = $true
            if ($ids -ccontains $id -or @($lost.Values) -ccontains $id) { throw "$what lists $(@($Run.units.PSObject.Properties | Where-Object { [string]$_.Value.id -ceq $id } | ForEach-Object { $_.Name }) -join ', ') among those it has no name for ($id, which is or was somebody of this run)." } } }
}
# -Later: for a caller who first says what became of one animal and then asks Assert-RecoveryOnlyDead itself (Assert-RecoveryBack, and nobody else).
function Assert-RecoveryRest($Run, [string]$Camp, [string[]]$Dead, [switch]$Later) {
    $row = Get-KmcPlanRow $Run $Camp; $r = $row.result; $at = [string]$r.at; $log = Get-RecoveryLog $Run
    if ((Get-KmcPlanField $r 'cancelled') -eq $true) { throw "$Camp is a camp whose window was closed again, no rest." }
    if ([string]$row.do -cne 'camp' -or $null -eq $script:RecoveryAreas[$at] -or [string]$r.area -cne $script:RecoveryAreas[$at]) { throw "$Camp is no rest in a declared area." }
    $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq $Camp }); if ($want.Count -ne 1 -or [string](Get-KmcPlanField $want[0] 'at') -cne $at) { throw "$Camp is a rest at '$at', which the plan does not declare for it." }
    # The step's own frames hold all of it: its first look, each call of the game, its end, and both looks at the party that woke.
    $close = Get-KmcPlanField (Get-KmcPlanField $row 'done') 'f'; if (-not (Test-KmcPlanInteger $close) -or $close -lt $row.f) { throw "$Camp does not say when it ended." }
    $fallen = Get-RecoveryFallen $Run $Camp
    if ($PSBoundParameters.ContainsKey('Dead') -and (@($Dead | Sort-Object) -join ',') -cne (@($fallen.Keys | Sort-Object) -join ',')) { throw "The plan kills $(@($fallen.Keys) -join ', ') before $Camp." }
    Assert-RecoveryMeasured $r $Camp; $asleep = [double]$r.gameHoursAfter - [double]$r.gameHoursBefore
    if (-not ($asleep -ge 8)) { throw "$Camp took $([Math]::Round($asleep, 2)) game hours: no full rest." }
    $from = Get-KmcPlanField $r 'from'; $to = Get-KmcPlanField $r 'to'
    if (-not (Test-KmcPlanInteger $from) -or -not (Test-KmcPlanInteger $to) -or $from -lt 0 -or $to -le $from -or $to -gt $log.Count) { throw "$Camp has no part of its own in the record of the lives." }
    foreach ($one in $log) { if ($one.n -gt $from -and $one.n -le $to -and [string]$one.step -cne $Camp) { throw "$Camp and the record of the lives do not agree on what belongs to it (row $($one.n))." }
        if ($one.n -gt $from -and $one.n -le $to -and ($one.f -lt $row.f -or $one.f -gt $close)) { throw "The game's '$($one.k)' of $Camp lies outside its step (frame $($one.f), step $($row.f) to $close)." } }
    foreach ($name in 'before','evening','after','later') { $looks = Get-KmcPlanField $r $name; if ($null -ne $looks) { foreach ($one in @($looks.PSObject.Properties)) { if ($one.Value.frame -lt $row.f -or $one.Value.frame -gt $close) { throw "The look '$name' of $Camp at $($one.Name) lies outside its step (frame $($one.Value.frame), step $($row.f) to $close)." } } } }
    Assert-RecoveryRested $Run
    $calls = @(Select-RecoveryRows $log 'recover' '' $from $to); $nights = @(Select-RecoveryRows $log 'interval' '' $from $to); $scenes = @(Select-RecoveryRows $log 'scene' '' $from $to); $ends = @(Select-RecoveryRows $log 'finished' '' $from $to)
    foreach ($call in $calls + $nights + $scenes) { if ($null -eq (Get-KmcPlanField $call 'done') -or $call.done -lt $call.n -or $call.done -gt $to) { throw "A native '$($call.k)' of $Camp never came to its end." } }
    if ($nights.Count -ne 1) { throw "$Camp gave the party $($nights.Count) nights." }
    $night = $nights[0]; $inner = @($calls | Where-Object { $_.n -gt $night.n -and $_.n -le $night.done })
    if ($inner.Count -ne 1 -or $inner[0].interval -ne $night.n) { throw "The night of $Camp has not its own one recovery." }
    # Nobody's own night or rest comes before the party's night, after it or beside it, in the whole step.
    foreach ($one in $log) { if ([string]$one.step -ceq $Camp -and [string]$one.k -cin 'night','rest' -and ($one.n -le $night.n -or $one.n -gt $night.done -or $one.interval -ne $night.n)) { throw "$Camp gave $(if (Get-KmcPlanField $one 'unit') { $one.unit } else { 'a stranger' }) a $($one.k) of its own beside the party's night (row $($one.n))." } }
    if ($ends.Count -ne 1) { throw "$Camp came to its end $($ends.Count) times." }
    $end = $ends[0]
    if ($end.succeeded -ne $true -or $end.applied -ne $true -or $end.skipped -ne $false -or $end.nightEncounter -ne $false -or $end.huntingEncounter -ne $false -or $null -ne $end.special) { throw "$Camp was cancelled, cut short or no more than waiting ($($end.result))." }
    if ($at -ceq 'field') {
        $evening = @($calls | Where-Object { $_.n -lt $night.n })
        if ($scenes.Count -or $calls.Count -ne 2 -or $evening.Count -ne 1 -or [string]$evening[0].phase -cne 'Camp' -or $evening[0].scripted -ne $false -or $evening[0].done -ge $night.n) { throw "$Camp is not the player's camp: its evening has not the game's one recovery." }
        if ([string]$night.phase -cne 'Sleep' -or $night.scripted -ne $false -or $night.done -ge $end.n) { throw "$Camp never slept, or not before its end." }
        $slept = @($r.phases | Where-Object { [string]@($_)[1] -clike 'Rest/Sleep/*' -and [int]@($_)[0] -ge $row.f -and [int]@($_)[0] -le $end.f })
        if ($r.window.startsRest -ne $true -or $slept.Count -lt 1) { throw "$Camp never slept." }
        if ($r.rations.needed -lt 1 -or $r.rations.before - $r.rations.after -ne $r.rations.needed) { throw "$Camp did not eat its rations." }
    }
    else {
        if ($r.scene -ne $true -or $scenes.Count -ne 1 -or $scenes[0].immediate -ne $false -or $calls.Count -ne 1) { throw "$Camp is not the rest scene at Oleg's." }
        if ($night.scripted -ne $true -or [string]$night.phase -cne 'Sleep' -or $scenes[0].done -ge $night.n -or $night.done -ge $end.n) { throw "The night of $Camp does not belong to the scene at Oleg's." }
    }
    # Each member of the party who was alive had the game's own night's rest inside it; whether the dead had is asked of each of them alone.
    $gone = Get-RecoveryReleased $Run $Camp
    foreach ($unit in @($Run.party | Where-Object { -not $gone.Contains([string]$_) })) {
        $slept = @(Select-RecoveryRows $log 'rest' $unit $night.n $night.done | Where-Object { $_.interval -eq $night.n -and [string]$_.id -ceq [string]$Run.units.$unit.id })
        if ($slept.Count -ne 1 -and -not $fallen.Contains($unit)) { throw "$unit did not rest in $Camp ($($slept.Count) nights)." }
        if (-not $fallen.Contains($unit)) { $was = Get-RecoveryLife $r.before $unit "The start of $Camp"; if ($was.conscious -ne $true -or $was.dead -ne $false) { throw "$unit is $($was.life) at the start of $Camp, which nothing in the plan declares." } }
    }
    # Everybody is seen at four different times: before the rest's first call, in the field between the evening's call and the night, after the word of its end, and
    # no less than six seconds of the game later.
    foreach ($unit in @($Run.party | Where-Object { -not $gone.Contains([string]$_) })) { $seen = @{}; foreach ($name in 'before','evening','after','later') { $maps = Get-KmcPlanField $r $name; $one = $(if ($null -ne $maps) { Get-KmcPlanField $maps $unit }); if ($null -eq $one) { if ($name -ceq 'evening' -and $at -cne 'field') { continue }; throw "$Camp has no look '$name' at $unit." }; $seen[$name] = $one }
        $one = $seen.before; if ($one.n -ge $calls[0].n -or $one.frame -gt $calls[0].f) { throw "The look 'before' at $unit in $Camp is not of before the rest." }
        if ($at -ceq 'field') { $one = $seen.evening; if ($one.n -lt $evening[0].done -or $one.n -ge $night.n -or $one.frame -lt $evening[0].f -or $one.frame -gt $night.f) { throw "The look 'evening' at $unit in $Camp is not of between the evening's recovery and the night." } }
        $one = $seen.after; if ($one.n -lt $end.n -or $one.frame -le $end.f) { throw "The look 'after' at $unit in $Camp is not of after the rest." }
        $last = $seen.later; $gap = $(foreach ($look in $one, $last) { $time = Get-KmcPlanField $look 'seconds'; if (-not (Test-RecoveryNumber $time)) { throw "$Camp does not say when it looked at $unit." }; [double]$time }); if ($last.n -lt $one.n -or $last.frame -le $one.frame -or $gap[1] - $gap[0] -lt 6) { throw "The look 'later' at $unit in $Camp is not of six seconds after the look 'after'." } }
    # And nobody had more or less than that one: the game's healing of it, then its one word of it, and whoever was brought back was back before both. In every recorded
    # rest, in the field and at Oleg's, it is so for each that slept; the dead that stayed dead have neither.
    $own = [ordered]@{}; foreach ($one in $log) { if ([string]$one.step -ceq $Camp -and [string]$one.k -cin 'night','rest') { $who = [string](Get-KmcPlanField $one 'id'); $own[$who] = @($own[$who] | Where-Object { $null -ne $_ }) + @($one) } }
    foreach ($who in @($own.Keys)) { $its = @($own[$who]); $name = [string](Get-KmcPlanField $its[0] 'unit'); $way = @($its | ForEach-Object { [string]$_.k }) -join ', '
        if ($way -cne 'night, rest') { throw "$Camp gave $(if ($name) { $name } else { 'a stranger' }) not one night with its one rest, but: $way." }
        $up = @($log | Where-Object { [string]$_.step -ceq $Camp -and [string]$_.k -ceq 'resurrected' -and [string](Get-KmcPlanField $_ 'id') -ceq $who -and $_.n -gt $its[0].n }); if ($up.Count) { throw "$name had its night in $Camp before it was brought back (row $($up[0].n))." } }
    if ($null -ne (Get-KmcPlanField $r 'autosave') -and $r.autosave.restored -ne $true) { throw "$Camp did not return the autosave setting." }
    foreach ($unit in @($fallen.Keys)) {
        $life = Get-RecoveryLife $r.before $unit "The start of $Camp"
        Assert-RecoveryLying $life "$unit at the start of $Camp"
        if ($life.frame -lt $row.f -or $life.frame -gt $calls[0].f -or $life.n -lt $from -or $life.n -ge $calls[0].n) { throw "The start of $Camp was recorded at another time." }
        # Since its last death: no step of the plan touched it, and the game never saw it alive, up to its own recovery call.
        $since = 0
        if ($fallen[$unit] -cne 'load') {
            $fell = @(Select-RecoveryRows $log 'life' $unit 0 $from | Where-Object { [string]$_.step -ceq $fallen[$unit] -and [string]$_.state -ceq 'Dead' })
            if ($fell.Count -ne 1) { throw "$unit did not die once in $($fallen[$unit]), before $Camp." }
            $since = $fell[0].n
        }
        Assert-RecoveryStayed $Run $unit $since ($calls[0].n - 1) $Camp
        $ids = @($Run.plan.steps | ForEach-Object { [string]$_.id }); $first = [Array]::IndexOf($ids, [string]$fallen[$unit]); $last = [Array]::IndexOf($ids, $Camp)
        for ($i = $first + 1; $i -lt $last; $i++) { $s = $Run.plan.steps[$i]
            if (([string]$s.do -ceq 'inject' -and [string]$s.unit -ceq $unit) -or [string]$s.do -ceq 'rest') { throw "The plan touched $unit between its death and $Camp ($($s.id))." } }
        # Every look the run took at it on the way found it so, each older than the look at the start of this rest.
        foreach ($seen in @($Run.steps | Where-Object { [string]$_.do -ceq 'observe' -and $_.f -le $row.f })) {
            $look = Get-KmcPlanField (Get-KmcPlanField $seen.result 'life') $unit; if ($null -eq $look -or $look.n -lt $since -or ($since -and $look.frame -lt $fell[0].f)) { continue }
            $look = Get-RecoveryLife $seen.result.life $unit ([string]$seen.id); Assert-RecoveryLying $look "$unit in $($seen.id)"
            if ($look.frame -ge $life.frame -or [string]$look.id -cne [string]$life.id) { throw "The start of $Camp is no later look at $unit than $($seen.id)." }
        }
    }
    if (-not $Later) { Assert-RecoveryOnlyDead $Run $Camp }
    return [pscustomobject]@{ from = $from; to = $to; calls = $calls; night = $night; end = $(if ($at -ceq 'field') { $ends[0] } else { $scenes[0] }); endFrame = [int]$(if ($at -ceq 'field') { $ends[0].f } else { $night.f }) }
}
# Nobody came back in this rest, in or beside its own calls.
function Assert-RecoveryNobodyBack($Run, [string]$Camp) {
    $rest = Assert-RecoveryRest $Run $Camp; $log = Get-RecoveryLog $Run
    if (@($log | Where-Object { $_.n -gt $rest.from -and $_.n -le $rest.to -and [string]$_.k -cin 'resurrected','try' }).Count) { throw "$Camp revived somebody who was alive." }
}

# Why the game's recovery left this one lying, from its first call: the three things its own code asks, in their order, and then what became of the attempt.
# An animal that was passed over, one that was due and never tried, and one whose revival was tried in vain are three different answers.
function Get-RecoveryRefusal($Rest, $Rows, [string]$Unit, [string]$Id) {
    $call = $Rest.calls[0]; $asked = @($call.roster | Where-Object { [string]$_.unit -ceq $Unit })
    if ($asked.Count -eq 0) { return 'the game''s roster does not hold it' }
    if ([string]$asked[0].id -cne $Id) { return 'the game''s roster holds another animal in its place' }
    if ($asked[0].finallyDead -ne $true) { return 'the game did not find it finally dead' }
    if ($asked[0].resurrectOnRest -lt 1) { return 'the game skipped it, because it carries no mark to be brought back by a rest' }
    $tried = @($Rows | Where-Object { [string]$_.k -ceq 'try' -and [string]$_.unit -ceq $Unit -and [string]$_.id -ceq $Id -and (Get-KmcPlanField $_ 'recovery') -eq $call.n -and $_.n -gt $call.n -and $_.n -le $call.done })
    if ($tried.Count -eq 0) { return 'the game had every reason to bring it back and never tried' }
    if ($null -eq (Get-KmcPlanField $tried[-1] 'done')) { return 'the game tried to bring it back, and the attempt never came to its end' }
    # The attempt returns with the life state still Dead (the recovery call sets it afterwards): the final death and the hit points tell what it did.
    $left = Get-KmcPlanField $tried[-1] 'left'
    if ($left -isnot [pscustomobject] -or $null -ne (Get-KmcPlanField $left 'fault') -or [string](Get-KmcPlanField $left 'id') -cne $Id) { return 'the game tried to bring it back, and what that left was not seen' }
    if ($left.finallyDead -ne $false -or -not ($left.hp -ge 1)) { return 'the game tried to bring it back, and the attempt left it dead' }
    return 'the game''s attempt ended its death without the game''s own word of it, and it did not last'
}
# Brought back by this rest: once, by the game's own revival inside one of this rest's own recovery calls, and then given its night; up again and well
# when the party woke, and still so six seconds later.
function Assert-RecoveryBack($Run, [string]$Camp, [string]$Unit) {
    $rest = Assert-RecoveryRest $Run $Camp -Later; $r = (Get-KmcPlanRow $Run $Camp).result; $log = Get-RecoveryLog $Run
    if (-not (Get-RecoveryFallen $Run $Camp).Contains($Unit)) { throw "$Unit was not dead before $Camp." }
    $lay = Get-RecoveryLife $r.before $Unit "The start of $Camp"
    # What the game's choice had before it: the pair at the start of the rest, and again in the very call that chooses.
    Assert-RecoveryPair $Run $lay $lay.owner $Unit "The start of $Camp"
    foreach ($call in $rest.calls) { foreach ($asked in @($call.roster | Where-Object { [string]$_.unit -ceq $Unit })) { Assert-RecoveryPair $Run (Get-KmcPlanField $asked 'is') (Get-KmcPlanField $asked 'other') $Unit "The game's choice in $Camp (row $($call.n))" } }
    # Every attempt on it, whatever came of it: with the pair broken or unread there, no verdict on the attempt itself is due.
    $tried = @(Select-RecoveryRows $log 'try' $Unit $rest.from | Where-Object { [string]$_.step -ceq $Camp })
    foreach ($one in $tried) { if ([string]$one.id -ceq [string]$lay.id) { Assert-RecoveryPair $Run (Get-KmcPlanField $one 'is') (Get-KmcPlanField $one 'other') $Unit "The attempt in $Camp" } }
    $back = @(Select-RecoveryRows $log 'resurrected' $Unit $rest.from | Where-Object { [string]$_.step -ceq $Camp })
    if ($back.Count -ne 1) { throw "$Camp brought $Unit back $($back.Count) times: it " + $(if ((Get-RecoveryLife $r.after $Unit "The end of $Camp").finallyDead) { "still lies dead; $(Get-RecoveryRefusal $rest $log $Unit ([string]$lay.id))." } elseif ($back.Count) { 'came back more than once.' } else { 'is up by other means.' }) }
    $call = @($rest.calls | Where-Object { $_.n -lt $back[0].n -and $back[0].n -le $_.done })
    if ($call.Count -ne 1 -or $back[0].recovery -ne $call[0].n -or $tried.Count -ne 1 -or $tried[0].recovery -ne $call[0].n -or $tried[0].n -ge $back[0].n -or $tried[0].done -lt $back[0].n -or [string]$back[0].id -cne [string]$lay.id) { throw "The revival of $Unit does not belong to $Camp." }
    Assert-RecoveryPair $Run (Get-KmcPlanField $back[0] 'is') (Get-KmcPlanField $back[0] 'other') $Unit "The revival in $Camp"
    if ((Get-KmcPlanField $tried[0] 'is').finallyDead -ne $true) { throw "The attempt in $Camp did not begin with $Unit finally dead." }
    $left = Get-KmcPlanField $tried[0] 'left'; if ($left -isnot [pscustomobject] -or $null -ne (Get-KmcPlanField $left 'fault') -or [string]$left.id -cne [string]$lay.id -or $left.finallyDead -ne $false -or -not ($left.hp -ge 1)) { throw "The attempt in $Camp does not show the end of the death of $Unit." }
    # Its life state follows inside the same call of the game (RestController.UseSpells), before anything else of the rest: awake, with one hit point or more.
    $stood = @(Get-KmcPlanField $call[0] 'ended' | Where-Object { [string](Get-KmcPlanField $_ 'unit') -ceq $Unit }); if ($stood.Count -ne 1) { throw "The recovery in $Camp does not show $Unit at its end." }
    Assert-RecoveryPair $Run (Get-KmcPlanField $stood[0] 'is') (Get-KmcPlanField $stood[0] 'other') $Unit "The end of the recovery in $Camp"
    if ($stood[0].is.conscious -ne $true -or $stood[0].is.dead -ne $false -or $stood[0].is.finallyDead -ne $false -or -not ($stood[0].is.hp -ge 1)) { throw "The recovery in $Camp ended with $Unit $($stood[0].is.life), with $($stood[0].is.hp) hit points." }
    if (@($call[0].roster | Where-Object { [string]$_.unit -ceq $Unit -and [string]$_.id -ceq [string]$lay.id -and $_.finallyDead -eq $true -and $_.resurrectOnRest -ge 1 }).Count -ne 1) { throw "The game had no reason of its own to bring $Unit back in $Camp." }
    $slept = @(Select-RecoveryRows $log 'rest' $Unit ([Math]::Max($back[0].n, $rest.night.n)) $rest.night.done | Where-Object { $_.interval -eq $rest.night.n -and [string]$_.id -ceq [string]$lay.id })
    if ($slept.Count -ne 1) { throw "$Unit did not sleep after it was brought back." }
    Assert-RecoveryPair $Run (Get-KmcPlanField $slept[0] 'is') (Get-KmcPlanField $slept[0] 'other') $Unit "The night of $Camp"
    $after = Get-RecoveryLife $r.after $Unit "The end of $Camp"; $later = Get-RecoveryLife $r.later $Unit "Six seconds after $Camp"
    if ($after.frame -le $rest.endFrame -or $after.n -lt $rest.to -or $later.frame -le $after.frame -or [double]$later.seconds - [double]$after.seconds -lt 6) { throw "The looks after $Camp are not of after it." }
    # From there it lives to the end of the run, or to the next death the plan declares for it.
    foreach ($one in $log) {
        if ($one.n -le $back[0].n -or [string](Get-KmcPlanField $one 'unit') -cne $Unit) { continue }
        $step = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$one.step })[0]
        if ((Get-KmcPlanField $step 'kills') -eq $true -and [string]$(if ($step.do -ceq 'inject') { $step.unit } else { $step.target }) -ceq $Unit) { break }
        if ([string]$one.k -cin 'finally','resurrected' -or ([string]$one.k -ceq 'life' -and [string]$one.state -cne 'Conscious')) { throw "$Unit fell again in $($one.step)." }
    }
    foreach ($look in @(@($after, "$Unit after $Camp"), @($later, "$Unit six seconds after $Camp"))) {
        Assert-RecoveryAlive $Run $look[0] $Unit $look[1]
        Assert-RecoverySameAnimal $lay $look[0] $look[1]
        # A night heals a player's companion whole (UnitRestExtension.CanHealNegativeEffects), after the one hit point it came back with.
        if ($look[0].damage -ne 0 -or $look[0].nonLethal -ne 0 -or $look[0].attributeDamage -ne 0 -or $look[0].attributeDrain -ne 0 -or $look[0].negativeLevels -ne 0 -or $look[0].deathDoor -ne $false) { throw "$($look[1]) has $($look[0].damage) damage, $($look[0].attributeDamage) and $($look[0].attributeDrain) attribute points missing, $($look[0].negativeLevels) negative levels." }
    }
    # In the field the party sees it wake in the evening, before the night heals it: one hit point, or more by a spell of the party.
    if ([string]$r.at -ceq 'field') { $evening = Get-RecoveryLife $r.evening $Unit "The evening of $Camp"; if ($evening.dead -ne $false -or $evening.hp -lt 1 -or ($evening.hp -ne 1 -and @($r.healedByParty) -cnotcontains $Unit)) { throw "$Unit spent the evening of $Camp $($evening.life) with $($evening.hp) hit points." } }
    # Its own recovery is sound; so must the rest be that gave it.
    Assert-RecoveryOnlyDead $Run $Camp
}

# As it was before its death: the same animal, and its player's to command as before.
function Assert-RecoveryAsBefore($Run, [string]$Alive, [string]$Woke, [string]$Unit) {
    $was = Get-RecoverySeen $Run $Alive $Unit; $is = Get-RecoverySeen $Run $Woke $Unit
    Assert-RecoveryAlive $Run $was $Unit "$Unit in $Alive"; Assert-RecoveryAlive $Run $is $Unit "$Unit in $Woke"
    Assert-RecoverySameAnimal $was $is "$Unit in $Woke"
    $new = @(Get-KmcPlanField $is 'conditions' | Where-Object { @(Get-KmcPlanField $was 'conditions') -cnotcontains $_ })
    if ($new.Count -or $was.constitution -ne $is.constitution -or $was.maxHp -ne $is.maxHp) { throw "$Unit in $Woke is not as well as it was: $($new -join ', '), constitution $($is.constitution), $($is.maxHp) hit points." }
}

# After the rest: ridden by its owner through the ordinary control as a new pair, moved as a pair, and left again.
function Assert-RecoveryRidden($Run, [string]$Mount, [string]$Move, [string]$Dismount, [string]$Rider) {
    $pair = (Get-KmcPlanRow $Run $Mount).result.pair
    Assert-KmcPlanMountRecord $pair ([string]$Run.units.$Rider.id) ([string]$Run.units.($Rider + 'Mount').id)
    foreach ($earlier in @($Run.steps | Where-Object { [string]$_.do -ceq 'mount' -and [string]$_.id -cne $Mount -and [int]$_.f -lt (Get-KmcPlanRow $Run $Mount).f })) { if ([string]$earlier.result.pair.id -ceq [string]$pair.id) { throw "$Mount is the pair that ended in $($earlier.id)." } }
    [void](Assert-RecoveryWent $Run $Move $Rider 2)
    if ((Get-KmcPlanRow $Run $Dismount).result.dismounted -ne $true) { throw "$Rider did not get off in $Dismount." }
}
# A ride by one order to a place: both went, together and there. Gives back how far the animal is from where it stood.
function Assert-RecoveryWent($Run, [string]$Move, [string]$Rider, [double]$Least) {
    $moved = Get-KmcPlanRow $Run $Move; $ends = @{}; $far = 0.0
    foreach ($unit in $Rider, ($Rider + 'Mount')) {
        $from = @($moved.before | Where-Object { [string]$_.unit -ceq $unit }); $to = @($moved.after | Where-Object { [string]$_.unit -ceq $unit })
        if ($from.Count -ne 1 -or $to.Count -ne 1) { throw "$Move does not say where $unit was." }
        if (-not (Test-RecoveryPlace $from[0].at) -or -not (Test-RecoveryPlace $to[0].at)) { throw "$Move does not say where $unit was." }; $ends[$unit] = $to[0].at
        $way = Get-RecoveryApart $to[0].at $from[0].at; $far = $way
        if (-not ($way -ge $Least)) { throw "$unit went $([Math]::Round($way, 2)) m in $Move." }
    }
    # They went together and to the place of the order: the animal stands within the driver's metre of it, and the rider over the animal. In every played ride the
    # two ended less than half a metre apart; 0.7 m is the measure of the ride in turns too (TurnWalkChecks.ps1).
    $goal = Get-KmcPlanField $moved.result 'goal'; $gap = Get-KmcPlanField $moved.result 'gap'; if (-not (Test-RecoveryPlace $goal) -or -not (Test-RecoveryNumber $gap)) { throw "$Move does not say where it was to go, or how near it came." }
    $short = Get-RecoveryApart $ends[$Rider + 'Mount'] $goal; if ($short -ge 1 -or [Math]::Abs($short - $gap) -gt 0.1) { throw "${Rider}'s animal ended $([Math]::Round($short, 2)) m from the place of $Move, which has $([Math]::Round($gap, 2)) m." }
    $apart = Get-RecoveryApart $ends[$Rider] $ends[$Rider + 'Mount']; if ($apart -gt 0.7) { throw "After $Move $Rider and the animal stand $([Math]::Round($apart, 2)) m apart." }
    return $far
}
# The next fight: an ordinary attack of the pair on a hostile in combat.
function Assert-RecoveryFought($Run, [string]$Step, [string]$Rider, [string]$Target) {
    if (@(Get-KmcPlanEvents $Run $Step 'roll' @{ by = $Rider; to = $Target }).Count -lt 1) { throw "$Rider did not attack in $Step." }
}
# What the night itself heals: somebody alive who lay down as hurt as the look before the camp showed them. In the played games an animal wakes whole, and a
# person with one hit point more for each level; neither changes after that.
function Assert-RecoveryHealed($Run, [string]$Seen, [string]$Camp, [string]$Unit) {
    $r = (Get-KmcPlanRow $Run $Camp).result; $was = Get-RecoverySeen $Run $Seen $Unit; $in = Get-RecoveryLife $r.before $Unit "$Camp (before)"; $out = Get-RecoveryLife $r.after $Unit "$Camp (after)"
    if ($in.conscious -ne $true -or $in.damage -lt 1 -or $in.hp -ne $was.hp) { throw "$Unit lay down in $Camp with $($in.hp) of $($in.maxHp) hit points, and had $($was.hp) in ${Seen}: not hurt, or healed before the rest." }
    $due = $(if ($Unit -clike '*Mount') { $out.maxHp } else { [Math]::Min($out.maxHp, $in.hp + $in.level) }); if ($out.hp -ne $due) { throw "$Camp took $Unit from $($in.hp) to $($out.hp) hit points, not to ${due}." }
    foreach ($look in @((Get-RecoveryLife $r.later $Unit "$Camp (later)"), (Get-RecoverySeen $Run 'woke' $Unit))) { if ($look.hp -ne $out.hp) { throw "$Unit woke in $Camp with $($out.hp) hit points and had $($look.hp) soon after." } }
}
# The game's other setting: whoever fell in the fight gets up after it, before and without any rest, and a rest afterwards revives nobody.
function Assert-RecoveryRose($Run, [string]$Death, [string]$Seen, [string]$Unit) {
    Assert-RecoveryDeath $Run $Death $Unit '' $false
    $life = Get-RecoverySeen $Run $Seen $Unit
    Assert-RecoveryAlive $Run $life $Unit "$Unit in $Seen"
    Assert-RecoverySameAnimal (Get-KmcPlanRow $Run $Death).result.killed $life "$Unit in $Seen"
    $log = Get-RecoveryLog $Run; $fell = @(Select-RecoveryRows $log 'life' $Unit | Where-Object { [string]$_.step -ceq $Death -and [string]$_.state -ceq 'Dead' })[0]
    if (@($log | Where-Object { $_.n -gt $fell.n -and $_.n -le $life.n -and [string]$_.k -cin 'recover','interval','scene' }).Count) { throw "$Unit had a rest before $Seen." }
    Assert-RecoveryUpAfter $Run $Death $Unit
}
# Whoever gets up by itself does so as the fight is over: in all played games in the step that takes the hostiles away, after they are gone, and after the last
# thing that any of them did. Two that fell in one fight need not get up in the same frame.
function Assert-RecoveryUpAfter($Run, [string]$Death, [string]$Unit) {
    $log = Get-RecoveryLog $Run; $fell = @(Select-RecoveryRows $log 'life' $Unit | Where-Object { [string]$_.step -ceq $Death -and [string]$_.state -ceq 'Dead' })
    $up = @(Select-RecoveryRows $log 'life' $Unit | Where-Object { $fell.Count -and $_.n -gt $fell[-1].n -and [string]$_.state -ceq 'Conscious' }); if (-not $up.Count) { throw "Nothing says when $Unit got up after $Death." }; $up = $up[0]
    $ids = @($Run.steps | ForEach-Object { [string]$_.id }); $clear = @($Run.steps | Where-Object { [string]$_.do -ceq 'remove' -and [Array]::IndexOf($ids, [string]$_.id) -gt [Array]::IndexOf($ids, $Death) })
    if (-not $clear.Count -or [string]$up.step -cne [string]$clear[0].id -or $up.f -le $clear[0].f -or $up.f -gt $clear[0].done.f) { throw "$Unit got up in $($up.step) (frame $($up.f)), and not as the fight was over." }
    $busy = @(Get-KmcPlanField $Run 'events' | Where-Object { $null -ne $_ -and $_.f -ge $clear[0].f -and $_.f -le $up.f -and (@((Get-KmcPlanField $_ 'by'), (Get-KmcPlanField $_ 'unit')) -clike 't-*').Count }); if ($busy.Count) { throw "$Unit got up in frame $($up.f), and a hostile was still at it in frame $($busy[-1].f)." }
}
# A death in the saddle: the pair that the plan's own order made carried its rider when the hostile's blow fell. The blow ended that pair, once: one landing
# check, and from then until the declared remount no look finds a pair with either of them. An animal that died with nobody on it is refused here.
function Assert-RecoveryRiddenDeath($Run, [string]$Mount, [string]$Step, [string]$Unit, [string]$By, [string]$Until = '') {
    $rider = $Unit -creplace 'Mount$', ''; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq $Step }); $up = Get-KmcPlanRow $Run $Mount; $row = Get-KmcPlanRow $Run $Step
    if ($want.Count -ne 1 -or (Get-KmcPlanField $want[0] 'unseats') -ne $true -or [string]$up.do -cne 'mount' -or $up.f -ge $row.f) { throw "$Step is no death of a ridden animal: nobody was on $Unit." }
    Assert-KmcPlanMountRecord $up.result.pair ([string]$Run.units.$rider.id) ([string]$Run.units.$Unit.id)
    $ids = @($Run.plan.steps | ForEach-Object { [string]$_.id }); $between = @($Run.plan.steps)[([Array]::IndexOf($ids, $Mount) + 1)..([Array]::IndexOf($ids, $Step))]
    if (@($between | Where-Object { ([string]$_.do -cin 'dismount','mount' -and [string]$_.actor -ceq $rider) -or ([string]$_.id -cne $Step -and (Get-KmcPlanField $_ 'unseats') -and [string]$(if ($_.do -ceq 'inject') { $_.unit } else { $_.target }) -ceq $Unit) }).Count) { throw "$rider did not stay on $Unit from $Mount to $Step." }
    # The look in the saddle finds both in that very pair, by its own number: so a look that finds none later says something.
    $rode = @($Run.steps | Where-Object { [string]$_.do -ceq 'observe' -and $_.f -gt $up.f -and $_.f -lt $row.f -and $null -ne (Get-KmcPlanField $_.result 'life') } | Where-Object { $look = $_.result.life; @($rider, $Unit | Where-Object { $one = Get-KmcPlanField $look $_; (Get-KmcPlanField $one 'generation') -eq $up.result.pair.generation -and [string](Get-KmcPlanField $one 'id') -ceq [string]$Run.units.$_.id }).Count -eq 2 })
    if ($rode.Count -lt 1) { throw "No look finds $rider in the saddle of $Unit before $Step." }
    Assert-RecoveryDeath $Run $Step $Unit $By
    $last = $(if ($Until) { (Get-KmcPlanRow $Run $Until).f } else { [int]::MaxValue }); $seen = 0
    foreach ($one in @($Run.steps | Where-Object { $_.f -ge $row.f -and $_.f -lt $last })) {
        foreach ($name in 'left','life','before','after','later') {
            $looks = Get-KmcPlanField $one.result $name; if ($null -eq $looks -or $looks -isnot [pscustomobject]) { continue }
            foreach ($who in $rider, $Unit) { $look = Get-KmcPlanField $looks $who; if ($null -eq $look -or -not $look.PSObject.Properties['generation']) { continue }; $seen++; if ($null -ne $look.generation) { throw "The pair of $Unit still stands in $($one.id), after its death in $Step." } }
        }
    }
    if ($seen -lt 4) { throw "No look after $Step says whether the pair of $Unit is over." }
    if ($Until) { $new = (Get-KmcPlanRow $Run $Until).result.pair; if ([string]$new.id -ceq [string]$up.result.pair.id) { throw "$Until is no new pair after the one that ended in $Step." } }
}
# The player's Mount on a companion that lies dead: refused at the click for that reason (what it may not cost is read with every refused mount), and
# the animal lay so before and after. Who was clicked, whose it is and that this rider could mount nothing then is what the driver wrote down before the click.
function Assert-RecoveryNotRidden($Run, [string]$Step, [string]$Unit, [string]$Before, [string]$After) {
    $r = (Get-KmcPlanRow $Run $Step).result
    if ($r.clicked -ne $false -or $r.ordered -ne $false -or $r.mounted -ne $false -or $r.counted.refused -ne 1 -or [string]$r.reason -cnotlike '*alive and conscious*') { throw "$Step did not refuse a dead companion: $($r.reason)" }
    $rider = $Unit -creplace 'Mount$', ''; $t = Get-KmcPlanField $r 'target'; $own = $Run.units.$Unit
    if ($t -isnot [pscustomobject] -or [string](Get-KmcPlanField $t 'id') -cne [string]$own.id -or [string](Get-KmcPlanField $t 'ownPet') -cne [string]$own.id -or [string](Get-KmcPlanField $t 'master') -cne [string]$Run.units.$rider.id -or [string](Get-KmcPlanField $t 'blueprint') -cne (Get-KmcPlanGuid ([string]$own.blueprint))) { throw "$Step did not click ${rider}'s own dead companion." }
    foreach ($field in @('offered',$true), @('ownReady',$false)) { $is = Get-KmcPlanField $t $field[0]; if ($is -isnot [bool] -or $is -ne $field[1]) { throw "$Step was clicked with $($field[0]) '$is' for ${rider}'s dead companion." } }
    foreach ($look in $Before, $After) { Assert-RecoveryLying (Get-RecoverySeen $Run $look $Unit) "$Unit in $look" }
}
# The control of the rest itself: the same camp, up to its own window, and that window closed again. The game says that it ended and came to nothing; it
# never slept, called no recovery, gave no night, took no ration and hardly any time; whoever lay dead lies there as before.
function Assert-RecoveryClosedCamp($Run, [string]$Camp, [string[]]$Dead) {
    $row = Get-KmcPlanRow $Run $Camp; $r = $row.result; $log = Get-RecoveryLog $Run; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq $Camp })
    if ($want.Count -ne 1 -or [string]$want[0].do -cne 'camp' -or (Get-KmcPlanField $want[0] 'cancel') -ne $true -or (Get-KmcPlanField $r 'cancelled') -ne $true -or [string]$r.at -cne 'field' -or [string]$r.area -cne $script:RecoveryAreas.field) { throw "$Camp is no closed camp in the field." }
    if ((@($Dead | Sort-Object) -join ',') -cne (@((Get-RecoveryFallen $Run $Camp).Keys | Sort-Object) -join ',')) { throw "The plan kills others than $($Dead -join ', ') before $Camp." }
    if ($r.window.startsRest -ne $true -or -not (Test-KmcPlanInteger $r.closed) -or $r.closed -lt 1 -or $r.closed -gt 3) { throw "$Camp never stood at the window that starts a rest." }
    $phases = @($r.phases | ForEach-Object { [string]@($_)[1] })
    if (@($phases | Where-Object { $_ -clike 'Rest/*/CampPreparing/*' }).Count -lt 1 -or @($phases | Where-Object { $_ -clike 'Rest/Sleep/*' -or $_ -clike 'Rest/*/CampProcess/*' }).Count) { throw "$Camp went on past its window: $($phases -join ', ')." }
    if (-not (Test-KmcPlanInteger $r.from) -or -not (Test-KmcPlanInteger $r.to) -or $r.to -le $r.from -or $r.to -gt $log.Count) { throw "$Camp has no part of its own in the record of the lives." }
    $mine = @($log | Where-Object { [string]$_.step -ceq $Camp }); $ends = @($mine | Where-Object { [string]$_.k -ceq 'finished' })
    if (@($mine | Where-Object { [string]$_.k -cin 'recover','interval','scene','night','rest','try','resurrected','life','finally' }).Count) { throw "$Camp was more than a closed window: $(@($mine | ForEach-Object { [string]$_.k } | Select-Object -Unique) -join ', ')." }
    if ($ends.Count -ne 1 -or $ends[0].succeeded -ne $false -or $ends[0].n -le $r.from -or $ends[0].n -gt $r.to) { throw "The game did not call $Camp a rest that came to nothing." }
    Assert-RecoveryMeasured $r $Camp; $passed = [double]$r.gameHoursAfter - [double]$r.gameHoursBefore
    if ($r.rations.before -ne $r.rations.after -or $passed -lt 0 -or $passed -ge 1) { throw "$Camp cost rations or a night." }
    if ($null -ne (Get-KmcPlanField $r 'autosave') -and $r.autosave.restored -ne $true) { throw "$Camp did not return the autosave setting." }
    foreach ($unit in $Dead) { $was = Get-RecoveryLife $r.before $unit "The start of $Camp"; Assert-RecoveryLying $was "$unit at the start of $Camp"; foreach ($name in 'after','later') { $is = Get-RecoveryLife $r.$name $unit "$Camp ($name)"; Assert-RecoveryLying $is "$unit in $Camp ($name)"; Assert-RecoverySameAnimal $was $is "$unit in $Camp ($name)"
            if ($is.hp -ne $was.hp -or $is.damage -ne $was.damage) { throw "$Camp healed the dead ${unit}: $($was.hp) hit points and $($was.damage) damage became $($is.hp) and $($is.damage) ($name)." } } }
}
# A fight in turns with one pair in it, from its hostile's appearance ($From) to its removal ($To). Each of the two rolled initiative once. The turns of every
# round come in the order of those rolls. The pair has one turn a round, at its rider's roll: the animal's begins in the same frame, and it has no other.
function Assert-RecoveryTurnOrder($Run, [string]$From, [string]$To, [string]$Rider, [int]$Turns) {
    # $To is the wait for peace after the hostile was taken away: what the game still does while that lasts belongs to the fight.
    $wait = @($Run.plan.steps | Where-Object { [string]$_.id -ceq $To }); if ($wait.Count -ne 1 -or [string]$wait[0].do -cne 'wait' -or [string](Get-KmcPlanField $wait[0] 'for') -cne 'combat') { throw "$To is not the peace after the fight of $From." }
    $first = (Get-KmcPlanRow $Run $From).f; $last = Get-KmcPlanField (Get-KmcPlanField (Get-KmcPlanRow $Run $To) 'done') 'f'; $mount = $Rider + 'Mount'; if (-not (Test-KmcPlanInteger $last) -or $last -lt $first) { throw "$To does not say when it was peace." }
    $clear = @($Run.steps | Where-Object { [string]$_.do -ceq 'remove' -and $_.f -ge $first -and $_.f -le $last }); if ($clear.Count -ne 1) { throw "The fight of $From ends with $($clear.Count) withdrawals." }
    $mine = @($Run.events | Where-Object { $_.f -ge $first -and $_.f -le $last }); $rolls = @{}
    foreach ($one in @($mine | Where-Object { [string]$_.k -ceq 'init' })) { if ($rolls.ContainsKey([string]$one.by)) { throw "$($one.by) rolled initiative twice in the fight of $From." }
        # A result nobody wrote down is no roll of zero. The game's sum is the die and the modifier, unless it says that it set the result itself.
        $dice = @(Get-KmcPlanField $one 'd20'); $plus = Get-KmcPlanField $one 'modifier'; $sum = Get-KmcPlanField $one 'result'
        if (-not (Test-KmcPlanInteger $sum) -or -not (Test-KmcPlanInteger $plus) -or -not $dice.Count -or @($dice | Where-Object { -not (Test-KmcPlanInteger $_) -or $_ -lt 1 -or $_ -gt 20 }).Count) { throw "The initiative of $($one.by) in the fight of $From is not known: die '$($dice -join ',')', modifier '$plus', result '$sum'." }
        if ((Get-KmcPlanField $one 'overridden') -ne $true -and $sum -ne $dice[0] + $plus) { throw "The initiative of $($one.by) in the fight of $From is $sum, and its die and modifier make $($dice[0] + $plus)." }
        $rolls[[string]$one.by] = [int]$sum }
    foreach ($unit in $Rider, $mount) { if (-not $rolls.ContainsKey($unit)) { throw "$unit rolled no initiative in the fight of $From." } }
    # Everybody the last look before the fight found on its feet, and the hostile the plan sets down, rolled; and nobody else did.
    $seen = @($Run.steps | Where-Object { $_.f -lt $first -and [string]$_.do -ceq 'observe' -and (Get-KmcPlanField $_.result 'life') -is [pscustomobject] }); $foe = @($Run.plan.steps | Where-Object { [string]$_.id -ceq $From -and [string]$_.do -ceq 'spawn' })
    if (-not $seen.Count -or $foe.Count -ne 1) { throw "$From is no hostile set down after a look at everybody." }
    # That look is one at everybody of the plan's: who is not in it is not thereby excused from the fight.
    $all = @($Run.units.PSObject.Properties | ForEach-Object { $_.Name } | Where-Object { $_ -cnotlike 't-*' } | Sort-Object) -join ','; $had = @($seen[-1].result.life.PSObject.Properties | ForEach-Object { $_.Name } | Where-Object { $_ -cnotlike 't-*' } | Sort-Object) -join ','
    if ($had -cne $all) { throw "The last look before $From is at $had, not at everybody: $all." }
    $due = @(@($seen[-1].result.life.PSObject.Properties | Where-Object { (Get-KmcPlanField $_.Value 'conscious') -eq $true } | ForEach-Object { $_.Name }) + [string]$foe[0].as | Sort-Object) -join ','; $did = @($rolls.Keys | ForEach-Object { [string]$_ } | Sort-Object) -join ','
    if ($due -cne $did) { throw "In the fight of $From initiative was rolled by $did, and $due were there to fight." }
    $begins = @($mine | Where-Object { [string]$_.k -ceq 'turn' -and [string](Get-KmcPlanField $_ 'phase') -ceq 'start' } | Sort-Object n); $had = @($begins | Where-Object { [string]$_.unit -ceq $Rider })
    # Once the hostile is being taken away nobody begins another turn.
    $late = @($begins | Where-Object { $_.f -gt $clear[0].f }); if ($late.Count) { throw "$($late[0].unit) began a turn while the hostile of $From was already being taken away (row $($late[0].n))." }
    if ($had.Count -lt $Turns) { throw "$Rider had $($had.Count) turns in the fight of $From." }
    # A beginning names whose turn it is: the unit's own, and for a ridden animal its rider's.
    foreach ($one in $begins) { $whose = $(if ([string]$one.unit -ceq $mount) { $Rider } else { [string]$one.unit }); if (@($one.turn).Count -ne 3 -or -not (Test-KmcPlanInteger @($one.turn)[0]) -or [string]@($one.turn)[1] -cne $whose) { throw "$($one.unit) began a turn that was not the one of ${whose}: $(@($one.turn) -join '/')." } }
    foreach ($one in $had) { if (@($begins | Where-Object { [string]$_.unit -ceq $mount -and $_.f -eq $one.f -and (@($_.turn) -join '/') -ceq (@($one.turn) -join '/') }).Count -ne 1) { throw "$mount did not begin its turn with $Rider in round $(@($one.turn)[0])." } }
    if (@($begins | Where-Object { [string]$_.unit -ceq $mount }).Count -ne $had.Count) { throw "$mount had a turn of its own in the fight of $From." }
    foreach ($round in @($begins | Group-Object { [int]@($_.turn)[0] })) {
        $row = @($round.Group | Where-Object { [string]$_.unit -cne $mount }); $names = @($row | ForEach-Object { [string]$_.unit })
        if (@($names | Select-Object -Unique).Count -ne $names.Count) { throw "Somebody had two turns in round $($round.Name) of the fight of ${From}: $($names -join ', ')." }
        for ($i = 1; $i -lt $names.Count; $i++) { if (-not $rolls.ContainsKey($names[$i]) -or -not $rolls.ContainsKey($names[$i - 1]) -or $rolls[$names[$i]] -gt $rolls[$names[$i - 1]]) { throw "$($names[$i]) came after $($names[$i - 1]) in round $($round.Name), against their initiative." } }
    }
    # Every round from the first on is whole as far as the record needs it: up to the pair's last turn. Whoever rolled higher than the pair had a turn in that round
    # before it, whoever rolled lower had one after it and before the pair's next; with an equal roll the game's own order says which, and it is one order: the
    # same in every round in which both had a turn. Between two turns of the pair's that makes one turn of everybody else's, no less and no more. Only round 0
    # leaves people out, the surprised ones. Who had not rolled when the round began, or went down before the turn would have come, has none.
    $by = @{}; foreach ($one in $had) { $by[[int]@($one.turn)[0]] = $one }; $end = [int]@($had[-1].turn)[0]
    for ($round = 1; $round -le $end; $round++) { if (-not $by.ContainsKey($round)) { throw "$Rider had no turn in round $round of the fight of $From." } }
    foreach ($unit in $rolls.Keys) { if ([string]$unit -ceq $mount) { continue }; $down = @($mine | Where-Object { [string]$_.k -ceq 'life' -and [string](Get-KmcPlanField $_ 'unit') -ceq [string]$unit -and [string]$_.state -cne 'Conscious' })
        if ([string]$unit -ceq $Rider) { continue }; $its = @($begins | Where-Object { [string]$_.unit -ceq [string]$unit }); $rolled = @($mine | Where-Object { [string]$_.k -ceq 'init' -and [string]$_.by -ceq [string]$unit })[0].n
        $first = $rolls[$unit] -gt $rolls[$Rider]; $tied = $rolls[$unit] -eq $rolls[$Rider]; 
        if ($tied) { $sides = @(foreach ($one in $its) { $of = $by[[int]@($one.turn)[0]]; if ($null -ne $of) { $one.n -lt $of.n } } ); if (@($sides | Select-Object -Unique).Count -gt 1) { throw "$unit and $Rider rolled the same, and $unit came before $Rider in one round of the fight of $From and after $Rider in another." }; $first = $sides.Count -gt 0 -and $sides[0] }
        for ($round = 1; $round -le $end; $round++) {
            $until = $(if ($first) { $by[$round].n } elseif ($round -lt $end) { $by[$round + 1].n } else { $null }); if ($null -eq $until) { continue }
            $open = @($begins | Where-Object { [int]@($_.turn)[0] -eq $round })[0].n; if ($rolled -gt $open -or @($down | Where-Object { $_.n -lt $until }).Count) { continue }
            if (@($its | Where-Object { [int]@($_.turn)[0] -eq $round -and $_.n -lt $until }).Count -ne 1) { throw "$unit had no turn in round $round of the fight of $From, and was there to have one." }
            # From the pair's turn before that one, or from the first round's beginning where the pair had none.
            $since = $(if (-not $first) { $by[$round].n } elseif ($by.ContainsKey($round - 1)) { $by[$round - 1].n } else { $open - 1 }); $between = @($its | Where-Object { $_.n -gt $since -and $_.n -lt $until }).Count
            if ($between -ne 1) { throw "$unit had $between turns between two of $Rider's (round $round of the fight of $From)." }
        } }
    if ($rolls.Count -lt 4) { throw "Only $($rolls.Count) rolled initiative in the fight of $From." }
    $rounds = @($had | ForEach-Object { [int]@($_.turn)[0] }); for ($i = 1; $i -lt $rounds.Count; $i++) { if ($rounds[$i] -ne $rounds[$i - 1] + 1) { throw "$Rider had turns in the rounds $($rounds -join ', ')." } }
    # And each turn is over before the next one begins, and with the peace all are. A ridden animal's is over with its rider's, without a word.
    $open = ''; foreach ($one in @($mine | Where-Object { [string]$_.k -ceq 'turn' -and [string]$_.unit -cne $mount } | Sort-Object n)) { $unit = [string]$one.unit
        if ([string]$one.phase -ceq 'start') { if ($open) { throw "$unit began a turn in the fight of $From before the one of $open was over (row $($one.n))." }; $open = $unit } else { if ($open -cne $unit) { throw "The turn of $unit ended in the fight of $From, and it was the one of '$open' (row $($one.n))." }; $open = '' } }
    if ($open) { throw "The turn of $open was never over in the fight of $From." }
}
# One order of the pair inside a fight in turns: every command, attack and roll of the two in this step belongs to one turn, and that turn is the one the
# pair's rider began last and had not ended. Returns that turn's own beginning, so that two orders can be told to lie in two turns.
function Assert-RecoveryOwnTurn($Run, [string]$Step, [string]$Rider) {
    $pair = $Rider, ($Rider + 'Mount'); $mine = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and (([string]$_.k -ceq 'command' -and $pair -ccontains [string]$_.unit) -or ([string]$_.k -cin 'attack','roll','deal' -and $pair -ccontains [string]$_.by)) } | Sort-Object n)
    if (-not $mine.Count) { throw "$Step shows no act of $Rider's pair." }
    $turns = @($Run.events | Where-Object { [string]$_.k -ceq 'turn' -and $_.n -lt $mine[-1].n } | Sort-Object n); $begun = @($turns | Where-Object { [string]$_.phase -ceq 'start' -and [string]$_.unit -ceq $Rider -and $_.n -lt $mine[0].n })
    if (-not $begun.Count) { throw "$Step lies before any turn of $Rider." }
    $begun = $begun[-1]; if ([string]@($begun.turn)[1] -cne $Rider) { throw "$Step lies in a turn that began as the one of $(@($begun.turn)[1])." }; if (@($turns | Where-Object { $_.n -gt $begun.n -and (([string]$_.phase -ceq 'end' -and [string]$_.unit -ceq $Rider) -or ([string]$_.phase -ceq 'start' -and $pair -cnotcontains [string]$_.unit)) }).Count) { throw "$Step lies after the end of the turn of $Rider." }
    foreach ($one in $mine) { $at = @(Get-KmcPlanField $one 'turn'); if ($at.Count -ne 3 -or [string]$at[1] -cne $Rider -or $at[0] -ne @($begun.turn)[0] -or $at[2] -ne @($begun.turn)[2]) { throw "$Step holds an act of the pair in another turn than its own: $($at -join '/') instead of $(@($begun.turn) -join '/')." } }
    return $begun.n
}
# What this unit has spent after the rows of one step, by what the game charges and nothing else: an ordered attack of the pair costs one standard action, and the
# move action too if it is a full one, both at its first act; its later swings, a strike of opportunity, a maneuver and the beginning of an attack cost nothing; a
# walk takes from the move action while it lasts, up to what the step shows at its end ($After; what it may cost is judged by Assert-RecoveryRideCost); and the end
# of the turn ($Due) takes the rest at once. Everything the driver wrote down on the way has to say exactly that: a row that holds the place, the three and the
# reactions of everybody (a swing as it falls, a maneuver before and after it, and any other), an act of this unit with the three right after it, and the beginning
# of its paired attack with the standard action it owes. The clock of these actions stands still inside a turn and all are written with the same three decimals.
function Get-RecoverySpent($Run, [string]$Step, [string]$Unit, $Had, $After, $Due, [hashtable]$Orders, [double]$From = -1) {
    $now = @(0..2 | ForEach-Object { [double]@($Had)[$_] }); $walks = $false
    foreach ($one in @($Run.events | Where-Object { [string]$_.step -ceq $Step -and $_.n -gt $From } | Sort-Object n)) { $sights = @(); $k = [string]$one.k; $its = $k -ceq 'command' -and [string]$one.unit -ceq $Unit; $act = $its -and [string]$one.phase -ceq 'act'; $kind = $(if ($its) { [string]$one.type })
        if ($kind -ceq 'UnitMoveTo') { $walks = $true }
        elseif ($act -and $kind -cne 'UnitAttackOfOpportunity' -and (Get-KmcPlanField $one 'free') -ne $true) { if ($kind -cne 'MountedPairAttackCommand') { throw "$Step holds a $kind of $Unit at a price nobody has named (row $($one.n))." }
            if (-not $Orders.ContainsKey([string]$one.command)) { $swing = @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and [string]$_.by -ceq $Unit -and $_.order -eq $one.command -and $_.n -lt $one.n }); if ($swing.Count -ne 1 -or $swing[0].full -isnot [bool]) { throw "$Step does not show the one swing for which $Unit paid (row $($one.n))." }
                $Orders[[string]$one.command] = $true; $now[0] += 6; if ($swing[0].full) { $now[1] += 3 } } }
        $must = @($(if ($k -ceq 'attack') { 'standing' } elseif ($k -ceq 'maneuver') { 'before'; 'standing' }))
        foreach ($field in $must + @($one.PSObject.Properties | Where-Object { $must -cnotcontains $_.Name -and $_.Value -is [pscustomobject] } | ForEach-Object { $_.Name })) {
            $at = @(Get-KmcPlanField (Get-KmcPlanField $one $field) $Unit); if ($must -cnotcontains $field -and $at.Count -ne 6) { continue }
            $sights += ,@($(if ($at.Count -eq 6) { $at[2..4] })) }
        if ($act) { $sights += ,@(Get-KmcPlanField $one 'paid') }
        foreach ($sight in $sights) { if ($sight.Count -ne 3 -or @($sight | Where-Object { -not (Test-KmcPlanNumber $_) }).Count) { throw "$Step does not show the actions of $Unit at row $($one.n)." }
            if ($walks -and [double]$sight[1] -ge $now[1] -and [double]$sight[1] -le [double]@($After)[1]) { $now[1] = [double]$sight[1] }
            if ($Due -and -not @(0..2 | Where-Object { [double]$sight[$_] -ne $Due[$_] }).Count) { $now = @($Due) }
            if (@(0..2 | Where-Object { [double]$sight[$_] -ne $now[$_] }).Count) { throw "$Step had $Unit at $($sight -join '/') on the way (row $($one.n)), and $($now -join '/') was spent." } }
        if ($its -and [string]$one.phase -ceq 'start' -and $kind -ceq 'MountedPairAttackCommand') { $owed = Get-KmcPlanField $one 'owed'; if (-not (Test-KmcPlanNumber $owed) -or [double]$owed -ne $now[0]) { throw "$Step had $Unit begin its attack with '$owed' of a standard action still to wait for, not $($now[0]) (row $($one.n))." } }
    }
    if ($walks -and [double]@($After)[1] -ge $now[1]) { $now[1] = [double]@($After)[1] }; if ($Due) { $now = @($Due) }
    return ,$now
}
# What the step cost the two, each of standard, move and swift action by itself, and exactly: what is named and nothing else; nothing comes back either.
function Assert-RecoverySpent($Run, [string]$Step, [string]$Unit, $Cost) {
    $was = @((Get-KmcPlanRow $Run $Step).before | Where-Object { [string]$_.unit -ceq $Unit } | ForEach-Object { $_.actions }); $is = @((Get-KmcPlanRow $Run $Step).after | Where-Object { [string]$_.unit -ceq $Unit } | ForEach-Object { $_.actions }); $names = 'standard','move','swift'
    if ($was.Count -lt 3 -or $is.Count -lt 3 -or @(@($was)[0..2] + @($is)[0..2] | Where-Object { -not (Test-KmcPlanNumber $_) }).Count) { throw "$Step does not show the actions of $Unit." }
    foreach ($i in 0..2) { $by = [double]$is[$i] - [double]$was[$i]; if ([Math]::Abs($by - [double]@($Cost)[$i]) -gt $(if ([double]@($Cost)[$i] -in 0, 3, 6) { 0 } else { 0.01 })) { throw "$Step cost $Unit $([Math]::Round($by, 3)) of its $($names[$i]) action, not $([Math]::Round([double]@($Cost)[$i], 3))." } }
}
# A ride by one ground order: the animal's own move action, and nothing of its rider's. How much of it is not taken from what was charged: the game allows a
# walking unit so many seconds, frame by frame, and those are what the walk costs. The driver counts them where the game gives them, in no cooldown. They also
# have to be worth the way that the animal was seen to go (it turns on the way, so that they may be worth a little more).
function Assert-RecoveryRideCost($Run, [string]$Step, [string]$Rider) {
    $act = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.phase -ceq 'act' }); $paid = @(Get-KmcPlanField $(if ($act.Count -eq 1) { $act[0] }) 'paid' | Where-Object { $null -ne $_ })
    if ($act.Count -ne 1 -or [string]$act[0].unit -cne $Rider + 'Mount' -or [string]$act[0].type -cne 'UnitMoveTo' -or $paid.Count -ne 3) { throw "$Step is not one move of ${Rider}'s animal with its price." }
    $from = [double]@(@((Get-KmcPlanRow $Run $Step).before | Where-Object { [string]$_.unit -ceq $Rider + 'Mount' })[0].actions)[1]; $cost = [double]$paid[1] - $from
    $row = Get-KmcPlanRow $Run $Step; $may = Get-KmcPlanField $row.result 'allowed'; $its = @(Get-KmcPlanField $may ($Rider + 'Mount') | Where-Object { $null -ne $_ }); $his = @(Get-KmcPlanField $may $Rider | Where-Object { $null -ne $_ })
    if ($its.Count -ne 3 -or $his.Count -ne 3 -or @($its + $his | Where-Object { -not (Test-KmcPlanNumber $_) }).Count) { throw "$Step does not say how long the game let $Rider's pair walk." }
    $walks = $(if ($row.result.PSObject.Properties['walks']) { ,$row.result.walks }); $way = 0.0; if ($walks -isnot [array] -or $walks.Count -ne 1 -or $walks[0] -isnot [array]) { throw "$Step does not hold the one walk of its order." }; foreach ($part in $walks[0]) { $way += [double]$part[0] }
    if ([double]$its[0] -le 0 -or [double]$its[0] -gt 3.01 -or [double]$its[2] -lt 1 -or $way -lt 1 -or $way -gt [double]$its[1] + 0.2) { throw "The game let ${Rider}'s animal walk $($its[0]) s in $Step, worth $($its[1]) m, and it went $([Math]::Round($way, 2)) m." }
    # The way was measured frame by frame, so it cannot be shorter than the straight line between where the animal stood and where it stands: nothing of the ride
    # was left out of what was measured, and so nothing of it was free. What is paid may miss one frame of its walk (0.17 m at 30 frames a second).
    $far = Assert-RecoveryWent $Run $Step $Rider 1; if ($far -gt $way + 0.1) { throw "${Rider}'s animal stands $([Math]::Round($far, 2)) m from where $Step began, and only $([Math]::Round($way, 2)) m of way were measured." }
    if (@($his | Where-Object { [double]$_ -ne 0 }).Count) { throw "$Step let $Rider walk too, $($his[0]) s." }
    if ([Math]::Abs($cost - [double]$its[0]) -ge 0.02) { throw "$Step cost ${Rider}'s animal $([Math]::Round($cost, 3)) of its move action for $($its[0]) s that the game let it walk." }
    Assert-RecoverySpent $Run $Step $Rider @(0, 0, 0); Assert-RecoverySpent $Run $Step ($Rider + 'Mount') @(0, $cost, 0)
}
# One whole turn of a pair by what both have spent of their three actions, from the moment the wait for it ($Wait) is over to its end ($End). Which steps lie
# between is taken from the run and not from the caller. They are ready with nothing spent; from there on what is spent is worked out from what they did
# (Get-RecoverySpent), and every step has to begin and end with it and to show it on the way. The end of the turn leaves both where every ordinary end of a mounted
# turn does: the standard and the swift action gone, once, and the move action too, whether it was untouched, begun or spent. Without an end only the ready pair is
# read.
function Assert-RecoveryTurnSpent($Run, [string]$Wait, [string]$End, [string]$Rider) {
    $pair = $Rider, ($Rider + 'Mount'); $ids = @($Run.steps | ForEach-Object { [string]$_.id }); $i = [Array]::IndexOf($ids, $Wait); $j = $(if ($End) { [Array]::IndexOf($ids, $End) } else { $i })
    if ($i -lt 0 -or $j -lt $i) { throw "The run has no turn from $Wait to $End." }; $steps = @(@($Run.steps)[$i..$j]); $until = $steps[0].done.f
    # It is one turn: the one the rider began last before the wait was over, which nobody ended or followed until the step that ends it.
    $turns = @($Run.events | Where-Object { [string]$_.k -ceq 'turn' } | Sort-Object n); $begun = @($turns | Where-Object { [string]$_.phase -ceq 'start' -and [string]$_.unit -ceq $Rider -and $_.f -le $until }); if (-not $begun.Count) { throw "$Wait shows no turn of $Rider." }; $begun = $begun[-1]
    $inside = @($ids[$i..$(if ($j -gt $i) { $j - 1 } else { $j })]); $other = @($turns | Where-Object { $_.n -gt $begun.n -and $inside -ccontains [string]$_.step -and ([string]$_.phase -ceq 'end' -or $pair -cnotcontains [string]$_.unit) }); if ($other.Count) { throw "The turn of $Rider that $Wait waited for was over in $($other[0].step) (row $($other[0].n))." }
    foreach ($step in @($steps | Select-Object -Skip 1)) { if (@($Run.events | Where-Object { [string]$_.step -ceq [string]$step.id -and (([string]$_.k -ceq 'command' -and $pair -ccontains [string]$_.unit) -or ([string]$_.k -ceq 'attack' -and $pair -ccontains [string]$_.by)) }).Count -and (Assert-RecoveryOwnTurn $Run ([string]$step.id) $Rider) -ne $begun.n) { throw "$($step.id) is not in the turn that $Wait waited for." } }
    foreach ($unit in $pair) { $left = @(0.0, 0.0, 0.0); $orders = @{}
        foreach ($step in $steps) { $name = [string]$step.id; $is = @{}; foreach ($side in 'before','after') { $is[$side] = @(@($step.$side | Where-Object { [string]$_.unit -ceq $unit } | ForEach-Object { $_.actions })) }
            # Putting another unit somewhere shows only that unit.
            if ([string]$step.do -ceq 'place' -and -not $is.before.Count -and -not $is.after.Count) { $is.before = $left; $is.after = $left }
            foreach ($side in 'before','after') { if ($is[$side].Count -lt 3 -or @(@($is[$side])[0..2] | Where-Object { -not (Test-KmcPlanNumber $_) }).Count) { throw "$name does not show the actions of $unit." } }
            $ready = $name -ceq $Wait; if ($ready -and @(@($is.after)[0..2] | Where-Object { [double]$_ -ne 0 }).Count) { throw "$Wait ended with $unit at $(@($is.after)[0..2] -join '/'), and its turn had just begun." }
            if (-not $ready -and @(0..2 | Where-Object { [double]$is.before[$_] -ne [double]$left[$_] }).Count) { throw "$name began with $unit at $(@($is.before)[0..2] -join '/'), and the step before had left it at $(@($left)[0..2] -join '/')." }
            $due = $(if ($End -and $name -ceq $End) { ,@(6.0, [Math]::Max(3.0, [double]$left[1]), 6.0) })
            $left = Get-RecoverySpent $Run $name $unit $left $is.after $due $orders $(if ($ready) { $begun.n } else { -1 })
            if (@(0..2 | Where-Object { [double]$is.after[$_] -ne [double]$left[$_] }).Count) { throw "$(if ($due) { "The end of the turn in $name" } else { $name }) left $unit at $(@($is.after)[0..2] -join '/'), not at $($left -join '/')." } } }
}
# An ordinary attack from the saddle in turns: one click, whose order is held until the animal has struck too. The rider's part ($Step) costs the rider one
# standard action (Assert-ChosenPaidAttack reads it swing by swing) and the animal nothing. The animal's part ($Own) follows once the rider's command is over: one
# command of the pair's own kind, on the target of the click. It owes nothing as it begins, nothing is spent as its first swing falls, and the act of that swing
# shows the whole price: one standard action, and the move action too if it is a full attack. Later swings of the command cost nothing more. Its reactions are free
# and are left alone. So it stays through the player's Stop ($Stop), which ends the command and costs and returns nothing. The whole turn, up to its
# end in $End, is read by Assert-RecoveryTurnSpent. (An animal that had walked a part of its move action
# in the same turn would lose the rest of it at the Stop; these plans let it stand, so it has to begin with everything.)
function Assert-RecoveryAttackCost($Run, [string]$Step, [string]$Own, [string]$Stop, [string]$End, [string]$Rider, [string]$Target) {
    $pet = $Rider + 'Mount'; $steps = $Step, $Own, $Stop, $End; $its = @($Run.events | Where-Object { [string]$_.step -cin $steps -and (([string]$_.k -ceq 'command' -and [string]$_.unit -ceq $pet -and [string]$_.type -cne 'UnitAttackOfOpportunity') -or ([string]$_.k -ceq 'attack' -and [string]$_.by -ceq $pet -and $_.opportunity -ne $true)) } | Sort-Object n)
    if (@($its | Where-Object { [string]$_.step -ceq $Step }).Count) { throw "$Step holds an act of ${Rider}'s animal inside its rider's own attack." }
    $late = @($its | Where-Object { [string]$_.step -ceq $End }) + @($Run.events | Where-Object { [string]$_.step -cin $Own, $Stop, $End -and (([string]$_.k -ceq 'attack' -and [string]$_.by -ceq $Rider -and $_.opportunity -ne $true) -or ([string]$_.k -ceq 'command' -and [string]$_.unit -ceq $Rider -and [string]$_.type -cne 'UnitAttackOfOpportunity' -and ([string]$_.phase -cne 'end' -or $_.command -ne (Get-KmcPlanRow $Run $Step).result.order))) })
    if ($late.Count) { throw "$($late[0].step) holds another act of ${Rider}'s pair than the attack of $Step and $Own (row $($late[0].n))." }
    $rows = @($its | Where-Object { [string]$_.k -ceq 'command' }); $swings = @($its | Where-Object { [string]$_.k -ceq 'attack' }); $start = @($rows | Where-Object { [string]$_.phase -ceq 'start' }); $acts = @($rows | Where-Object { [string]$_.phase -ceq 'act' })
    if ($start.Count -ne 1 -or $acts.Count -lt 1 -or $swings.Count -ne $acts.Count) { throw "$Own shows $($start.Count) orders, $($swings.Count) swings and $($acts.Count) acts of ${Rider}'s animal, and not its one attack." }
    $order = $start[0].command; if (@($rows | Where-Object { $_.command -ne $order -or [string]$_.type -cne 'MountedPairAttackCommand' -or $_.free -isnot [bool] -or $_.free -or [string]$_.action -cne 'Standard' -or [string]$_.to -cne $Target }).Count) { throw "$Own holds another act of ${Rider}'s animal than its one attack on $Target." }
    $over = @($Run.events | Where-Object { [string]$_.step -cin $Step, $Own -and [string]$_.k -ceq 'command' -and [string]$_.unit -ceq $Rider -and [string]$_.phase -ceq 'end' -and $_.command -eq (Get-KmcPlanRow $Run $Step).result.order })
    if ($over.Count -ne 1 -or [string]$over[0].result -cne 'Success' -or $over[0].n -gt $start[0].n) { throw "${Rider}'s animal began its attack in $Own before the one of its rider was over." }
    $ended = @($rows | Where-Object { [string]$_.phase -ceq 'end' }); if ($ended.Count -ne 1 -or [string]$ended[0].result -cnotin 'Interrupt','Success' -or $ended[0].n -lt $acts[-1].n) { throw "The attack of ${Rider}'s animal in $Own was not over once, after its last act, with the Stop in $Stop." }
    $his = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'command' -and [string]$_.unit -ceq $Rider -and [string]$_.phase -ceq 'start' -and $_.command -eq (Get-KmcPlanRow $Run $Step).result.order }); $owed = Get-KmcPlanField $(if ($his.Count -eq 1) { $his[0] }) 'owed'; if (-not (Test-KmcPlanNumber $owed) -or [double]$owed -ne 0) { throw "$Rider began its attack in $Step with '$owed' of a standard action still to wait for." }
    $owed = Get-KmcPlanField $start[0] 'owed'; if (-not (Test-KmcPlanNumber $owed) -or [double]$owed -ne 0) { throw "${Rider}'s animal began its attack in $Own with '$owed' of a standard action still to wait for." }
    $was = @(@((Get-KmcPlanRow $Run $Own).before | Where-Object { [string]$_.unit -ceq $pet })[0].actions); if ($was.Count -lt 3 -or @(@($was)[0..2] | Where-Object { -not (Test-KmcPlanNumber $_) }).Count -or @(@($was)[0..2] | Where-Object { [double]$_ -ne 0 }).Count) { throw "$Own does not begin with every action of ${Rider}'s animal unspent." }
    if ($swings[0].full -isnot [bool]) { throw "$Own does not say whether ${Rider}'s animal made a full attack." }; $price = @(6, $(if ($swings[0].full) { 3 } else { 0 }), 0); $spent = @(0..2 | ForEach-Object { [double]$was[$_] + $price[$_] }); $had = @(0..2 | ForEach-Object { [double]$was[$_] })
    for ($i = 0; $i -lt $acts.Count; $i++) { $swing = $swings[$i]; $act = $acts[$i]
        if ($swing.order -ne $order -or [string]$swing.to -cne $Target -or $swing.charge -or $swing.number -ne $i -or $swing.full -ne $swings[0].full -or $swing.n -lt $start[0].n -or $swing.n -gt $act.n -or ($i -gt 0 -and $swing.n -lt $acts[$i - 1].n)) { throw "$Own swing $i of ${Rider}'s animal is not its attack's own on $Target." }
        $at = @(Get-KmcPlanField (Get-KmcPlanField $swing 'standing') $pet); if ($at.Count -ne 6 -or @($at | Where-Object { -not (Test-KmcPlanNumber $_) }).Count) { throw "$Own does not show the actions of $pet at its swing $i." }
        foreach ($k in 0..2) { if ([double]$at[$k + 2] -ne $had[$k]) { throw "$Own had $pet at $(@($at)[2..4] -join '/') as its swing $i fell, not at $($had -join '/')." } }
        $paid = @(Get-KmcPlanField $act 'paid'); if ($paid.Count -ne 3 -or @($paid | Where-Object { -not (Test-KmcPlanNumber $_) }).Count -or @(0..2 | Where-Object { [double]$paid[$_] -ne $spent[$_] }).Count) { throw "$Own does not show that ${Rider}'s animal paid once for its attack: $($paid -join '/') after swing $i, not $($spent -join '/')." }
        $had = $spent }
    $full = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'attack' -and [string]$_.by -ceq $Rider -and -not $_.opportunity -and $_.full -eq $true }).Count -gt 0
    Assert-RecoverySpent $Run $Step $Rider @(6, $(if ($full) { 3 } else { 0 }), 0); Assert-RecoverySpent $Run $Step $pet @(0, 0, 0)
    Assert-RecoverySpent $Run $Own $Rider @(0, 0, 0); Assert-RecoverySpent $Run $Own $pet $price
    foreach ($unit in $Rider, $pet) { Assert-RecoverySpent $Run $Stop $unit @(0, 0, 0) }
    $turn = Assert-RecoveryOwnTurn $Run $Step $Rider; foreach ($one in @(@($its) + $over | ForEach-Object { [string]$_.step } | Select-Object -Unique)) { if ((Assert-RecoveryOwnTurn $Run $one $Rider) -ne $turn) { throw "$one is not in the turn of $Step." } }
}
# Where a Cavalier's rank comes from: the first one from the choice of the animal itself, which the game leaves without a source, and one at each level from the
# second on from the mount's own progression, which then is its source. The feature that grants the animal is the chosen one's, by the animal.
$script:RecoveryBond = @{ progression = 'a1762daa510ac89e28120399e864437e'; '4016c7db400ab721ff125aef9e65e202' = 'b9cfcda10883b8e6a33f85f7ba829127'; 'b7a14f25d3c94e0d8e6f1a2c5d90e431' = 'ddc68d9a8dd9645929f41037a8efdb9d' }
function Assert-RecoverySource($Run, $Rank, [string]$Owner, [int]$Level, [string]$What, [bool]$Granted = $true) {
    $source = [string](Get-KmcPlanField $Rank 'source'); if ($source -cne $script:RecoveryBond.progression -and -not ($Level -eq 1 -and -not $source)) { throw "$What does not say where the rank comes from: '$source' is not the progression of the Cavalier's mount." }
    $givers = @(Get-KmcPlanField $Rank 'givers'); if ($givers.Count -ne 1 -or [string]$givers[0].progression -cne $script:RecoveryBond.progression -or (@($givers[0].levels) -join ',') -cne ((2..20) -join ',')) { throw "$What does not say where the rank comes from: its givers are not the Cavalier's mount alone, at each level from 2 to 20." }
    $grants = @(Get-KmcPlanField $Rank 'grants' | Where-Object { $null -ne $_ }); $grant = [string]$script:RecoveryBond[(Get-KmcPlanGuid ([string]$Run.units."${Owner}Mount".blueprint))]
    if ($grants.Count -gt 1) { throw "$What has more than one companion feature." }; if (($Granted -and $grants.Count -ne 1) -or @($grants | Where-Object { -not $grant -or [string]$_ -cne $grant }).Count) { throw "$What has another companion feature than the chosen animal's: $($grants -join ', ')." }
}
# The animal of the rank's own look and of a look at everybody, one and the same in level and experience.
function Assert-RecoverySettled($Rank, $Life, [string]$What) { if ([string]$Life.id -cne [string]$Rank.pet -or $Life.level -ne $Rank.petLevel -or $Life.experience -ne $Rank.petExperience) { throw "$What is $($Life.id) of level $($Life.level) with $($Life.experience) experience; the rank had made $($Rank.pet) of level $($Rank.petLevel) with $($Rank.petExperience)." } }
# What a look at everybody shows of a level 3 owner and its companion, the owner's own rank feature included.
function Assert-RecoveryGrades($Owner, $Pet, [string]$What) {
    $rank = @($Owner.features | Where-Object { [string]$_ -clike '1670990255e4fe948a863bafd5dbda5d:*' } | ForEach-Object { ([string]$_).Split(':')[1] }) -join '+'
    $is = "owner level $($Owner.level), rank $rank, companion level $($Pet.level) with $($Pet.experience) experience"
    if ($is -cne 'owner level 3, rank 3, companion level 3 with 5000 experience') { throw "${What}: $is." }
}
# The recorded looks around a retraining: the pair as it was, the new companion in the frame that ends the retraining and later, and in the save.
function Assert-RecoveryRegraded($Run, [string[]]$Before, [string[]]$After, [string]$Save) {
    $then = Get-RecoveryBefore $Run 'gendarme'; $result = (Get-KmcPlanRow $Run 'gendarme').result
    foreach ($look in $Before) { $pet = Get-RecoverySeen $then $look 'riderMount'; Assert-RecoveryGrades (Get-RecoverySeen $then $look 'rider') $pet "The rider and the old companion ($look)"; Assert-RecoverySettled $result.rankBefore $pet "The old companion ($look)" }
    foreach ($look in $After) { $pet = Get-RecoverySeen $Run $look 'riderMount'; Assert-RecoveryGrades (Get-RecoverySeen $Run $look 'rider') $pet "The rider and the new companion ($look)"; Assert-RecoverySettled $result.rankAfter $pet "The new companion, $look" }
    $lives = (Get-KmcPlanRow $Run $Save).result.lives; $pet = Get-RecoveryLife $lives 'riderMount' 'The save'; Assert-RecoveryGrades (Get-RecoveryLife $lives 'rider' 'The save') $pet 'The rider and the new companion in the save'; Assert-RecoverySettled $result.rankAfter $pet 'The new companion in the save'
}
# Every field of a rank that a save, a load or another look at the same moment must leave as it was, its source, givers and companion feature included.
function Assert-RecoverySameRank($Was, $Is, [string]$What) {
    foreach ($field in 'owner','level','experience','rank','source','due','pet','petLevel','petExperience','petNext') { if ([string]$Was.$field -cne [string]$Is.$field) { throw "$What changed the rank's ${field}: $($Was.$field) became $($Is.$field)." } }
    foreach ($field in 'givers','grants') { $a = ConvertTo-Json -InputObject @($Was.$field) -Depth 5 -Compress; $b = ConvertTo-Json -InputObject @($Is.$field) -Depth 5 -Compress; if ($a -cne $b) { throw "$What changed the rank's ${field}: $a became $b." } }
}
# A run without a rest in which the game retrained somebody. Its retraining calls its own Resurrect once on the owner, awake and unhurt, and so leaves one attempt
# and one revival of that owner in the step's first frame. Nobody else, and nothing at another time, is brought back.
function Assert-RecoveryOnlyRetrained($Run, [string]$Step, [string]$Owner) {
    $log = Get-RecoveryLog $Run; $rows = @($log | Where-Object { [string]$_.k -cin 'try','resurrected' } | Sort-Object n); $id = [string]$Run.units.$Owner.id
    $other = @($rows | Where-Object { [string]$_.step -cne $Step -or [string](Get-KmcPlanField $_ 'unit') -cne $Owner -or [string](Get-KmcPlanField $_ 'id') -cne $id -or $null -ne (Get-KmcPlanField $_ 'recovery') -or $null -ne (Get-KmcPlanField $_ 'interval') })
    if ($other.Count) { throw "Somebody was brought back in a run without a rest: $($other[0].k) of $(Get-KmcPlanField $other[0] 'unit') in $($other[0].step)." }
    $at = (Get-KmcPlanRow $Run $Step).f; if ((@($rows | ForEach-Object { [string]$_.k }) -join ',') -cne 'try,resurrected' -or $rows[1].n -ne $rows[0].n + 1 -or $rows[0].f -ne $rows[1].f -or $rows[0].f -ne $at) { throw "$Step is not the one retraining of ${Owner}: $(@($rows | ForEach-Object { "$($_.k) in frame $($_.f)" }) -join ', ')." }
    foreach ($row in $rows) { $is = Get-KmcPlanField $row 'is'; if ($is -isnot [pscustomobject] -or [string]$is.id -cne $id -or $is.conscious -ne $true -or $is.dead -ne $false -or $is.finallyDead -ne $false -or $is.damage -ne 0) { throw "$Step brought $Owner back from something: $(if ($is -is [pscustomobject]) { "$($is.life) with $($is.damage) damage" } else { 'no look at it' })." } }
}
# The owner's companion rank and the animal's own level, with the threshold after it (the game's table: 5,000 for level 3, 9,000 for level 4).
function Assert-RecoveryRank($Run, $Rank, [string]$Owner, [string]$Pet, [string]$What) {
    if ($Rank -isnot [pscustomobject]) { throw "$What says nothing of the owner's companion rank." }
    if ([string]$Rank.owner -cne [string]$Run.units.$Owner.id -or [string]$Rank.pet -cne $Pet) { throw "$What is of another pair: $($Rank.owner) with $($Rank.pet)." }
    Assert-RecoverySource $Run $Rank $Owner 3 $What
    $is = "owner level $($Rank.level), rank $($Rank.rank), due level $($Rank.due), companion level $($Rank.petLevel) with $($Rank.petExperience) of $($Rank.petNext) experience"
    if ($is -cne 'owner level 3, rank 3, due level 3, companion level 3 with 5000 of 9000 experience') { throw "${What}: $is." }
}
# A retraining that records the rank before it, after each level it commits, and after it.
function Assert-RecoveryRetrained($Run, $Result, [string]$Owner, [string]$What) {
    $two = @($Result.mount); if ($two.Count -ne 2 -or -not $two[0] -or -not $two[1] -or [string]$two[0] -ceq [string]$two[1]) { throw "$What granted no new companion." }
    Assert-RecoveryRank $Run $Result.rankBefore $Owner ([string]$two[0]) "$What, before it"; Assert-RecoveryRank $Run $Result.rankAfter $Owner ([string]$two[1]) "$What, after it"
    $new = $false; $each = @($Result.commits); if ($each.Count -ne 3) { throw "$What committed $($each.Count) levels." }
    for ($i = 0; $i -lt 3; $i++) { $due = @(2,3,3)[$i]; if ([string]$each[$i].owner -cne [string]$Run.units.$Owner.id -or $each[$i].level -ne $i + 1 -or $each[$i].rank -ne $i + 1 -or $each[$i].due -ne $due) { throw "$What at its level $($i + 1): owner level $($each[$i].level), rank $($each[$i].rank), due level $($each[$i].due), companion level $($each[$i].petLevel)." }
        # Between two levels the owner has no companion, still the one that is sent away, or the new one. No companion has no level; the old one is as it was; the
        # new one has no more than its due level, the experience of that level or already of the due one, and the next threshold of its level (the game's table).
        if ($null -ne $each[$i].pet -and $two -cnotcontains [string]$each[$i].pet) { throw "$What at its level $($i + 1): a third companion." }
        $pet = [string]$each[$i].pet; $has = "companion level $($each[$i].petLevel) with $($each[$i].petExperience) of $($each[$i].petNext) experience"; $table = @(0,0,2000,5000,9000)
        if (-not $pet) { if ($null -ne $each[$i].petLevel -or $null -ne $each[$i].petExperience -or $null -ne $each[$i].petNext) { throw "$What at its level $($i + 1): no companion, and $has." } }
        elseif (@($each[$i].petLevel, $each[$i].petExperience, $each[$i].petNext | Where-Object { -not (Test-KmcPlanInteger $_) }).Count -or $each[$i].petLevel -lt 0) { throw "$What at its level $($i + 1) does not say what companion there was: $has." }
        elseif ($pet -ceq [string]$two[0]) { if ($new) { throw "$What at its level $($i + 1): the old companion after the new one." }; foreach ($field in 'petLevel','petExperience','petNext') { if ($each[$i].$field -ne $Result.rankBefore.$field) { throw "$What at its level $($i + 1): the old companion changed, $has." } } }
        else { $new = $true; if ($each[$i].petLevel -gt $due -or $table[[int]$each[$i].petLevel], $table[$due] -notcontains $each[$i].petExperience -or $each[$i].petNext -ne $table[[int]$each[$i].petLevel + 1]) { throw "$What at its level $($i + 1): $has, due level $due." } }
        Assert-RecoverySource $Run $each[$i] $Owner ($i + 1) "$What at its level $($i + 1)" ($pet -ceq [string]$two[1]) }
    $kinds = @($Result.sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ','; if ($kinds -cne '25d03c8015ffc2c5485ec5a7251a176b') { throw "$What made no Gendarme." }
}
# The rank and what it made of the companion after each level that an owner gained from the first on, each settled: the measure for a retraining's own levels.
function Assert-RecoveryLevels($Run, [string]$Owner, [string]$Pet) {
    $each = @(Get-KmcPlanField $Run.actors.$Owner 'ranks'); if ($each.Count -ne 3) { throw "$Owner has the rank of $($each.Count) levels, not of three." }
    for ($i = 0; $i -lt 3; $i++) {
        $one = $each[$i]; if ([string]$one.owner -cne [string]$Run.units.$Owner.id -or [string]$one.pet -cne $Pet) { throw "$Owner at level $($i + 1): another pair." }
        Assert-RecoverySource $Run $one $Owner ($i + 1) "$Owner at level $($i + 1)"
        $is = "level $($one.level), rank $($one.rank), due level $($one.due), companion level $($one.petLevel) with $($one.petExperience) of $($one.petNext) experience"
        $right = @('level 1, rank 1, due level 2, companion level 2 with 2000 of 5000 experience','level 2, rank 2, due level 3, companion level 3 with 5000 of 9000 experience','level 3, rank 3, due level 3, companion level 3 with 5000 of 9000 experience')[$i]
        if ($is -cne $right) { throw "$Owner at $is, where the game's table has $right." }
    }
}
# Is this a look at one unit, as the driver and the record of the lives both take it?
# The driver writes a unit down in one of two ways: its life and whose it is, or, where a step looks at the plan's own people, also what it is and has. A look
# that lacks a field of its kind is no look: no rule may pass over what was not written down. (Whether it has its own mind, 'ai', came later; the
# save asks for that by itself.)
$script:RecoveryShort = 'id','blueprint','life','conscious','dead','finallyDead','deathDoor','resurrectOnRest','forceKill','hp','damage','nonLethal','maxHp','constitution','negativeLevels','conditions','isPet','master','pet','generation','party','listed','inGame','inState','awake','hidden','view','controllable','area'
$script:RecoveryNumbers = 'n','frame','hp','damage','nonLethal','maxHp','constitution','negativeLevels','resurrectOnRest','level','experience','attributeDamage','attributeDrain'
$script:RecoveryAnswers = 'conscious','dead','finallyDead','deathDoor','forceKill','isPet','party','listed','inGame','inState','awake','hidden','view','controllable','ai'
$script:RecoveryFull = $script:RecoveryShort + @('n','frame','seconds','name','customName','portrait','attributeDamage','attributeDrain','at','level','experience','petsOfMaster','features','buffs','equipment')
function Test-RecoveryLook($Value) { return $Value -is [pscustomobject] -and $Value.PSObject.Properties['hp'] -and $Value.PSObject.Properties['finallyDead'] -and $Value.PSObject.Properties['id'] }
# Everything a step recorded was recorded in it: its looks, the rows of the record of the lives and the events of the fight lie between the frame in which it began
# and the one in which it was over, and the next step begins no earlier.
function Assert-RecoveryWithin($Run) {
    $span = @{}; $last = 0
    foreach ($row in $Run.steps) { $end = Get-KmcPlanField (Get-KmcPlanField $row 'done') 'f'; if (-not (Test-KmcPlanInteger $end) -or -not (Test-KmcPlanInteger $row.f) -or $end -lt $row.f -or $row.f -lt $last) { throw "$($row.id) does not lie after the step before it, or was not over." }; $last = $end; $span[[string]$row.id] = @($row.f, $end)
        foreach ($field in $row.result.PSObject.Properties) { $all = $(if (Test-RecoveryLook $field.Value) { ,@($field.Value) } elseif ($field.Value -is [pscustomobject]) { ,@($field.Value.PSObject.Properties | ForEach-Object { $_.Value }) } else { ,@() })
            # The lists of those without an owner have no frame of their own; they are taken with the look of the same name.
            foreach ($look in $all) { if (-not (Test-RecoveryLook $look) -or $field.Name -ceq 'others') { continue }; $f = Get-KmcPlanField $look 'frame'; if ($null -eq $f -or $f -lt $row.f -or $f -gt $end) { throw "A look of $($row.id) ($($field.Name)) is of frame $f, and the step lasted from $($row.f) to $end." } } }
        # The pair as a save writes it down, at its request and when it is written.
        foreach ($name in 'atSave','committed') { $pair = Get-KmcPlanField $row.result $name; if ($null -eq $pair) { continue }; $f = Get-KmcPlanField $pair 'frame'; if ($null -eq $f -or $f -lt $row.f -or $f -gt $end) { throw "The pair of $($row.id) ($name) is of frame $f, and the step lasted from $($row.f) to $end." } } }
    # Every step that confirmed a death, whoever died, in the order in which the driver goes: the last damage, the looks after it, the game's own words of the death,
    # the confirmation, the looks at the end. The looks and the confirmation also say after which row of the lives they were taken.
    foreach ($row in $Run.steps) { $dead = Get-KmcPlanField $row.result 'killed'; if ($dead -isnot [pscustomobject]) { continue }; $who = $null
        foreach ($name in 'ready','hurt','left') { $looks = Get-KmcPlanField $row.result $name; if ($null -eq $looks) { if ($name -ceq 'ready') { continue }; throw "$($row.id) has no look '$name' at its death." }; $found = $false
            foreach ($one in $looks.PSObject.Properties) { $look = $one.Value; if ($null -eq $look) { continue }; if ([string]$look.id -ceq [string]$dead.id) { $found = $true; $who = $one.Name }
                if ($(if ($name -ceq 'left') { $look.frame -lt $dead.frame -or $look.n -lt $dead.n } else { $look.frame -gt $dead.frame -or $look.n -gt $dead.n })) { throw "$($row.id) confirmed the death of $($dead.name) before it happened, or was over before it was confirmed ($name of $($one.Name))." } }
            if (-not $found) { throw "$($row.id) does not show whom it killed ($name)." } }
        $hits = @($Run.events | Where-Object { [string]$_.k -ceq 'deal' -and [string]$_.step -ceq [string]$row.id -and [string]$_.to -ceq $who -and -not (Get-KmcPlanField $_ 'fake') } | ForEach-Object { $_.f } | Sort-Object)
        if ($hits.Count) { foreach ($one in $row.result.hurt.PSObject.Properties) { if ($null -ne $one.Value -and $one.Value.frame -lt $hits[-1]) { throw "$($row.id) looked at the wound of $($dead.name) before the damage: frame $($one.Value.frame), damage in $($hits[-1])." } } }
        $log = Get-RecoveryLog $Run; $late = @($log | Where-Object { [string]$_.step -ceq [string]$row.id -and [string](Get-KmcPlanField $_ 'id') -ceq [string]$dead.id -and [string]$_.k -cin 'life','finally' -and ($_.f -gt $dead.frame -or $_.n -gt $dead.n) }); if ($late.Count) { throw "$($row.id) confirmed the death of $($dead.name) before it happened, or was over before it was confirmed (row $($late[0].n))." } }
    # Where a step dealt damage to somebody who died in it, the game's own words of that death, the change of life and the final one, are not of before the last
    # of that damage: of everybody, a companion, a person or a creature called up.
    $dealt = @{}; foreach ($one in @($Run.events | Where-Object { [string]$_.k -ceq 'deal' -and -not (Get-KmcPlanField $_ 'fake') })) { $key = "$($one.step) $($one.to)"; if (-not $dealt.ContainsKey($key) -or $dealt[$key] -lt $one.f) { $dealt[$key] = $one.f } }
    $log = Get-RecoveryLog $Run; foreach ($one in $log) { if ([string]$one.k -cne 'finally' -and -not ([string]$one.k -ceq 'life' -and [string]$one.state -ceq 'Dead')) { continue }; $key = "$($one.step) $(Get-KmcPlanField $one 'unit')"
        if ($dealt.ContainsKey($key) -and $one.f -lt $dealt[$key]) { throw "The game had $($one.unit) dead in $($one.step) before the damage that is said to have killed it ($($one.k) in frame $($one.f), damage in $($dealt[$key]))." } }
    foreach ($list in @('The record of the lives', (Get-RecoveryLog $Run)), @('The fight', @($Run.events))) { foreach ($one in $list[1]) { $own = $span[[string]$one.step]; if ($null -eq $own) { if ([string]$one.step -cin 'load','finish') { continue }; throw "$($list[0]) has row $($one.n) of the unknown step $($one.step)." }
        if ($one.f -lt $own[0] -or $one.f -gt $own[1]) { throw "$($list[0]) has row $($one.n) ($($one.k)) of $($one.step) in frame $($one.f), and the step lasted from $($own[0]) to $($own[1])." } } }
}
# Who is in a mounted pair, by the number the product's own registry has for it, in every look. A pair is known by its id; the number is counted by each
# relationship service for itself, so two pairs at one time may have the same one, and a later pair a lower one. From the mount that made the pair to the step that ends it (the
# player's Dismount, or the blow or wound that unseats) both have this pair's number, and nobody has one at any other time. In the step that ends it the calls
# of the game around the fall may still find it; once it is gone it is gone, and what the step leaves behind has none.
function Assert-RecoveryPairs($Run, $Looks) {
    $spans = @{}; $i = 0; $made = @{}; $declared = @{}; foreach ($one in $Run.plan.steps) { $declared[[string]$one.id] = $one }
    foreach ($row in $Run.steps) { $i++; $want = $declared[[string]$row.id]
        $of = $(if ([string]$row.do -ceq 'dismount') { $who = [string](Get-KmcPlanField $want 'actor'); $(if ($who) { $who } else { 'rider' }) } elseif ((Get-KmcPlanField $want 'unseats') -eq $true -or (Get-KmcPlanField $row.result 'unseated') -eq $true) { $who = [string](Get-KmcPlanField $want 'target'); if (-not $who) { $who = [string](Get-KmcPlanField $want 'unit') }; $who -creplace 'Mount$', '' })
        if ($of -and $spans.ContainsKey($of) -and $spans[$of][-1].to -eq [int]::MaxValue) { $spans[$of][-1].to = $i; $spans[$of][-1].by = [string]$row.id }
        $new = $(if ([string]$row.do -ceq 'mount') { Get-KmcPlanField $row.result 'pair' }); if ($null -eq $new) { continue }
        $rider = $(foreach ($unit in $Run.units.PSObject.Properties) { if ([string]$unit.Value.id -ceq [string]$new.rider) { $unit.Name } }); if (-not $rider -or $rider -is [array]) { throw "$($row.id) made a pair of somebody unknown." }
        if (-not (Test-KmcPlanInteger $new.generation) -or $new.generation -lt 1) { throw "$($row.id) made a pair without a number." }
        if ($made.ContainsKey([string]$new.id)) { throw "$($row.id) made no new pair: $($new.id) is the one of $($made[[string]$new.id])." }; $made[[string]$new.id] = [string]$row.id
        $its = @([string]$Run.units."${rider}Mount".id) + @(foreach ($s in $Run.steps) { if ([string]$s.do -ceq 'retrain' -and [string]$declared[[string]$s.id].actor -ceq $rider) { @(Get-KmcPlanField $s.result 'mount') } }); if ($its -cnotcontains [string]$new.mount) { throw "$($row.id) put $rider on another animal than its companion." }
        if (-not $spans.ContainsKey($rider)) { $spans[$rider] = @() } elseif ($spans[$rider][-1].to -eq [int]::MaxValue) { throw "$rider mounted in $($row.id) and still had a pair." }
        $spans[$rider] += [pscustomobject]@{ from = $i; to = [int]::MaxValue; by = ''; number = $new.generation } }
    foreach ($name in $Looks.Keys) { $mine = $spans[($name -creplace 'Mount$', '')]; $gone = @{}
        foreach ($one in $Looks[$name]) { if (-not $one.look.PSObject.Properties['generation']) { throw "$($one.where) does not say whether $name is in a pair." }; $has = $one.look.generation
            $span = $mine | Where-Object { $null -ne $_ -and $one.in -ge $_.from -and $one.in -le $_.to } | Select-Object -Last 1
            if ($null -eq $span) { if ($null -ne $has) { $last = $mine | Where-Object { $null -ne $_ -and $_.to -lt $one.in } | Select-Object -Last 1; throw "$name is in the pair $has in $($one.where)$(if ($null -ne $last) { ", and $($last.by) had ended its last one" })." }; continue }
            if ($null -ne $has -and $has -ne $span.number) { throw "$name is in the pair $has in $($one.where), and its own is $($span.number)." }
            if ($one.in -eq $span.to) { if ($null -eq $has) { $gone[$span.number] = $one.where } elseif ($gone.ContainsKey($span.number) -or $one.field -cnotin 'row','hurt') { throw "$name is still in the pair $has in $($one.where), after $($span.by) ended it." } }
            elseif ($null -eq $has -and $one.in -gt $span.from) { throw "$name is in no pair in $($one.where), and nothing had ended the pair $($span.number)." } } }
}
# What the steps wrote down of a unit beside the looks (its life and hit points as a step began and ended, and as an observation asked for it), each in the frame
# of that moment: the same as the last look or row before it says, of the dead also the hit points. Before a step's beginning and an observation stand the looks
# of all steps before it, before its end also its own; so a death that the step has already shown is not undone in the same frame. A unit without an earlier look
# is held against its first one. After a retraining the looks at the old companion are no longer those of the name.
function Assert-RecoveryStates($Run, $Looks) {
    # The fight's own list has every change of life that the record of the lives has, and no other one.
    if (-not (Get-KmcPlanField $Run 'loading')) {
        $told = @($Run.events | Where-Object { [string]$_.k -ceq 'life' -and $Looks.ContainsKey([string]$_.unit) } | ForEach-Object { "$($_.unit) $($_.state) with $($_.hp) hit points in frame $($_.f)" } | Sort-Object)
        $kept = @((Get-RecoveryLog $Run) | Where-Object { [string]$_.k -ceq 'life' -and $Looks.ContainsKey([string]$_.unit) } | ForEach-Object { "$($_.unit) $($_.state) with $($_.is.hp) hit points in frame $($_.f)" } | Sort-Object)
        if (($told -join '; ') -cne ($kept -join '; ')) { throw "The fight's list and the record of the lives differ: $(@(Compare-Object $told $kept | ForEach-Object { $_.InputObject }) -join '; ')." } }
    $i = 0; $sent = @{}; $places = @($Run.steps | ForEach-Object { [string]$_.id })
    foreach ($row in $Run.steps) { if ([string]$row.do -cne 'observe') { continue }; $units = Get-KmcPlanField $row.result 'units'; if ($null -eq $units) { continue }; $asked = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]
        if ((@($units | ForEach-Object { $_.unit }) -join ',') -cne (@(Get-KmcPlanField $asked 'units') -join ',')) { throw "$($row.id) did not look at whom it was to look at." } }
    foreach ($row in $Run.steps) { $i++; foreach ($list in @('before', (Get-KmcPlanField $row 'before'), $row.f), @('after', (Get-KmcPlanField $row 'after'), (Get-KmcPlanField (Get-KmcPlanField $row 'done') 'f')), @('units', (Get-KmcPlanField $row.result 'units'), $row.f)) { foreach ($one in @($list[1])) {
        if ($null -eq $one) { continue }; $name = [string]$one.unit; if (-not $Looks.ContainsKey($name)) { continue }; $where = "$name in $($list[0]) of $($row.id)"
        if ($null -eq (Get-KmcPlanField $one 'life') -or $null -eq (Get-KmcPlanField $one 'hp') -or $null -eq (Get-KmcPlanField $one 'f')) { throw "$where does not say whether it lives." }
        if ($one.f -ne $list[2]) { throw "$where is of frame $($one.f), not of $($list[2])." }
        $by = $null; foreach ($look in $Looks[$name]) { if ($sent.ContainsKey($name) -and $sent[$name] -ccontains $look.id) { continue }
            if ($(if ($list[0] -ceq 'after') { $look.in -le $i -and $look.f -le $one.f } else { $look.in -lt $i })) { $by = $look } elseif ($null -eq $by) { $by = $look; break } }
        if ($null -eq $by) { throw "No look shows $where." }
        if ([string]$by.look.life -cne [string]$one.life -or ([string]$one.life -ceq 'Dead' -and $by.look.hp -ne $one.hp)) { throw "$where is $($one.life) with $($one.hp) hit points, and $($by.where) has it $($by.look.life) with $($by.look.hp)." }
        # The living have the hit points of that look too, except where the plan itself set them since: a wound of 0 heals all, and a new maximum is seen later.
        if ([string]$one.life -ceq 'Conscious') { $sets = @($Run.plan.steps | Where-Object { ([string]$_.do -ceq 'inject' -and [string](Get-KmcPlanField $_ 'unit') -ceq $name -and ($null -ne (Get-KmcPlanField $_ 'damage') -or $null -ne (Get-KmcPlanField $_ 'stat'))) -or ([string]$_.do -cin 'levelUp','retrain' -and [string](Get-KmcPlanField $_ 'actor') -ceq ($name -creplace 'Mount$', '')) } | ForEach-Object { [pscustomobject]@{ plan = $_; in = [Array]::IndexOf($places, [string]$_.id) + 1 } } | Where-Object { ($_.in -gt $by.in -or ($_.in -eq $by.in -and [string]$_.plan.do -cne 'inject')) -and ($_.in -lt $i -or ($_.in -eq $i -and $list[0] -ceq 'after')) })
            if (-not $sets.Count) { if ($one.hp -ne $by.look.hp) { throw "$where has $($one.hp) hit points, and $($by.where) has it with $($by.look.hp)." } }
            elseif ((Get-KmcPlanField $sets[-1].plan 'damage') -is [ValueType] -and $sets[-1].plan.damage -eq 0 -and $one.hp -ne $by.look.maxHp) { throw "$where has $($one.hp) hit points after the plan healed it, not $($by.look.maxHp)." }
            # What was seen of it in the very same step and frame is the same.
            $twin = @($Looks[$name] | Where-Object { $_.in -eq $i -and $_.f -eq $one.f -and $list[0] -ceq 'units' -and $_.look.conscious -eq $true }); if ($twin.Count -and $twin[0].look.hp -ne $one.hp) { throw "$where has $($one.hp) hit points, and $($twin[0].where) has it with $($twin[0].look.hp)." } } } }
        if ([string]$row.do -ceq 'retrain') { $pet = [string]@($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0].actor + 'Mount'; $old = @(Get-KmcPlanField $row.result 'mount'); if ($old.Count -and $old[0]) { $sent[$pet] = @($sent[$pet]) + [string]$old[0] } } }
}
# What the owner's companion rank makes of the animal, by the game's own table: level and experience, in every look at both. The rank itself follows the owner's
# class: a Cavalier or Druid has one for each level, a Ranger three fewer, and a Fighter has those that the plan's own steps gave him since he became one. An
# animal of level 0 is one that was just given to a Fighter and has not been brought up yet. Every look at an owner with an animal also shows the one feature
# that gives it, and no other, and the progression of the Cavalier's mount as long as he is one.
$script:RecoveryGifts = @{ 'e992949eba096644784592dc7f51a5c7' = 'ef4e6551044872b4cb99dff10f707971'; 'f9ef7717531f5914a9b6ecacfad63f46' = 'f9df16ffd0c8cec4d99a0ae6f025a3f8' }
$script:RecoveryDue = @{ 1 = @(2,2000); 2 = @(3,5000); 3 = @(3,5000); 4 = @(4,9000); 5 = @(5,15000); 6 = @(6,23000); 7 = @(6,23000) }
function Assert-RecoveryTable($Run, $Looks) {
    $actors = Get-KmcPlanField $Run.plan 'actors'
    foreach ($name in @($Looks.Keys | Where-Object { $_ -cnotlike '*Mount' -and $Looks.ContainsKey("${_}Mount") })) { $pets = @{}; foreach ($one in $Looks["${name}Mount"]) { if ($one.step -and $one.look.PSObject.Properties['experience']) { $pets["$($one.in) $($one.field)"] = $one } }
        foreach ($one in $Looks[$name]) { if (-not $one.step -or $null -eq $one.look.pet) { continue }; $pet = $pets["$($one.in) $($one.field)"]; if ($null -eq $pet) { continue }
            $class = 'Cavalier'; $level = Get-KmcPlanField (Get-KmcPlanField $actors $name) 'level'; $given = 0; $feature = ''
            for ($k = 0; $k -lt $one.in; $k++) { $s = $Run.steps[$k]; if ([string]$s.do -cnotin 'retrain','levelUp','inject') { continue }; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$s.id })[0]
                if ([string]$s.do -ceq 'inject') { $fact = [string](Get-KmcPlanField $want 'fact'); if ([string](Get-KmcPlanField $want 'unit') -ceq $name) { if ($fact -ceq '1670990255e4fe948a863bafd5dbda5d') { $given++ } elseif ($script:RecoveryGifts.ContainsKey($fact)) { $feature = $fact } }; continue }
                if ([string]$want.actor -cne $name) { continue }; if ([string]$s.do -ceq 'retrain') { $class = [string]$want.class; $given = 0; $feature = $(if ($class -cin 'Ranger','Druid') { (Get-RecoveryTaken $want)[0] } else { '' }) } else { $level = $want.to } }
            if ($null -ne $level -and $one.look.level -ne $level) { throw "$name has level $($one.look.level) in $($one.where), not $level." }
            $rank = @($one.look.features | Where-Object { [string]$_ -clike '1670990255e4fe948a863bafd5dbda5d:*' } | ForEach-Object { [int]([string]$_).Split(':')[1] }); $right = $(if ($class -ceq 'Fighter') { $given } elseif ($class -ceq 'Ranger') { $one.look.level - 3 } else { $one.look.level })
            if ($rank.Count -ne 1 -or $rank[0] -ne $right) { throw "$name, a $class of level $($one.look.level), has the companion rank $($rank -join '+') in $($one.where)." }
            if ($class -ceq 'Cavalier') { foreach ($kind in $script:KmcPlanMounts.Values) { if ($kind[1] -ceq [string]$pet.look.blueprint) { $feature = [string]$kind[0] } } }
            $all = @($script:KmcPlanMounts.Values | ForEach-Object { [string]$_[0] }) + @($script:RecoveryTaken.Keys) + @($script:RecoveryGifts.Keys); $has = @($one.look.features | ForEach-Object { ([string]$_).Split(':')[0] })
            $gives = @($has | Where-Object { $all -ccontains $_ }); if (-not $feature -or $gives.Count -ne 1 -or $gives[0] -cne $feature) { throw "$name, a $class, has the companion features $($gives -join ', ') in $($one.where), not $feature alone." }
            if (($has -ccontains [string]$script:RecoveryBond.progression) -ne ($class -ceq 'Cavalier')) { throw "$name, a $class, $(if ($class -ceq 'Cavalier') { 'lacks' } else { 'still has' }) the progression of the Cavalier's mount in $($one.where)." }
            if ($pet.look.level -eq 0 -and $class -ceq 'Fighter') { continue }
            $due = $script:RecoveryDue[$rank[0]]; if ($null -eq $due -or $pet.look.level -ne $due[0] -or $pet.look.experience -ne $due[1]) { throw "The companion of $name has level $($pet.look.level) with $($pet.look.experience) experience in $($pet.where), and the rank $($rank[0]) makes $(@($due) -join ' with ')." } }
        # The history of its levels, where the run has one, ends in the very animal that the looks find.
        $each = @(Get-KmcPlanField (Get-KmcPlanField (Get-KmcPlanField $Run 'actors') $name) 'ranks' | Where-Object { $null -ne $_ }); if (-not $each.Count) { continue }
        $last = $each[-1]; $due = $script:RecoveryDue[[int]$last.rank]
        $given = [string]$Run.units."${name}Mount".id; foreach ($s in $Run.steps) { if ([string]$s.do -ceq 'retrain' -and [string]@($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$s.id })[0].actor -ceq $name) { $given = [string]@($s.result.mount)[0]; break } }
        if (@($each | Where-Object { [string]$_.pet -cne $given -or [string]$_.owner -cne [string]$Run.units.$name.id }).Count) { throw "$name gained its levels with another companion than $given." }
        if ($null -eq $due -or $last.petLevel -ne $due[0] -or $last.petExperience -ne $due[1]) { throw "$name gained the rank $($last.rank) and a companion of level $($last.petLevel) with $($last.petExperience) experience." } }
}
# The levels an owner gained from the first on, each with the rank and what the game's table entitles the animal to. What the animal had at each is read where
# the animal's own growth is claimed (Assert-RecoveryLevels).
function Assert-RecoveryGained($Run) {
    $table = @(0,2,3,3,4,5,6,6,7,8,9,9,10,11,12,12,13,14,15,15,16); $actors = Get-KmcPlanField $Run 'actors'; if ($null -eq $actors) { return }
    foreach ($actor in $actors.PSObject.Properties) { $each = @(Get-KmcPlanField $actor.Value 'ranks' | Where-Object { $null -ne $_ }); if ($each.Count -lt 2) { continue }
        for ($i = 0; $i -lt $each.Count; $i++) { if ($each[$i].level -ne $i + 1 -or $each[$i].rank -ne $i + 1 -or $each[$i].due -ne $table[$i + 1]) { throw "$($actor.Name) gained level $($i + 1) as level $($each[$i].level) with the rank $($each[$i].rank) and a companion due level $($each[$i].due)." } } }
}
# One settled record of an owner's companion rank against the game's table: whose it is, of which animal, and what level, experience and next threshold it has.
function Assert-RecoveryMade($Rank, [string]$Owner, [string]$Pet, [string]$Class, [int]$Level, [string]$What, [string]$Feature) {
    if ($Rank -isnot [pscustomobject]) { throw "$What does not say what rank there was." }
    if ([string]$Rank.owner -cne $Owner -or [string]$Rank.pet -cne $Pet) { throw "$What is of another pair: $($Rank.owner) with $($Rank.pet)." }
    if (-not $Feature -or (@($Rank.grants) -join ',') -cne $Feature) { throw "$What names another companion feature than ${Feature}: $(@($Rank.grants) -join ', ')." }
    # The Cavalier's rank is his mount's progression's, the first one by the class alone; another class has nothing of that progression left.
    $source = [string]$Rank.source; $givers = @(@($Rank.givers) | Where-Object { $null -ne $_ } | ForEach-Object { [string]$_.progression }); $bond = [string]$script:RecoveryBond.progression
    if ($Class -ceq 'Cavalier') { if (($source -cne $bond -and -not ($Level -eq 1 -and -not $source)) -or ($givers -join ',') -cne $bond) { throw "$What has its rank from '$source' (given by $($givers -join ', ')), not from the Cavalier's mount." }; if ((@(@($Rank.givers)[0].levels) -join ',') -cne ((2..20) -join ',')) { throw "$What has its rank from the Cavalier's mount at the levels $(@(@($Rank.givers)[0].levels) -join ', ')." } }
    elseif ($source -ceq $bond -or $givers -ccontains $bond) { throw "$What still has its rank from the Cavalier's mount." }
    $of = $Level - $(if ($Class -ceq 'Ranger') { 3 } else { 0 }); $due = $script:RecoveryDue[$of]; $next = @{ 2 = 5000; 3 = 9000; 4 = 15000; 5 = 23000 }
    $is = "level $($Rank.level), rank $($Rank.rank), due level $($Rank.due), companion level $($Rank.petLevel) with $($Rank.petExperience) experience"
    if ($null -eq $due -or $is -cne "level $Level, rank $of, due level $($due[0]), companion level $($due[0]) with $($due[1]) experience") { throw "${What}: $is." }
    if ($next.ContainsKey([int]$Rank.petLevel) -and $Rank.petNext -ne $next[[int]$Rank.petLevel]) { throw "${What}: the next level of the companion at $($Rank.petNext) experience, not at $($next[[int]$Rank.petLevel])." }
}
# The one feature that gives the companion, as the driver writes it beside a pair: the same owner and animal in every name for them, one active source, one
# animal of the owner's, and the rank, level and growth that belong together. A Cavalier's Horse and Riding Dog come from the known features.
function Assert-RecoveryGranted($Row, [string]$Owner, [string]$Pet, [string]$Class, [int]$Level, [string]$What, [string]$Blueprint, [string]$Feature) {
    if ($Row -isnot [pscustomobject]) { throw "$What does not show the one feature that gives the companion." }
    $of = $Level - $(if ($Class -ceq 'Ranger') { 3 } else { 0 }); $due = $script:RecoveryDue[$of]; $is = "owner level $($Row.ownerLevel), rank $($Row.rank), companion $($Row.id) of level $($Row.level)"
    if ($null -eq $due -or $is -cne "owner level $Level, rank $of, companion $Pet of level $($due[0])") { throw "The companion's feature in $What has $is." }
    # What animal it is and which feature gives it is known apart from this record: from the plan, or from another look at the same animal.
    if ([string]$Row.blueprint -cne $Blueprint) { throw "The companion's feature in $What gives the animal $($Row.blueprint), not $Blueprint." }
    if (-not $Feature -or [string]$Row.feature -cne $Feature) { throw "The companion in $What comes from another feature: $($Row.feature)." }
    $grows = $(if ($Blueprint -cin $script:KmcPlanMounts['Horse'][1], $script:KmcPlanMounts['RidingDog'][1], $script:KmcPlanMounts['Leopard'][1]) { 4 } else { 7 })
    if (-not (Test-KmcPlanInteger $Row.upgradeAt) -or $Row.upgradeAt -ne $grows -or $Row.upgraded -ne ($of -ge $grows)) { throw "The companion's feature in $What shows the growth $($Row.upgraded) at rank $of, set for $($Row.upgradeAt)." }
    $o = Get-KmcPlanField $Row 'ownership'; if ($null -eq $o -or [string]$o.owner -cne $Owner -or [string]$o.masterId -cne $Owner -or [string]$o.master -cne $Owner -or [string]$o.petId -cne $Pet -or [string]$o.spawnedId -cne $Pet -or $o.sources -ne 1 -or $o.active -ne $true -or (@($o.ofOwner) -join ',') -cne $Pet) { throw "$What does not have the two as each other's own by one active source." }
}
# The animal that another class takes: the end of the plan's chain of choices, each selection to the next. The selections on the way give nobody an animal.
$script:RecoveryTaken = @{ '7db7c50677e39f09feef56f3831fc723' = '4016c7db400ab721ff125aef9e65e202'; '5c8e2b9a417f4d63a1d07e3bf26c9184' = 'b7a14f25d3c94e0d8e6f1a2c5d90e431' }
function Get-RecoveryTaken($Want) {
    $all = @(Get-KmcPlanField $Want 'choices' | Where-Object { $null -ne $_ } | ForEach-Object { $_.PSObject.Properties } | ForEach-Object { $_.Value.PSObject.Properties }); $from = @($all | ForEach-Object { [string]$_.Name })
    $ends = @($all | ForEach-Object { [string]$_.Value } | Where-Object { $from -cnotcontains $_ -and $script:RecoveryTaken.ContainsKey($_) }); if ($ends.Count -ne 1) { throw "$($Want.id) declares $($ends.Count) animals to take." }
    return @($ends[0], $script:RecoveryTaken[$ends[0]])
}
# Every rank and feature that the driver writes down while levels are gained: at the hiring, in a retraining and in a level-up. Runs of before the driver wrote
# ranks have none at all; one that has any must have them all.
function Assert-RecoverySettledRanks($Run, $Looks) {
    $actors = Get-KmcPlanField $Run 'actors'; $wanted = Get-KmcPlanField $Run.plan 'actors'; if ($null -eq $actors -or $null -eq $wanted) { return }
    $writes = @($actors.PSObject.Properties | Where-Object { $null -ne (Get-KmcPlanField $_.Value 'ranks') }).Count + @(foreach ($s in $Run.steps) { if ([string]$s.do -cin 'retrain','levelUp') { foreach ($field in 'ranks','rankBefore','rankAfter','commits') { if ($null -ne (Get-KmcPlanField $s.result $field)) { $field } } } }).Count -gt 0
    foreach ($who in $wanted.PSObject.Properties.Name) { $class = 'Cavalier'; $level = [int]$wanted.$who.level; $owner = [string]$Run.units.$who.id; $actor = Get-KmcPlanField $actors $who
        $mine = @($Run.steps | Where-Object { [string]$_.do -cin 'retrain','levelUp' } | ForEach-Object { $s = $_; [pscustomobject]@{ row = $s; want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$s.id })[0] } } | Where-Object { [string]$_.want.actor -ceq $who })
        $pet = [string]$Run.units."${who}Mount".id; foreach ($one in $mine) { if ([string]$one.row.do -ceq 'retrain') { $pet = [string]@($one.row.result.mount)[0]; break } }
        # One whom the loaded save held was levelled by the run before: his grant and his one rank are of the moment he was found.
        $kept = (Get-KmcPlanField $actor 'saved') -eq $true; $known = $script:KmcPlanMounts[[string]$wanted.$who.mount]; $told = $(if ($kept) { "the save that held $who" } else { "the hiring of $who" }); Assert-RecoveryGranted (Get-KmcPlanField $actor 'granted') $owner $pet $class $level $told $known[1] $known[0]
        # Every look at that animal shows the plan's kind.
        foreach ($one in $Looks["${who}Mount"]) { if ([string]$one.look.id -ceq $pet -and $one.look.PSObject.Properties['blueprint'] -and [string]$one.look.blueprint -cne $known[1]) { throw "The companion of $who is $($one.look.blueprint) in $($one.where), not the plan's $($wanted.$who.mount)." } }
        if ($kept) { $each = @(Get-KmcPlanField $actor 'ranks' | Where-Object { $null -ne $_ }); if ($writes -and $each.Count -ne 1) { throw "$who of the save has the rank of $($each.Count) moments, not of one." }; foreach ($one in $each) { Assert-RecoveryMade $one $owner $pet 'Cavalier' $level "$who as the save had it" $known[0] } }
        else {
            $each = @(Get-KmcPlanField $actor 'ranks' | Where-Object { $null -ne $_ }); if ($writes -and $each.Count -ne $level) { throw "$who has the rank of $($each.Count) levels, not of $level." }
            for ($i = 0; $i -lt $each.Count; $i++) { Assert-RecoveryMade $each[$i] $owner $pet 'Cavalier' ($i + 1) "$who at level $($i + 1)" $known[0] } }
        foreach ($one in $mine) { $id = [string]$one.row.id; $r = $one.row.result
            if ([string]$one.row.do -ceq 'levelUp') { $to = [int]$one.want.to; Assert-RecoveryGranted (Get-KmcPlanField $r 'granted') $owner $pet $class $to "the end of $id" $known[1] $known[0]
                $each = @(Get-KmcPlanField $r 'ranks' | Where-Object { $null -ne $_ }); if ($writes -and $each.Count -ne $to - $level + 1) { throw "$id has the rank of $($each.Count) levels." }
                for ($i = 0; $i -lt $each.Count; $i++) { Assert-RecoveryMade $each[$i] $owner $pet $class ($level + $i) "$id at level $($level + $i)" $known[0] }; $level = $to; continue }
            if ($writes) { Assert-RecoveryMade (Get-KmcPlanField $r 'rankBefore') $owner $pet $class $level "$id, before it" $known[0] }
            $class = [string]$one.want.class; $pet = [string]@($r.mount)[1]; $mount = [string](Get-KmcPlanField $one.want 'mount'); $known = $(if ($class -ceq 'Cavalier') { $script:KmcPlanMounts[$mount] } elseif ($class -cne 'Fighter') { Get-RecoveryTaken $one.want }); $after = Get-KmcPlanField $r 'rankAfter'
            if ($writes) { $each = @(Get-KmcPlanField $r 'commits' | Where-Object { $null -ne $_ }); if ((@($each | ForEach-Object { "$($_.owner) $($_.level)" }) -join ',') -cne (@(1..$level | ForEach-Object { "$owner $_" }) -join ',')) { throw "$id did not commit the levels 1 to $level one after the other." } }
            if ($class -ceq 'Fighter') { if (-not $writes) { continue }; if ($null -eq $after -or $null -ne $after.pet) { throw "$id left $who a companion, or does not say." }
                # Nothing of a companion is left: no rank, nothing that gives one or an animal, and no level of an animal.
                $rest = @($after.givers | Where-Object { $null -ne $_ } | ForEach-Object { [string]$_.progression }) + @($after.grants | Where-Object { $null -ne $_ }) + @($after.source, $after.petLevel, $after.petExperience, $after.petNext | Where-Object { $null -ne $_ })
                if ([string]$after.owner -cne $owner -or $after.level -ne $level -or $after.rank -ne 0 -or $rest.Count) { throw "$id left $who, of level $($after.level), the companion rank $($after.rank) and $($rest.Count) more of a companion: $($rest -join ', ')." }; continue }
            if ($writes) { Assert-RecoveryMade $after $owner $pet $class $level "$id, after it" $known[0] }
            if ($class -ceq 'Cavalier') { $each = @(Get-KmcPlanField $r 'ranks' | Where-Object { $null -ne $_ }); if ($writes) { if ($each.Count -ne 1) { throw "$id settled $($each.Count) levels, not one." }; Assert-RecoveryMade $each[0] $owner $pet $class $level "$id, settled" $known[0]; Assert-RecoverySameRank $each[0] $after "The end of $id" } }
            else { $each = @(Get-KmcPlanField $r 'companionLevels' | Where-Object { $null -ne $_ }); if ($each.Count -ne 1) { throw "$id shows the taken companion $($each.Count) times." }; $seen = @($Looks["${who}Mount"] | Where-Object { [string]$_.look.id -ceq $pet -and $_.look.PSObject.Properties['blueprint'] }); if (-not $seen.Count -or @($seen | Where-Object { [string]$_.look.blueprint -cne $known[1] }).Count) { throw "No look shows the companion that $id gave, or one shows another animal." }; Assert-RecoveryGranted $each[0] $owner $pet $class $level "the end of $id" $known[1] $known[0] } } }
}
# Raise Dead or Resurrection asked about: whom the game was asked about lay dead, or stood, in the very moment of the question.
function Assert-RecoveryAsked($Run, [string]$Step, [string[]]$Alive, [string[]]$Dead) {
    $row = Get-KmcPlanRow $Run $Step; $is = (@(Get-KmcPlanField $row.result 'units' | Where-Object { $null -ne $_ }) | ForEach-Object { if ($_.f -ne $row.f) { throw "$Step saw $($_.unit) in another moment." }; "$($_.unit)=$($_.life)" }) -join ' '
    $right = (@($Run.plan.steps | Where-Object { [string]$_.id -ceq $Step })[0].units | ForEach-Object { "$_=$(if ($Dead -ccontains [string]$_) { 'Dead' } elseif ($Alive -ccontains [string]$_) { 'Conscious' })" }) -join ' '
    if ($is -cne $right) { throw "$Step asked about $is, not about $right." }
}
# The whole run at once, whatever its plan asks of it: every look at every unit, in every step and in every row of the record of the lives, has to agree with
# every other one. The plan's own cases read chosen moments; a contradiction in any other moment is found here. In each look the life state, its flags and the
# hit points say the same. A name is one and the same unit all the time. An owner and the companion have each other, in both directions, or neither has one.
# Nobody dies, comes back or loses hit points while dead without a row of the record between the two looks that says so. Level, experience and companion rank
# change by a step that gives levels and by nothing else, and are what the owner's rank makes by the game's table. The number of a mounted pair is there from the
# mount to its end and at no other time. What the steps wrote down beside the looks says the same as they do.
# Whom a look at several has to show, said by the plan and never by the look: an observation those it was asked for; the looks around a declared death the dead
# one and its owner; every other look everybody whom the plan has by then: its own people and their animals, those of the earlier save, and whom it has set
# down or called; not an animal that its owner has lost.
function Get-RecoveryPeople($Run, [int]$In, $Want, [string]$Field) {
    $asked = @(Get-KmcPlanField $Want 'units' | Where-Object { $null -ne $_ } | ForEach-Object { [string]$_ }); if ([string]$Want.do -ceq 'observe' -and $asked.Count) { return $asked }
    $late = @(); $lost = @(); $k = 0
    foreach ($row in $Run.steps) { $k++; $step = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]; $as = [string](Get-KmcPlanField $step 'as'); if ($as -and $k -ge $In) { $late += $as }
        if ($k -lt $In -and $null -ne (Get-KmcPlanField $row.result 'released')) { $lost += [string]$step.unit + 'Mount' } }
    foreach ($step in $Run.plan.steps) { $as = [string](Get-KmcPlanField $step 'as'); if ($as -and @($Run.steps | Where-Object { [string]$_.id -ceq [string]$step.id }).Count -eq 0) { $late += $as } }
    if ($Field -cin 'ready','hurt','left' -or ($Field -ceq 'last' -and [string]$Want.do -cne 'camp')) {
        $dead = [string](Get-KmcPlanField $Want 'target'); if (-not $dead) { $dead = [string](Get-KmcPlanField $Want 'unit') }; if (-not $dead) { $dead = 'riderMount' }
        return @(if ($dead -clike '*Mount' -and $lost -cnotcontains $dead) { $dead -creplace 'Mount$', '' }) + $dead }
    return @($Run.units.PSObject.Properties | ForEach-Object { $_.Name } | Where-Object { $late -cnotcontains $_ -and $lost -cnotcontains $_ })
}
# What the driver writes for every step, look, log row and event, measured over all recorded games that were played to their end: each of these fields is there,
# and has a value of its kind. A part that is missing, empty of its value or of another kind is no observation, and a check must not pass for want of one.
# s text, e text that may be empty, i whole number, n number, b yes or no, o anything with fields, l a list, m one for each name, @ a form of this table, ? may
# have no value, / either. A form that begins with + has the fields of that one too. did.* are the results by what the plan asked of the step.
$script:RecoveryFormText = @'
state: unit=s f=i combat=b life=s hp=i conditions=l:s buffs=l:@buff
buff: buff=s instance=i
short: id=s blueprint=s area=s life=s conscious=b dead=b finallyDead=b deathDoor=b forceKill=b hp=i damage=i nonLethal=i maxHp=i constitution=i negativeLevels=i resurrectOnRest=i conditions=l:s isPet=b master=s? pet=s? generation=i? party=b listed=b inGame=b inState=b awake=b hidden=b view=b controllable=b
look: +short n=i frame=i seconds=n name=s customName=e portrait=s at=l:n level=i experience=i attributeDamage=i attributeDrain=i petsOfMaster=l?:s features=l:s buffs=l:s equipment=l:s
stranger: +short leaving=b level=i
gone: missing=b id=s n=i frame=i last=@short
listed: unit=s id=s finallyDead=b resurrectOnRest=i is=@short other=@short?
step: +loaded before=l:@state after=l:@state
loaded: id=s do=s f=i done=@done result=o
done: f=i
event: n=i f=i k=s step=s
row: n=i f=i s=n k=s step=s
row.life: +row unit=s id=s is=@short other=@short? state=s was=s
row.finally: +row unit=s id=s is=@short other=@short?
row.try: +row unit=s id=s is=@short other=@short?
row.resurrected: +row unit=s id=s is=@short other=@short?
row.night: +row unit=s id=s interval=i is=@short other=@short?
row.rest: +row unit=s id=s is=@short other=@short?
row.recover: +row phase=s scripted=b done=i others=i roster=l:@listed ended=l:@listed
row.interval: +row phase=s scripted=b done=i
row.scene: +row phase=s scripted=b immediate=b done=i
row.finished: +row result=s succeeded=b applied=b skipped=b nightEncounter=b huntingEncounter=b
event.life: +event unit=s state=s hp=i
event.command: +event unit=s command=i type=s action=s free=b phase=s
event.roll: +event by=s to=s id=i attack=i hit=b calculation=@rolled
rolled: trueDeath=b
event.attack: +event by=s to=s id=i order=i number=i full=b charge=b opportunity=b
event.deal: +event by=s to=s id=i roll=i damage=i hp=i fake=b
event.init: +event by=s id=i d20=i modifier=i result=i
event.turn: +event unit=s phase=s turn=l:n/s?
event.die: +event by=s roll=s rule=i die=i rolls=i value=i
event.skill: +event by=s stat=s dc=i passed=b
event.maneuver: +event by=s to=s id=i parent=i type=s source=s d20=i cmb=i cmd=i success=b autoFail=b sources=l turn=l:n/s before=m:l:n standing=m:l:n
event.speed: +event unit=s v=i
event.buff+: +event unit=s buff=s
event.buff-: +event unit=s buff=s
did.observe: units=l:@state
did.observe.life: life=m:@look
did.observe.others: others=l:@stranger
did.attack:
did.attack.kills: killed=@look hurt=m:@look left=m:@look
did.inject: injected=b
did.inject.kills: after=i killed=@look hurt=m:@look left=m:@look
did.inject.damage: after=i
did.inject.set: after=i
did.inject.condition: after=b
did.inject.remove: released=s
did.unseats: unseated=b
did.mount: pair=@pair
pair: id=s generation=i rider=s mount=s
did.mount.refuse: ordered=b clicked=b mounted=b reason=s had=@room has=@room counted=@counted target=@target
room: rider=l:n mount=l:n
counted: requests=i accepted=i refused=i rejected=i bindings=i shells=i
target: id=s name=s blueprint=s master=s ownPet=s ownReady=b offered=b polymorphed=b riderOriginalSize=s supported=s
did.dismount: dismounted=b
did.move: goal=l:n gap=n
did.cast: ability=s command=i acted=b result=s summoner=s summoned=@look
did.levelUp: granted=@grant
grant: feature=s id=s blueprint=s rank=i level=i ownerLevel=i size=s upgradeAt=i upgraded=b ownership=@owned
owned: active=b owner=s master=s masterId=s petId=s spawnedId=s sources=i ofKind=l:s ofOwner=l:s
did.retrain: mount=l:s? before=@sheet sheet=@sheet publication=@published
sheet: archetypes=l
published: withdrawnExact=b autoLevelRestored=b
did.travel: from=s to=s area=s entry=s before=m:@look/@gone after=m:@look/@gone
did.policy: policy=@policy
policy: effective=@effective
effective: trueDeath=b deathDoorCondition=b
did.camp: at=s area=s from=i to=i gameHoursBefore=n gameHoursAfter=n phases=l:l:i/s difficulty=@hard autosave=@autosave before=m:@look/@gone after=m:@look/@gone later=m:@look/@gone
hard: trueDeath=b deathDoor=b removeNegativeEffectsOnRest=b
autosave: before=b during=b restored=b
did.camp.field: window=@window rations=@rations
window: startsRest=b
rations: needed=i had=i before=i after=i
did.camp.night: evening=m:@look/@gone healedByParty=l:s
did.camp.olegs: scene=b
did.camp.cancel: closed=i cancelled=b
did.camp.others: others=@strangers
strangers: before=l:@stranger evening=l:@stranger after=l:@stranger later=l:@stranger
did.strike: foe=@foe fight=l:b ready=m:@look deal=@dealt hurt=m:@look killed=@look left=m:@look removed=b peace=i mindsReturned=b
foe: id=s blueprint=s hostile=b
dealt: by=s to=s asked=i damage=i from=i left=i
did.walk: ai=b selected=l:s reselected=b goal=l:n
did.save: lives=m:@look/@gone atSave=@saving committed=@saving saved=@saved
saving: frame=i gameSeconds=n activePair=b mounted=b paused=b inCombat=b mode=s profile=s masterOfMount=s petOfRider=s granted=@grant mount=@body rider=@body residue=@residue
body: id=s name=s blueprint=s level=i size=s originalSize=s
residue: carried=b owned=i points=i poses=i views=b
saved: profile=s gameSeconds=n mounted=b riderId=s riderSize=s mountId=s mountSize=s manual=@file
file: internalName=s fileName=s gameId=s gameName=s area=s length=i sha256=s
'@
$script:RecoveryForms = $null
function Get-RecoveryForms {
    if ($null -ne $script:RecoveryForms) { return $script:RecoveryForms }
    $text = @{}; $all = @{}; foreach ($line in $script:RecoveryFormText -split '\r?\n') { if ($line) { $cut = $line.IndexOf(':'); $text[$line.Substring(0, $cut)] = @($line.Substring($cut + 1).Trim() -split ' ' | Where-Object { $_ }) } }
    $kinds = @{ s = @('String'); e = @('String'); i = @('Int32','Int64'); n = @('Int32','Int64','Double','Decimal','Single'); b = @('Boolean'); o = @('PSCustomObject') }
    foreach ($name in $text.Keys) { $fields = New-Object 'System.Collections.Generic.List[object]'; $todo = New-Object 'System.Collections.Generic.Queue[string]'; $todo.Enqueue($name)
        while ($todo.Count) { foreach ($one in $text[$todo.Dequeue()]) { if ($one[0] -ceq [char]'+') { $todo.Enqueue($one.Substring(1)); continue }; $field, $code = $one -split '=', 2
            $null_ = $code.EndsWith('?') -and $code -cnotlike '[lm]*'; if ($code -clike '[lm][?]*') { $null_ = $true; $code = $code[0] + $code.Substring(2) }; $plain = $code.TrimEnd('?')
            $fields.Add([pscustomobject]@{ name = $field; code = $(if ($null_) { $plain } else { $code }); none = $null_; types = $(if ($kinds.ContainsKey($plain)) { $kinds[$plain] }); full = $plain -ceq 's' }) } }
        $all[$name] = $fields.ToArray() }
    $script:RecoveryForms = $all; return $all
}
# One value against one code; the word for what is wrong, or nothing.
function Get-RecoveryMisfit($Value, [string]$Code, [string]$Where) {
    if ($Code -clike 'l*' -and $Code -cnotlike '*/@*') { if ($Value -isnot [array]) { return "$Where is no list" }; if ($Code.Length -lt 2) { return }; $item = $Code.Substring(2); $i = 0; foreach ($one in $Value) { $bad = Get-RecoveryMisfit $one $item "$Where[$i]"; if ($bad) { return $bad }; $i++ }; return }
    if ($Code -clike 'm:*') { if ($Value -isnot [pscustomobject] -or -not @($Value.PSObject.Properties).Count) { return "$Where is of nobody" }; $item = $Code.Substring(2); foreach ($one in $Value.PSObject.Properties) { $bad = Get-RecoveryMisfit $one.Value $item "$Where.$($one.Name)"; if ($bad) { return $bad } }; return }
    if ($null -eq $Value) { if ($Code.EndsWith('?')) { return }; return "$Where has no value" }
    $Code = $Code.TrimEnd('?')
    if ($Code -ceq '@look/@gone') { $Code = $(if ($Value -is [pscustomobject] -and $Value.PSObject.Properties['missing']) { '@gone' } else { '@look' }) }
    if ($Code[0] -ceq [char]'@') { return (Get-RecoveryMisform $Value $Code.Substring(1) $Where) }
    $type = $Value.GetType().Name; foreach ($one in $Code -split '/') { switch -CaseSensitive ($one) { 's' { if ($type -ceq 'String' -and $Value) { return } } 'e' { if ($type -ceq 'String') { return } } 'i' { if ($type -cin 'Int32','Int64') { return } } 'n' { if ($type -cin 'Int32','Int64','Double','Decimal','Single') { return } } 'b' { if ($type -ceq 'Boolean') { return } } 'o' { if ($Value -is [pscustomobject]) { return } } } }
    return "$Where is '$Value' ($type)"
}
function Get-RecoveryMisform($Value, [string]$Form, [string]$Where) {
    if ($Value -isnot [pscustomobject]) { return "$Where is not there" }
    $has = $Value.PSObject.Properties; foreach ($field in (Get-RecoveryForms)[$Form]) { $its = $has[$field.name]; if ($null -eq $its) { return "$Where has no $($field.name)" }; $v = $its.Value
        if ($null -eq $v) { if ($field.none) { continue }; return "$Where has no value for $($field.name)" }
        if ($null -ne $field.types) { if ($field.types -cnotcontains $v.GetType().Name -or ($field.full -and $v -ceq '')) { return "$Where has '$v' ($($v.GetType().Name)) for $($field.name)" }; continue }
        $bad = Get-RecoveryMisfit $v $field.code "$Where.$($field.name)"; if ($bad) { return $bad } }
}
function Assert-RecoveryForm($Run) {
    # A loading run has steps without the states before and after them, and every look of it is at the whole party.
    $loading = (Get-KmcPlanField $Run 'loading') -eq $true; $forms = Get-RecoveryForms; $lost = @(); $people = @($Run.party | Where-Object { [string]$_ -cne 'main' }) + 'main'
    foreach ($row in $Run.steps) { $id = [string]$row.id; $bad = Get-RecoveryMisform $row $(if ($loading) { 'loaded' } else { 'step' }) $id; if ($bad) { throw "The record is not whole: $bad." }
        $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq $id })[0]; $do = [string]$row.do; if ($do -cne [string]$want.do) { throw "The record is not whole: $id is a $do, and the plan's is a $($want.do)." }
        $asks = { param($Field) $null -ne (Get-KmcPlanField $want $Field) }; $mine = @("did.$do") + @(foreach ($field in 'life','others','kills','damage','set','condition','remove','refuse','cancel') { if (& $asks $field) { "did.$do.$field" } })
        if ($loading -and $do -ceq 'observe') { $mine = @('did.observe.life') }
        if ($mine -ccontains 'did.mount.refuse') { $mine = @('did.mount.refuse') }; if (& $asks 'unseats') { $mine += 'did.unseats' }
        if ($do -ceq 'camp') { if ([string]$want.at -ceq 'olegs') { $mine += 'did.camp.olegs' } else { $mine += 'did.camp.field'; if (-not (& $asks 'cancel')) { $mine += 'did.camp.night'; if ($lost.Count) { $mine += 'did.camp.others' } } } }
        foreach ($form in $mine) { if (-not $forms.ContainsKey($form)) { continue }; $bad = Get-RecoveryMisform $row.result $form "$id.result"; if ($bad) { throw "The record is not whole: $bad." } }
        # Looks at several are at everybody: in an observation at whom the plan names, around a journey, a camp and a save at the whole party and its companions.
        $whole = @($people | Where-Object { $lost -cnotcontains $_ } | Sort-Object) -join ', '
        foreach ($map in $(switch ($do) { 'observe' { if ($loading -or (& $asks 'life')) { 'life' } } 'strike' { 'ready','hurt','left' } 'travel' { 'before','after' } 'camp' { 'before','evening','after','later' } 'save' { 'lives' } })) { $of = Get-KmcPlanField $row.result $map; if ($null -eq $of) { continue }; $names = @($of.PSObject.Properties | ForEach-Object { $_.Name })
            if ($do -ceq 'strike') { $due = 'rider, riderMount'; $had = @($names | Sort-Object) -join ', ' } elseif ($do -ceq 'observe' -and -not $loading) { $due = @($want.units | ForEach-Object { [string]$_ } | Sort-Object) -join ', '; $had = @($names | Sort-Object) -join ', ' } else { $due = $whole; $had = @($names | Where-Object { $_ -cnotlike '[ts]-*' } | Sort-Object) -join ', ' }; if ($had -cne $due) { throw "The record is not whole: $id looks at $had ($map), and not at $due." } }
        if ((& $asks 'remove') -and (Get-KmcPlanField $row.result 'stays') -eq $true) { $lost += [string]$want.unit + 'Mount' } }
    foreach ($one in $Run.events) { $form = "event.$(Get-KmcPlanField $one 'k')"; if (-not $forms.ContainsKey($form)) { $form = 'event' }; $bad = Get-RecoveryMisform $one $form "event $(Get-KmcPlanField $one 'n') ($(Get-KmcPlanField $one 'k'))"; if ($bad) { throw "The record is not whole: $bad." } }
    foreach ($one in $Run.life.rows) { $form = "row.$(Get-KmcPlanField $one 'k')"; if (-not $forms.ContainsKey($form)) { throw "The record is not whole: nobody knows the log row $(Get-KmcPlanField $one 'n') ($(Get-KmcPlanField $one 'k'))." }; $bad = Get-RecoveryMisform $one $form "log row $(Get-KmcPlanField $one 'n') ($(Get-KmcPlanField $one 'k'))"; if ($bad) { throw "The record is not whole: $bad." } }
}
# The looks at several that each kind of step takes.
$script:RecoveryMaps = @{ observe = @('life'); travel = 'before','after'; camp = 'before','after','later' }
function Assert-RecoveryWhole($Run) {
    # Every roll, attack and damage of a fight is told once, and so is every beginning, act and end of an order.
    # An order of several swings has one act for each of them (native full attacks), so an act is told by its order and by the swing before it.
    $told = @{}; $fell = @{}; foreach ($one in @($Run.events | Where-Object { [string]$_.k -cin 'deal','roll','attack','command' } | Sort-Object n)) {
        if ([string]$one.k -ceq 'attack') { $by = Get-KmcPlanField $one 'order'; if ($null -ne $by) { $fell["$by"] = $one.id } }
        $key = $(if ([string]$one.k -cne 'command') { "$($one.k) $($one.id)" } elseif ([string]$one.phase -ceq 'act' -and $fell.ContainsKey("$($one.command)")) { "act of order $($one.command) for its swing $($fell["$($one.command)"])" } else { "$($one.phase) of order $($one.command)" }); if ($told.ContainsKey($key)) { throw "The $key is in the record twice (rows $($told[$key]) and $($one.n))." }; $told[$key] = $one.n }
    $log = Get-RecoveryLog $Run; $all = New-Object 'System.Collections.Generic.List[object]'; $names = @{}; $line = @{}; $script:its = @{ in = 0; f = 0; field = '' }; $place = @{}; $k = 0; foreach ($row in $Run.steps) { $k++; $place[[string]$row.id] = $k }
    foreach ($one in $Run.units.PSObject.Properties) { $names[[string]$one.Value.id] = $one.Name }
    # A retraining gives a companion's name to another animal: until then it is the old one's. Whose name an animal had, and from which step to which.
    $i = 0; foreach ($row in $Run.steps) { $i++; if ([string]$row.do -cne 'retrain') { continue }; $two = Get-KmcPlanField $row.result 'mount'; if ($null -eq $two) { continue }; $two = @($two); $pet = [string]@($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0].actor + 'Mount'
        if (-not $line.ContainsKey($pet)) { $line[$pet] = @([pscustomobject]@{ step = 0; id = [string]$two[0] }) }; $line[$pet] += [pscustomobject]@{ step = $i; id = [string]$two[1] }; foreach ($id in $two) { if ($id) { $names[[string]$id] = $pet } } }
    $door = @($Run.plan.steps | Where-Object { [string]$_.do -ceq 'policy' -and [string](Get-KmcPlanField $_ 'death') -ceq 'door' }).Count -gt 0
    $add = { param($Look, $Where, $At, $Step, $Name)
        $id = [string]$Look.id; if ($null -ne (Get-KmcPlanField $Look 'fault')) { throw "$Where could not be read: $($Look.fault)." }
        $has = $Look.PSObject.Properties; $lack = @($(if ($Step -and $Name) { $script:RecoveryFull } else { $script:RecoveryShort }) | Where-Object { -not $has[$_] }); if ($lack.Count) { throw "$Where does not say everything: $($lack -join ', ') is not there." }
        # There, and with a value: of each of these the driver writes a number or a yes or no in every look.
        $empty = @(foreach ($field in $script:RecoveryNumbers) { $its = $has[$field]; if ($null -ne $its -and $its.Value -isnot [int] -and $its.Value -isnot [long]) { $field } }; foreach ($field in $script:RecoveryAnswers) { $its = $has[$field]; if ($null -ne $its -and $its.Value -isnot [bool]) { $field } })
        if ($empty.Count) { throw "$Where has no value for $($empty -join ', ')." }
        # An empty list says that there is nothing; a list that is not there says nothing.
        $bare = @(foreach ($field in 'conditions','buffs','features','equipment') { $its = $has[$field]; if ($null -ne $its -and $its.Value -isnot [array]) { $field } }); if ($bare.Count) { throw "$Where has no list of $($bare -join ', ')." }
        if ($Name -and $names[$id] -cne $Name) { throw "$Where shows $id under the name of $Name." }
        # A retraining that gives none leaves the name to the companion that a later step gives: the one of the end.
        if ($Name -and $Step -and $line.ContainsKey($Name)) { $due = @($line[$Name] | Where-Object { $_.step -le $Step })[-1].id; if (-not $due) { $due = [string]$Run.units.$Name.id } } else { $due = $id }
        if ($id -cne $due) { throw "$Where shows the companion of the other side of a retraining." }
        if ($Look.conscious -ne ([string]$Look.life -ceq 'Conscious') -or $Look.dead -ne ([string]$Look.life -ceq 'Dead') -or ($Look.finallyDead -eq $true -and $Look.dead -ne $true)) { throw "$Where contradicts itself: $($Look.life), conscious $($Look.conscious), dead $($Look.dead), finally dead $($Look.finallyDead)." }
        if ($Look.hp + $Look.damage -ne $Look.maxHp) { throw "$Where has $($Look.hp) hit points and $($Look.damage) damage of $($Look.maxHp)." }
        # A creature that a spell has just called up is still appearing: for those two seconds the game lets it neither act nor move, and nobody controls it.
        $appears = $has['buffs'] -and $null -eq $Look.master -and $Look.party -is [bool] -and -not $Look.party -and @($Look.buffs) -ccontains '6179bbe7a7b4b674c813dedbca121799' -and @($Look.conditions) -ccontains 'CantAct' -and @($Look.conditions) -ccontains 'CantMove'
        if ($Look.listed -eq $true -and $Look.conscious -eq $true -and $Look.controllable -ne $true -and -not $appears) { throw "$Where is up and nobody controls it." }
        if ($null -ne $Look.master -and $null -ne $Look.pet) { throw "$Where is somebody's companion and has one." }
        if ($Look.forceKill -ne $false -or $Look.nonLethal -ne 0 -or $Look.negativeLevels -ne 0 -or $Look.inGame -ne $true) { throw "$Where was changed by something that no plan does: killed by force $($Look.forceKill), $($Look.nonLethal) nonlethal damage, $($Look.negativeLevels) negative levels, in the game $($Look.inGame)." }
        if ($Look.deathDoor -ne (@($Look.conditions) -ccontains 'DeathDoor') -or ($Look.deathDoor -and -not $door)) { throw "$Where is at Death's Door $($Look.deathDoor), with the conditions '$(@($Look.conditions) -join ', ')' and settings that $(if ($door) { 'know' } else { 'do not know' }) it." }
        if ($null -ne $Look.master -and $Look.PSObject.Properties['petsOfMaster'] -and (@($Look.petsOfMaster) -join ',') -cne $id) { throw "$Where is not its owner's one companion: $(@($Look.petsOfMaster) -join ', ')." }
        if ($names.ContainsKey($id)) { $frame = Get-KmcPlanField $Look 'frame'; if ($null -eq $frame) { $frame = $script:its.f }; $all.Add([pscustomobject]@{ id = $id; name = $names[$id]; look = $Look; where = $Where; at = [double]$At; step = $Step; in = $script:its.in; f = $frame; field = $script:its.field }) } }
    # Two that stand in one look or row: an owner and a companion who have each other, or nobody beside somebody who has nobody.
    $pair = { param($One, $Other, $Where)
        $has = $(if ($null -ne $One.master) { [string]$One.master } elseif ($null -ne $One.pet) { [string]$One.pet }); $is = $(if ($null -ne $Other) { [string]$Other.id })
        if ([string]$has -cne [string]$is) { throw "$Where has '$has' and stands beside '$is'." }
        if ($has -and [string]$(if ($null -ne $One.master) { $Other.pet } else { $Other.master }) -cne [string]$One.id) { throw "$Where is not had by the one it has." } }
    $i = 0
    foreach ($row in $Run.steps) { $i++
        $script:its.in = $i; $script:its.f = $row.f; $wish = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]
        foreach ($name in @($script:RecoveryMaps[[string]$row.do])) { if ($name -and ($name -cne 'life' -or (Get-KmcPlanField $wish 'life') -eq $true -or (Get-KmcPlanField $Run 'loading')) -and (Get-KmcPlanField $row.result $name) -isnot [pscustomobject]) { throw "$($row.id) has no look '$name' at everybody." } }
        foreach ($field in @($row.result.PSObject.Properties)) { $where = "$($field.Name) of $($row.id)"; $script:its.field = $field.Name
            if (Test-RecoveryLook $field.Value) { $its = $(if ($field.Name -ceq 'killed') { $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]; $of = Get-KmcPlanField $want 'target'; if (-not $of) { $of = Get-KmcPlanField $want 'unit' }; [string]$of }); if ($its -clike '*Mount' -and [string]$field.Value.master -cne [string]$Run.units.($its -creplace 'Mount$', '').id) { throw "$its in $where is not its owner's." }; & $add $field.Value $where ($field.Value.n + 0.5) $i $its; continue }
            if ($field.Value -isnot [pscustomobject]) { continue }
            $seen = @{}; foreach ($one in $field.Value.PSObject.Properties) { if (Test-RecoveryLook $one.Value) { $seen[$one.Name] = $one.Value; & $add $one.Value "$($one.Name) in $where" ($one.Value.n + 0.5) $i $one.Name } }
            if ($seen.Count -or @($script:RecoveryMaps[[string]$row.do]) -ccontains $field.Name) {
                $there = @($field.Value.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object) -join ', '; $due = @(Get-RecoveryPeople $Run $i $wish $field.Name | Sort-Object) -join ', '; if ($there -cne $due) { throw "$where shows $there, and it has to show $due." }
                foreach ($one in $field.Value.PSObject.Properties) { if (-not $seen.ContainsKey($one.Name) -and ($one.Name -cnotmatch '^[st]-' -or (Get-KmcPlanField $one.Value 'missing') -ne $true)) { throw "$($one.Name) in $where is not shown." } } }
            foreach ($unit in $seen.Keys) { $look = $seen[$unit]; if ($unit -clike '*Mount') { if ($null -eq $look.master) { throw "$unit in $where has no owner." }; $other = $seen[($unit -creplace 'Mount$', '')] } else { if ($null -ne $look.master) { throw "$unit in $where is somebody's companion." }; $other = $seen["${unit}Mount"] }
                & $pair $look $other "$unit in $where" } }
        # Whom nobody owns any more stands in lists of its own, taken with the look at everybody else that has the same name.
        $when = { param($Look) $first = @($row.result.$Look.PSObject.Properties | Where-Object { Test-RecoveryLook $_.Value })[0]; if ($null -eq $first) { throw "$Look of $($row.id) shows nobody." }; $script:its.f = $first.Value.frame; $script:its.field = $Look; $first.Value.n + 0.5 }
        $alone = { param($Look, $Where) if ($names.ContainsKey([string]$Look.id) -and ($null -ne $Look.master -or $null -ne $Look.pet)) { throw "$($names[[string]$Look.id]) in $Where is listed without an owner and belongs to somebody." } }
        foreach ($one in @(Get-KmcPlanField $row.result 'others')) { if (Test-RecoveryLook $one) { & $alone $one $row.id; & $add $one "$($names[[string]$one.id]) without an owner in $($row.id)" (& $when 'life') $i '' } elseif ($one -is [pscustomobject]) { foreach ($look in $one.PSObject.Properties) { foreach ($l in @($look.Value)) { if (Test-RecoveryLook $l) { & $alone $l "$($row.id) ($($look.Name))"; & $add $l "$($names[[string]$l.id]) without an owner in $($row.id) ($($look.Name))" (& $when $look.Name) $i '' } } } } } }
    # Where the record says that something happened to one of them: before its own look for a new state, after it for an attempt, and as the recovery call of an
    # attempt is over, which wakes the animal without a word.
    # Where each was within a call that brought it back, where it had its own rest of a camp's night, and the damage that was dealt to it.
    $raised = @{}; $slept = @{}; $hits = @{}; $note = { param($Table, $Id, $What) if (-not $Table.ContainsKey($Id)) { $Table[$Id] = New-Object 'System.Collections.Generic.List[object]' }; $Table[$Id].Add($What) }
    foreach ($one in @(Get-KmcPlanField $Run 'events')) { if ($null -ne $one -and [string]$one.k -ceq 'deal' -and $one.fake -eq $false) { & $note $hits ([string]$one.to) $one } }
    foreach ($row in $Run.steps) { if ([string]$row.do -ceq 'strike') { $blow = Get-KmcPlanField $row.result 'deal'; if ($null -ne $blow -and $names.ContainsKey([string]$blow.to)) { $prey = $names[[string]$blow.to]; & $note $hits $prey ([pscustomobject]@{ f = $row.result.hurt.$prey.frame; damage = $blow.damage; hp = (Get-KmcPlanField $blow 'left') }) } } }
    foreach ($row in $log) { if ([string]$row.k -ceq 'try' -and $null -ne (Get-KmcPlanField $row 'recovery') -and $row.is.finallyDead -eq $true) { & $note $raised ([string]$row.id) @($row.recovery, ($log[$row.recovery - 1].done + 0.25)) } elseif ([string]$row.k -ceq 'rest' -and $null -ne (Get-KmcPlanField $row 'interval')) { & $note $slept ([string]$row.id) $row.n } }
    $events = @{}; $tell = { param($Id, $At) if (-not $events.ContainsKey($Id)) { $events[$Id] = New-Object 'System.Collections.Generic.List[double]' }; $events[$Id].Add($At) }
    $last = @{}
    foreach ($row in $log) { $where = "row $($row.n) ($($row.k) of $($row.step))"; $script:its.f = $row.f; $script:its.field = 'row'; $script:its.in = $place[[string]$row.step]
        if ([string]$row.k -cin 'life','finally','resurrected','try','night','rest' -and -not (Test-RecoveryLook (Get-KmcPlanField $row 'is'))) { throw "$where does not show its unit." }
        if (Test-RecoveryLook (Get-KmcPlanField $row 'is')) { $id = [string]$row.id; if ([string]$row.is.id -cne $id) { throw "$where shows another unit than its own." }
            & $add $row.is $where $row.n 0 ([string]$row.unit); $other = Get-KmcPlanField $row 'other'; & $pair $row.is $other $where; if ($null -ne $other) { & $add $other "the other in $where" $row.n 0 '' }
            if (Test-RecoveryLook (Get-KmcPlanField $row 'left')) { if ([string]$row.left.id -cne $id) { throw "$where left another unit than its own." }; if ([string]$row.left.master -cne [string]$row.is.master -or [string]$row.left.pet -cne [string]$row.is.pet) { throw "$where changed whose companion it is." }; & $add $row.left "what $where left" ($row.done + 0.2) 0 ([string]$row.unit) }
            if ([string]$row.k -ceq 'finally') { $last[$id] = $row } elseif ([string]$row.k -ceq 'life' -and $last.ContainsKey($id) -and $last[$id].f -eq $row.f -and [string]$row.state -ceq 'Dead' -and $last[$id].is.hp -ne $row.is.hp) { throw "$where shows its unit dead with $($row.is.hp) hit points, and row $($last[$id].n) with $($last[$id].is.hp)." }
            if ([string]$row.k -ceq 'life' -and [string]$row.was -ceq [string]$row.state) { throw "$where is no change: $($row.was) before and after." }
            if (([string]$row.k -ceq 'finally' -and $row.is.finallyDead -ne $true) -or ([string]$row.k -ceq 'resurrected' -and $row.is.finallyDead -ne $false) -or ([string]$row.k -ceq 'life' -and [string]$row.state -cne [string]$row.is.life)) { throw "$where shows its unit $($row.is.life), finally dead $($row.is.finallyDead)." }
            switch -CaseSensitive ([string]$row.k) { 'life' { & $tell $id ($row.n - 0.1) } 'resurrected' { & $tell $id ($row.n - 0.1) } 'finally' { & $tell $id ($row.n - 0.1); & $tell $id ($row.n + 0.1) } 'try' { & $tell $id ($row.n + 0.1); $call = Get-KmcPlanField $row 'recovery'; if ($null -ne $call) { & $tell $id ($log[$call - 1].done + 0.25) } } } }
        foreach ($list in 'roster','ended') { foreach ($one in @(Get-KmcPlanField $row $list)) { if ($null -eq $one) { continue }; $of = "$($one.unit) in the $list of $where"; if (-not (Test-RecoveryLook $one.is) -or [string]$one.is.id -cne [string]$one.id) { throw "$of is not shown." }
            if ($one.finallyDead -ne $one.is.finallyDead -or $one.resurrectOnRest -ne $one.is.resurrectOnRest) { throw "$of is asked for with finally dead $($one.finallyDead) and the mark $($one.resurrectOnRest), and has $($one.is.finallyDead) and $($one.is.resurrectOnRest)." }
            $at = $(if ($list -ceq 'roster') { $row.n } else { $row.done + 0.3 }); & $add $one.is $of $at 0 ([string]$one.unit); & $pair $one.is $one.other $of; if ($null -ne $one.other) { & $add $one.other "the other of $of" $at 0 '' } } } }
    # Whether the level of one identity differs between two looks: the looks of the log's rows do not tell it, so it is that of the nearest look that does.
    $risen = { param($Group, $A, $B) $known = @($Group | Where-Object { $_.look.PSObject.Properties['level'] } | Sort-Object at, order); $low = @($known | Where-Object { $_.at -le $A.at }); $high = @($known | Where-Object { $_.at -ge $B.at }); $low.Count -and $high.Count -and $low[-1].look.level -ne $high[0].look.level }
    foreach ($who in @($hits.Keys)) { $hits[$who] = @($hits[$who] | Sort-Object f) }
    $order = 0; foreach ($one in $all) { $one | Add-Member order ($order++) }
    $sorted = @{}; foreach ($its in @($all | Group-Object name)) { $sorted[$its.Name] = @($its.Group | Sort-Object at, order) }
    Assert-RecoveryWithin $Run; Assert-RecoveryPairs $Run $sorted; Assert-RecoveryStates $Run $sorted; Assert-RecoveryTable $Run $sorted; Assert-RecoveryGained $Run; Assert-RecoverySettledRanks $Run $sorted
    # A name changes where the plan gives that animal one, to that one, and nowhere else.
    $called = @{}; for ($k = 1; $k -le @($Run.steps).Count; $k++) { if ([string]@($Run.steps)[$k - 1].do -cne 'rename') { continue }; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]@($Run.steps)[$k - 1].id })[0]; $of = [string]$Run.units.([string]$want.unit).id; $called[$of] = @($called[$of] | Where-Object { $null -ne $_ }) + [pscustomobject]@{ in = $k; to = [string]$want.name } }
    foreach ($its in @($all | Group-Object id)) { $was = $null; $grade = $null; $same = @{}; $paid = 0; $most = $null
        foreach ($one in @($its.Group | Sort-Object at, order)) { $l = $one.look
            # What an animal is and is called, the mark that a rest asks for, lasting harm to its abilities and at one level its constitution stay as they were,
            # except of an animal that its owner has lost.
            if ($one.name -cnotlike '*Mount' -or $null -ne $l.master) { foreach ($field in @('blueprint','resurrectOnRest','attributeDamage','attributeDrain','constitution','name','customName')) { if (-not $l.PSObject.Properties[$field] -or ($field -ceq 'constitution' -and -not $l.PSObject.Properties['level'])) { continue }; if (-not $same.ContainsKey($field) -or ($field -ceq 'constitution' -and $same[$field].look.level -ne $l.level)) { $same[$field] = $one } elseif ([string]$same[$field].look.$field -cne [string]$l.$field) { if ($field -cin 'name','customName' -and @($called[[string]$one.id] | Where-Object { $null -ne $_ -and $_.in -ge $same[$field].in -and $_.in -le $one.in -and $_.to -ceq [string]$l.$field }).Count) { $same[$field] = $one; continue }; throw "$($one.name) has the $field $($same[$field].look.$field) in $($same[$field].where) and $($l.$field) in $($one.where)." } } }
            if ($null -ne $was) { $w = $was.look; $told = $events.ContainsKey($one.id) -and @($events[$one.id] | Where-Object { $_ -ge $was.at -and $_ -le $one.at }).Count
                if (-not $told -and ([string]$l.life -cne [string]$w.life -or $l.finallyDead -ne $w.finallyDead)) { throw "$($one.name) is $($w.life) (finally dead $($w.finallyDead)) in $($was.where) and $($l.life) ($($l.finallyDead)) in $($one.where), and the record has nothing between them." }
                if (-not $told -and $l.dead -eq $true -and $l.hp -ne $w.hp) { throw "$($one.name) lies dead with $($w.hp) hit points in $($was.where) and with $($l.hp) in $($one.where)." } }
            # Every hit point has its cause. Over all recorded games nobody alive has other damage than in the look before it except by damage that was dealt, and
            # by the own rest of a camp's night: that heals an animal whole and a person by one hit point a level. Whoever gets up by itself has a hit point for
            # each level, and whoever the rest brought back has one until the night. An animal without an owner is judged apart (Assert-RecoveryFormer).
            # Of the blows, those of earlier frames have all been counted once, and those of the look's own frame in their order as far as they had fallen.
            $blows = @($hits[$one.name] | Where-Object { $null -ne $_ }); $old = @($blows | Where-Object { $_.f -lt $one.f }).Count; $new = @($blows | Where-Object { $_.f -le $one.f }).Count
            $counts = $l.conscious -eq $true -and ($one.name -cnotlike '*Mount' -or $null -ne $l.master); $settled = $false
            if ($null -ne $was -and $counts -and -not @($raised[$one.id] | Where-Object { $null -ne $_ -and $one.at -ge $_[0] -and $one.at -le $_[1] }).Count) {
                $own = $(if ($l.PSObject.Properties['level']) { $l.level } elseif ($null -ne $grade) { $grade.level }); $rests = @($slept[$one.id] | Where-Object { $null -ne $_ -and $_ -gt $was.at -and $_ -le $one.at }).Count
                if (@($raised[$one.id] | Where-Object { $null -ne $_ -and $was.at -ge $_[0] -and $was.at -le $_[1] }).Count) { if ($l.hp -gt 1) { throw "$($one.name) has $($l.hp) hit points in $($one.where), brought back with no more than one." } }
                elseif ($w.conscious -ne $true) { if ($null -ne $own -and $l.hp -ne [Math]::Min($own, $l.maxHp)) { throw "$($one.name) got up with $($l.hp) hit points in $($one.where), and not with one for each of its $own levels." } }
                else { $settled = $true; $first = $null; $from = [Math]::Max($paid, $old)
                    for ($k = $from; $k -le [Math]::Max($from, $new); $k++) { $due = $w.damage; for ($j = $paid; $j -lt $k; $j++) { $due += $blows[$j].damage }
                        if ($rests) { $due = $(if ($one.name -clike '*Mount' -or $null -eq $own) { 0 } else { [Math]::Max(0, $due - $own * $rests) }) }; if ($null -eq $first) { $first = $due }; if ($l.damage -eq $due) { break } }
                    if ($l.damage -ne $due) { throw "$($one.name) has $($w.damage) damage in $($was.where) and $($l.damage) in $($one.where), and what the record has between them leaves $([int]$first)." }
                    # What the record says each of these blows left is what it took from the hit points before it.
                    if (-not $rests -and $l.PSObject.Properties['maxHp']) { $left = $l.maxHp - $w.damage; for ($j = $paid; $j -lt $k; $j++) { $left -= $blows[$j].damage; $says = Get-KmcPlanField $blows[$j] 'hp'; if ($says -ne $left) { throw "The damage of $($blows[$j].damage) to $($one.name) in frame $($blows[$j].f) is said to leave '$says' hit points, and it leaves $left." } } }
                    $paid = $k } }
            if (-not $settled) { $paid = $old; while ($paid -lt $new -and $null -ne (Get-KmcPlanField $blows[$paid] 'hp') -and $blows[$paid].hp -ge $l.hp) { $paid++ } }
            # How many hit points somebody can have changes with a level, with a retraining, and where the plan sets them.
            if ($l.PSObject.Properties['maxHp']) { if ($null -ne $most -and $most.look.maxHp -ne $l.maxHp -and -not (& $risen $its.Group $most $one) -and ($one.name -cnotlike '*Mount' -or [bool]$l.master -eq [bool]$most.look.master) -and
                -not @($Run.plan.steps | Where-Object { (([string]$_.do -ceq 'inject' -and (Get-KmcPlanField $_ 'stat') -and [string](Get-KmcPlanField $_ 'unit') -ceq $one.name) -or ([string]$_.do -ceq 'retrain' -and [string](Get-KmcPlanField $_ 'actor') -ceq $one.name)) -and $place[[string]$_.id] -ge $most.in -and $place[[string]$_.id] -le $one.in }).Count) { throw "$($one.name) can have $($most.look.maxHp) hit points in $($most.where) and $($l.maxHp) in $($one.where), and nothing between them changes that." }; $most = $one }
            $was = $one
            if (-not $l.PSObject.Properties['level']) { continue }
            # Those without an owner are listed with their level and without their experience.
            if (-not $l.PSObject.Properties['experience']) { if ($null -ne $grade -and $l.level -ne $grade.level) { throw "$($one.name) has $($grade.now) in $($grade.where) and level $($l.level) in $($one.where)." }; continue }
            $rank = @(Get-KmcPlanField $l 'features' | Where-Object { [string]$_ -clike '1670990255e4fe948a863bafd5dbda5d:*' }) -join '+'; $now = "level $($l.level) with $($l.experience) experience" + $(if ($rank) { ' and rank ' + $rank.Split(':')[1] })
            if ($null -ne $grade -and $now -cne $grade.now -and $one.step -and $grade.step) {
                $gave = @(for ($k = $grade.step + 1; $k -le $one.step; $k++) { $s = $Run.steps[$k - 1]; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$s.id })[0]; if ([string]$s.do -ceq 'levelUp' -and [string]$want.actor -ceq ($one.name -creplace 'Mount$', '')) { $s.id } })
                if (-not $gave.Count -and $grade.level -ne 0) { throw "$($one.name) has $($grade.now) in $($grade.where) and $now in $($one.where), and no step gave it a level." } }
            $grade = [pscustomobject]@{ now = $now; where = $one.where; step = $one.step; level = $l.level } } }
    Assert-RecoveryEvents $Run; Assert-RecoveryKept $Run $all; Assert-RecoveryRaised $Run; Assert-RecoveryRested $Run; Assert-RecoveryRoster $Run; Assert-RecoveryForm $Run
}
# Where the party is at every moment: at home until a journey of the plan takes it elsewhere, and then there until the next one. Each journey is the declared one,
# from where the party was to where it should go; each camp, each save and every look lies in the place of its moment.
function Assert-RecoveryPlaces($Run, $All) {
    $here = $script:RecoveryPlaces.home; $at = @{}; $k = 0
    foreach ($row in $Run.steps) { $k++; $id = [string]$row.id; $r = $row.result; $was = $here
        if ([string]$row.do -ceq 'travel') { $to = [string]@($Run.plan.steps | Where-Object { [string]$_.id -ceq $id })[0].to; $here = [string]$script:RecoveryPlaces[$to]
            if (-not $here -or $here -ceq $was -or [string](Get-KmcPlanField $r 'to') -cne $to -or [string](Get-KmcPlanField $r 'from') -cne $was -or [string](Get-KmcPlanField $r 'entry') -cne $script:RecoveryDoors[$to] -or [string](Get-KmcPlanField $r 'area') -cne $here) { throw "$id is no journey from $was to '$to' ($here): it says from '$(Get-KmcPlanField $r 'from')' to '$(Get-KmcPlanField $r 'to')' by '$(Get-KmcPlanField $r 'entry')', and that it arrived in '$(Get-KmcPlanField $r 'area')'." }
            foreach ($look in 'before','after') { if (-not @($All | Where-Object { $_.step -eq $k -and $_.field -ceq $look }).Count) { throw "$id shows nobody $look the journey." } } }
        elseif ([string]$row.do -ceq 'camp' -and [string](Get-KmcPlanField $r 'area') -cne $here) { throw "$id says that it lies in '$(Get-KmcPlanField $r 'area')', and the party is in $here." }
        elseif ([string]$row.do -ceq 'save') { $in = [string](Get-KmcPlanField (Get-KmcPlanField (Get-KmcPlanField $r 'saved') 'manual') 'area'); if ($in -cne $here) { throw "$id says that it was written in '$in', and the party is in $here." } }
        $at[$k] = @($was, $here) }
    foreach ($one in $All) { $in = $(if ($one.step) { $one.step } else { $one.in }); if (-not $in -or -not $at.ContainsKey([int]$in)) { continue }; $may = $at[[int]$in]; $may = @($(if ($one.step -and $one.field -ceq 'before') { $may[0] } elseif ($one.step -and $one.field -cne 'row') { $may[1] } else { $may }))
        if ($may -cnotcontains [string](Get-KmcPlanField $one.look 'area')) { throw "$($one.where) is in '$(Get-KmcPlanField $one.look 'area')', and the party is in $($may[-1])." } }
}
# Who belongs to whom at every moment, in all looks and so in every list of a recovery too: an owner has the companion that the name stands for in that step, and the
# companion has that owner. Only a retraining changes the animal, and nobody has one only after the plan has taken the companion away, or until it gives the next.
function Assert-RecoveryOwners($Run, $All) {
    $has = @{}; $k = 0; foreach ($unit in $Run.units.PSObject.Properties) { if ($unit.Name -clike '*Mount') { $has[$unit.Name -creplace 'Mount$', ''] = @(,@([string]$unit.Value.id)) } }
    $turns = @{}; foreach ($row in $Run.steps) { $k++; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]; $who = [string]$(if ([string]$row.do -ceq 'retrain') { $want.actor } elseif ([string]$row.do -ceq 'inject') { $want.unit }); if (-not $who -or -not $has.ContainsKey($who)) { continue }
        if ([string]$row.do -ceq 'retrain') { $two = Get-KmcPlanField $row.result 'mount'; if ($null -eq $two) { continue }; $two = @($two); $turns[$who] = @($turns[$who] | Where-Object { $null -ne $_ }) + [pscustomobject]@{ step = $k; was = [string]$two[0]; is = [string]$two[1] } }
        elseif ((Get-KmcPlanField $want 'remove') -and $null -ne (Get-KmcPlanField $row.result 'released')) { $turns[$who] = @($turns[$who] | Where-Object { $null -ne $_ }) + [pscustomobject]@{ step = $k; was = [string]$row.result.released; is = '' } }
        elseif ([string](Get-KmcPlanField $want 'fact') -cin $script:RecoveryGifts.Keys) { $turns[$who] = @($turns[$who] | Where-Object { $null -ne $_ }) + [pscustomobject]@{ step = $k; was = ''; is = [string]$Run.units."${who}Mount".id } } }
    foreach ($one in $All) { $in = [int]$(if ($one.step) { $one.step } else { $one.in }); if (-not $in -or $one.name -cmatch '^[st]-') { continue }; $pet = $one.name -clike '*Mount'; $who = $one.name -creplace 'Mount$', ''
        $may = @(''); if ($has.ContainsKey($who)) { $may = @([string]$Run.units."${who}Mount".id); $its = @($turns[$who] | Where-Object { $null -ne $_ })
            if ($its.Count) { $now = @($its | Where-Object { $_.step -eq $in }); $old = @($its | Where-Object { $_.step -lt $in }); $may = @(if ($now.Count) { $now[0].was; $now[0].is; '' } elseif ($old.Count) { $old[-1].is } else { $its[0].was }) } }
        if (-not $pet) { if ($may -cnotcontains [string]$one.look.pet -or $null -ne $one.look.master) { throw "$($one.where) has the companion '$($one.look.pet)', and by what happened until then it is '$($may[0])'." } }
        elseif ([string]$one.look.master -cne [string]$Run.units.$who.id -and ($one.look.master -or $may -cnotcontains '')) { throw "$($one.where) belongs to '$($one.look.master)', and not to $who ($($Run.units.$who.id))." } }
}
# The summary of a step is not alone: whoever got on or off did it by one order of Mount or Dismount that the game itself has from its beginning to its success, and
# who was refused gave none.
$script:RecoveryOrders = @{ mount = 'f053faad986631688defa003cd7bda0e'; dismount = '3af2b81f4d72bbb30501fa730fcdf36e' }
function Assert-RecoveryOrders($Run) {
    foreach ($one in $Run.events) { if ([string]$one.k -ceq 'command' -and (-not (Test-KmcPlanInteger (Get-KmcPlanField $one 'command')) -or $one.command -lt 1)) { throw "An order of $($one.unit) in $($one.step) has no number of its own ('$(Get-KmcPlanField $one 'command')', row $($one.n))." } }
    # Nothing acts that did not begin: every act has one beginning of the same order, by the same one, before it. And a hostile's order is over in the step that gave it.
    $all = @($Run.events | Where-Object { [string]$_.k -ceq 'command' }); foreach ($one in $all) { if ([string]$one.phase -cne 'act') { continue }
        if (@($all | Where-Object { $_.command -eq $one.command -and [string]$_.phase -ceq 'start' -and [string]$_.unit -ceq [string]$one.unit -and $_.n -lt $one.n }).Count -ne 1) { throw "The order $($one.command) of $($one.unit) acted in $($one.step) and never began (row $($one.n))." }
        if ([string]$one.unit -clike 't-*' -and @($all | Where-Object { $_.command -eq $one.command -and [string]$_.phase -ceq 'end' -and [string]$_.step -ceq [string]$one.step -and $_.n -gt $one.n }).Count -ne 1) { throw "The order $($one.command) of $($one.unit) acted in $($one.step) and was never over (row $($one.n))." } }
    foreach ($row in $Run.steps) { $spell = $script:RecoveryOrders[[string]$row.do]; if (-not $spell) { continue }; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]
        $told = @($Run.events | Where-Object { [string]$_.step -ceq [string]$row.id -and [string]$_.k -ceq 'command' -and [string]$_.unit -ceq [string]$want.actor } | Sort-Object n); $said = @($told | ForEach-Object { "$($_.phase) $($_.result) of $(([string](Get-KmcPlanField $_ 'ability')).Split(':')[-1]) in $($_.command)" }) -join ', '
        $due = $(if (Get-KmcPlanField $want 'refuse') { '' } else { @('start None','act Success','end Success' | ForEach-Object { "$_ of $spell in $(if ($told.Count) { $told[0].command })" }) -join ', ' }); if ($said -cne $due) { throw "The game's own record of $($row.id) is '$said', not '$due'." } }
}
# Outside an encounter nobody is in combat: before the first hostile appears, and from the peace that the plan waits for until the next one.
function Assert-RecoveryPeace($Run) {
    $calm = @{}; $fight = $false; foreach ($row in $Run.steps) { $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]; $was = $fight; if ([string]$row.do -ceq 'spawn') { $fight = $true } elseif ([string]$row.do -ceq 'wait' -and [string](Get-KmcPlanField $want 'for') -ceq 'combat') { $fight = $false }
        # Every step tells the state of whom it is about before and after it, an observation of whom it asks for, each once; a list that is not there is no peace.
        $about = @(foreach ($field in 'actor','target','unit') { $who = [string](Get-KmcPlanField $want $field); if ($who -and $Run.units.PSObject.Properties[$who]) { $who } }); $asks = $(if ([string]$row.do -ceq 'observe') { @($want.units | ForEach-Object { [string]$_ }) })
        foreach ($list in @('before', $row, $about, $false), @('after', $row, $(if ([string]$row.do -ceq 'remove') { @() } else { $about }), $false), @('units', $row.result, $asks, $true)) { if ($null -eq $list[2]) { continue }; $its = $(if ($null -ne $list[1]) { $list[1].PSObject.Properties[$list[0]] }); if ($null -eq $its -or $its.Value -isnot [array]) { throw "$($row.id) has no list of states ($($list[0]))." }
            $had = @($its.Value | ForEach-Object { [string](Get-KmcPlanField $_ 'unit') }); $lack = @($list[2] | Where-Object { $had -cnotcontains $_ }); if ($lack.Count -or @($had | Select-Object -Unique).Count -ne $had.Count -or ($list[3] -and $had.Count -ne @($list[2]).Count)) { throw "$($row.id) tells the states of '$($had -join ', ')' ($($list[0])), and they should be those of $(@($list[2]) -join ', ')." } }
        foreach ($part in @('before', $was, (Get-KmcPlanField $row 'before')), @('in', $fight, (Get-KmcPlanField $row.result 'units')), @('after', $fight, (Get-KmcPlanField $row 'after'))) { foreach ($state in @($part[2])) { if ($state -isnot [pscustomobject] -or -not $state.PSObject.Properties['hp'] -or -not $state.PSObject.Properties['unit']) { continue }
            $is = Get-KmcPlanField $state 'combat'; if ($is -isnot [bool]) { throw "The state of $($state.unit) $($part[0]) $($row.id) does not say whether it is in combat." }
            if ($is -and -not $part[1]) { throw "The state of $($state.unit) $($part[0]) $($row.id) has it in combat, and there is no fight at that moment." }
            # And whoever is up there stands freely: of conditions the plans give nobody more than fatigue and Death's Door.
            $more = @($state.conditions | Where-Object { [string]$_ -cnotin 'Fatigued','DeathDoor' }); if (-not $part[1] -and [string]$state.life -ceq 'Conscious' -and [string]$state.unit -cnotmatch '^[st]-' -and $more.Count) { throw "The state of $($state.unit) $($part[0]) $($row.id) is up with $($more -join ', '), which nothing gave." } } }
        if (-not $fight -and -not $was) { $calm[[string]$row.id] = $true } }
    # Nor does anybody have a turn, roll initiative or attack there.
    foreach ($one in $Run.events) { if ([string]$one.k -cin 'turn','init','attack','roll','deal' -and $calm[[string]$one.step]) { throw "The game has a '$($one.k)' in $($one.step) (row $($one.n)), and there is no fight at that moment." } }
}
# At Death's Door is who fell under the setting for it since the last rest, and whom the plan itself puts there, until the rest or the plan takes it away: what the
# record should say of each person before step 1 and after each step.
function Get-RecoveryDoors($Run) {
    $doors = @{}; $door = $false; $k = 0; foreach ($unit in $Run.units.PSObject.Properties) { $doors[$unit.Name] = @(,$false) }
    foreach ($row in $Run.steps) { $k++; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]; $do = [string]$row.do; if ($do -ceq 'policy') { $door = [string](Get-KmcPlanField $want 'death') -ceq 'door' }
        $dies = $(if (Get-KmcPlanField $want 'kills') { [string]$(if ($do -ceq 'inject') { $want.unit } else { $want.target }) }); $put = $do -ceq 'inject' -and [string](Get-KmcPlanField $want 'condition') -ceq 'DeathDoor'
        if ($put -and (Get-KmcPlanField $row.result 'after') -ne $want.on) { throw "$($row.id) was to $(if ($want.on) { 'put' } else { 'take' }) $($want.unit) $(if ($want.on) { 'at' } else { 'from' }) Death's Door, and the game answers '$(Get-KmcPlanField $row.result 'after')'." }
        foreach ($name in @($doors.Keys)) { $is = $doors[$name][-1]; if ($do -ceq 'camp' -and (Get-KmcPlanField $row.result 'cancelled') -ne $true) { $is = $false } elseif ($do -ceq 'retrain' -and $name -ceq "$($want.actor)Mount") { $is = $false } elseif ($put -and [string]$want.unit -ceq $name) { $is = [bool]$want.on } elseif ($door -and $dies -ceq $name) { $is = $true }; $doors[$name] += $is } }
    return $doors
}
# The three ailments the plans give, at every moment that says what somebody carries: each look, the wound, the death and the end of a blow included, and the states
# before and after each step. Only the one whom the plan gave an ailment has it, from that step on, and it begins in that step. Once gone it stays gone. Fatigue goes
# with the first whole rest, for everybody, and its condition is there exactly as long as the buff that carries it.
function Assert-RecoveryAilments($Run, $All) {
    $ails = @{ 'e6f2fc5d73d88064583cb828801212f4' = 'fatigue'; 'caae9592917719a41b601b678a8e6ddf' = 'the curse'; 'd97e60ae53bb37742beb787678cb9552' = 'the carried disease' }; $tired = 'e6f2fc5d73d88064583cb828801212f4'; $ids = @($Run.steps | ForEach-Object { [string]$_.id })
    $rests = @(for ($k = 1; $k -le $ids.Count; $k++) { if ([string]$Run.steps[$k - 1].do -ceq 'camp' -and (Get-KmcPlanField $Run.steps[$k - 1].result 'cancelled') -ne $true) { $k } })
    $since = @{}; foreach ($want in $Run.plan.steps) { if ([string]$want.do -cne 'inject') { continue }; $fact = [string](Get-KmcPlanField $want 'fact'); if ($ails.ContainsKey($fact) -and -not (Get-KmcPlanField $want 'remove')) { $since["$($want.unit) $fact"] = [Array]::IndexOf($ids, [string]$want.id) + 1 } }
    # Part of a step: 0 its state before, 1 what was seen in it, 2 its state after.
    $moments = New-Object 'System.Collections.Generic.List[object]'; $note = { param($Name, $Where, $Step, $Part, $At, $Buffs, $Conditions) $moments.Add([pscustomobject]@{ name = $Name; where = $Where; step = $Step; part = $Part; at = [double]$At; n = $moments.Count; buffs = @($Buffs); felt = $(if ($null -ne $Conditions) { @($Conditions) -ccontains 'Fatigued' }); door = $(if ($null -ne $Conditions) { @($Conditions) -ccontains 'DeathDoor' }); over = $false; early = $Part -eq 0; short = $false; up = $false }) }; $doors = Get-RecoveryDoors $Run
    # An ailment ends with the death of who has it, or with a whole rest, and in no other step.
    $ends = { param($Name, $Step) $row = $Run.steps[$Step - 1]; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$row.id })[0]; $rests -contains $Step -or ((Get-KmcPlanField $want 'kills') -and [string]$(if ([string]$row.do -ceq 'inject') { $want.unit } else { $want.target }) -ceq $Name) }
    foreach ($one in $All) { if ($one.step -and $one.field -cne 'row' -and $one.look.PSObject.Properties['buffs']) { & $note $one.name $one.where $one.step 1 $one.at $one.look.buffs $(if ($one.look.PSObject.Properties['conditions']) { ,@($one.look.conditions) }); $moments[$moments.Count - 1].over = $one.field -cin 'after','later'; $moments[$moments.Count - 1].up = $one.look.conscious -eq $true; $moments[$moments.Count - 1].early = $one.field -ceq 'before' -or ($one.field -ceq 'life' -and [string]$Run.steps[$one.step - 1].do -ceq 'observe') }
        elseif ($one.in -and $one.look.PSObject.Properties['conditions']) { & $note $one.name $one.where $one.in 1 $one.at $(if (@($one.look.conditions) -ccontains 'Fatigued') { $tired }) $null; $moments[$moments.Count - 1].short = $true; $moments[$moments.Count - 1].up = $one.look.conscious -eq $true; $moments[$moments.Count - 1].door = @($one.look.conditions) -ccontains 'DeathDoor' } }   # The log's own looks say what is felt and not what carries it.
    for ($k = 1; $k -le $ids.Count; $k++) { $row = $Run.steps[$k - 1]; foreach ($part in @('before', 0, (Get-KmcPlanField $row 'before')), @('units', 1, (Get-KmcPlanField $row.result 'units')), @('after', 2, (Get-KmcPlanField $row 'after'))) { foreach ($state in @($part[2])) {
        $name = [string](Get-KmcPlanField $state 'unit'); if ($state -isnot [pscustomobject] -or -not $name -or $name -cmatch '^[st]-' -or -not $state.PSObject.Properties['hp']) { continue }; if (-not $Run.units.PSObject.Properties[$name]) { throw "$($ids[$k - 1]) tells the state of '$name', who is nobody of this run." }; $where = "the state of $name $($part[0] -creplace '^units$', 'in') $($ids[$k - 1])"
        foreach ($field in 'buffs','conditions') { $list = $state.PSObject.Properties[$field]; if ($null -eq $list -or $list.Value -isnot [array]) { throw "$where has no list of $field." } }
        & $note $name $where $k $part[1] 1e9 @($state.buffs | ForEach-Object { ([string](Get-KmcPlanField $_ 'buff')).Split(':')[-1] }) $state.conditions; $moments[$moments.Count - 1].over = $part[1] -eq 2 } } }
    foreach ($its in @($moments | Group-Object name)) { $wore = @{}; $last = @{}; $shed = @{}; $turn = @{}
        foreach ($one in @($its.Group | Sort-Object step, part, at, n)) { $worn = @($one.buffs | Where-Object { [string]$_ -clike "$tired*" }).Count -gt 0; if ($null -ne $one.felt -and $one.felt -ne $worn) { throw "$($one.where) has the condition of fatigue ($($one.felt)) and its buff ($worn)." }
            if ($null -ne $one.door) { $was, $is = $doors[$one.name][($one.step - 1)..$one.step]; $may = $(if ($one.early) { ,@($was) } elseif ($one.over -or $was -eq $is -or $turn["$($one.step)"]) { ,@($is) } else { ,@($was, $is) })
                if ($may -cnotcontains $one.door) { throw "$($one.where) is $(if ($one.door) { 'at' } else { 'not at' }) Death's Door, and by what happened until then it is $(if ($one.door) { 'not' } else { 'there' })." }; if ($one.door -eq $is) { $turn["$($one.step)"] = $true } }
            foreach ($ail in @($ails.Keys)) { $on = @($one.buffs | Where-Object { [string]$_ -clike "$ail*" }).Count -gt 0; $from = $since["$($one.name) $ail"]
                if ($one.short -and $ail -cne $tired) { continue }; if (-not $on) { if ($wore[$ail] -and -not $shed[$ail]) { $shed[$ail] = $one.where; $since_ = $last[$ail]
                        $way = @(for ($k = $since_.step; $k -le $one.step; $k++) { if (-not ($k -eq $since_.step -and $since_.over) -and -not ($k -eq $one.step -and ($one.early -or ($one.up -and $rests -notcontains $k))) -and (& $ends $one.name $k)) { $k } }); if (-not $way.Count) { throw "$($one.where) has $($ails[$ail]) no more, which was there in $($wore[$ail]), and between them it neither died nor rested." } }; continue }; $wore[$ail] = $one.where; $last[$ail] = $one
                if (-not ($from -ge 1 -and $from -le $one.step)) { throw "$($one.where) has $($ails[$ail]), and the plan gave it $(if ($from -ge 1) { "in $($ids[$from - 1])" } else { 'to others alone' })." }
                if ($shed[$ail]) { throw "$($one.where) has $($ails[$ail]) again, which was gone in $($shed[$ail])." }
                if ($ail -ceq $tired -and @($rests | Where-Object { $_ -ge $from -and ($_ -lt $one.step -or ($_ -eq $one.step -and $one.over)) }).Count) { throw "$($one.where) still has fatigue after the rest." } } } }
    foreach ($one in @(Get-KmcPlanField $Run 'events' | Where-Object { $null -ne $_ })) { $kind = [string]$one.k; $ail = $(if ($kind -ceq 'buff+') { ([string]$one.buff).Split(':')[-1] } elseif ($kind -ceq 'cond' -and $one.on -eq $true -and [string]$one.condition -ceq 'Fatigued') { $tired }); if (-not $ail -or -not $ails.ContainsKey($ail) -or [string]$one.unit -cmatch '^[st]-') { continue }
        $from = $since["$($one.unit) $ail"]; if (-not ($from -ge 1) -or $ids[$from - 1] -cne [string]$one.step) { throw "$($one.unit) got $($ails[$ail]) in $($one.step), and the plan gave it $(if ($from -ge 1) { "in $($ids[$from - 1])" } else { 'to others alone' })." } }
    # And the game's own words for an end, and for Death's Door, in the step that brings it.
    foreach ($one in @(Get-KmcPlanField $Run 'events' | Where-Object { $null -ne $_ -and [string]$_.k -cin 'buff-','cond' -and [string]$_.unit -cnotmatch '^[st]-' })) { $kind = [string]$one.k; $in = [Array]::IndexOf($ids, [string]$one.step) + 1; $name = [string]$one.unit; if ($in -lt 1) { continue }
        $ail = $(if ($kind -ceq 'buff-') { ([string]$one.buff).Split(':')[-1] } elseif ($kind -ceq 'cond' -and $one.on -eq $false -and [string]$one.condition -ceq 'Fatigued') { $tired }); if ($ail -and $ails.ContainsKey($ail) -and -not (& $ends $name $in)) { throw "$name lost $($ails[$ail]) in $($one.step), where it neither died nor rested." }
        # In the step of its death that comes after the death, as all recorded games tell it: not while the hostile still comes near, aims or hits.
        if ($ail -and $ails.ContainsKey($ail) -and $rests -notcontains $in -and -not @($Run.events | Where-Object { [string]$_.k -ceq 'life' -and [string]$_.step -ceq [string]$one.step -and [string]$_.unit -ceq $name -and [string]$_.state -ceq 'Dead' -and $_.n -lt $one.n -and $_.f -le $one.f }).Count) { throw "$name lost $($ails[$ail]) in $($one.step) before it died there." }
        if ($kind -ceq 'cond' -and [string]$one.condition -ceq 'DeathDoor' -and $doors.ContainsKey($name) -and ($doors[$name][$in - 1] -eq $one.on -or $doors[$name][$in] -ne $one.on)) { throw "$name $(if ($one.on) { 'came to' } else { 'left' }) Death's Door in $($one.step), where nothing brings that." } }
}
# What no look at everybody may change without its cause, in all recorded games: portrait and ownership never; what somebody is able to do and wears only with a
# level, a retraining or a feature that the plan takes away; the area only on a journey; the own mind only for the write of a save. Everybody is in the world and in
# the party, and whoever is up is awake and free of conditions, except Death's Door, a companion just brought back, which lies helpless until the night, and the
# fatigue that the plan gave to this one: the game's condition is there exactly as long as the buff that carries it. Other buffs are not held to this: a rest gives
# and ends some of its own. In the wound, the death and the end of a blow all of this holds as well, except the conditions of a fight and the own mind, which a loading
# run takes from the two for its second fight; the mind is compared from one calm look to the next.
function Assert-RecoveryKept($Run, $All) {
    Assert-RecoveryPlaces $Run $All; Assert-RecoveryOwners $Run $All; if (-not (Get-KmcPlanField $Run 'loading')) { Assert-RecoveryPeace $Run; Assert-RecoveryOrders $Run }; Assert-RecoveryAilments $Run $All
    # The log's own looks have them in the party and in the world as well, at every moment that it tells of.
    foreach ($one in $All) { if ($one.step -or $one.name -cmatch '^[st]-' -or ($one.name -clike '*Mount' -and $null -eq $one.look.master)) { continue }
        foreach ($field in @(@('isPet',($one.name -clike '*Mount')),@('party',$true),@('listed',$true),@('inState',$true),@('view',$true))) { $its = $one.look.PSObject.Properties[$field[0]]; if ($null -eq $its -or $its.Value -ne $field[1]) { throw "$($one.where) has $($field[0]) $(if ($null -ne $its) { $its.Value }), not $($field[1])." } } }
    foreach ($its in @($All | Where-Object { $_.step -and $_.field -cin 'life','before','evening','after','later','hurt','killed','left' -and $_.name -cnotmatch '^[st]-' -and ($_.name -cnotlike '*Mount' -or $null -ne $_.look.master) } | Group-Object id)) { $was = $null; $calm = $null
        foreach ($one in @($its.Group | Sort-Object at, order)) { $l = $one.look; $has = $l.PSObject.Properties; $who = "$($one.where)"; $pet = $one.name -clike '*Mount'; $do = [string]$Run.steps[$one.step - 1].do
            foreach ($field in @(@('isPet',$pet),@('party',$true),@('listed',$true),@('inState',$true),@('view',$true))) { if (-not $has[$field[0]] -or $l.($field[0]) -ne $field[1]) { throw "$who has $($field[0]) $(Get-KmcPlanField $l $field[0]), not $($field[1])." } }
            $woken = $one.field -ceq 'evening' -and $pet
            if ($l.conscious -eq $true) {
                if ($l.hidden -ne $false -or ($l.awake -ne $true -and -not $woken -and -not ($null -eq $was -and $pet -and @($Run.plan.steps | Where-Object { [string]$_.do -ceq 'retrain' }).Count))) { throw "$who is up and hidden $($l.hidden), awake $($l.awake)." }
                $more = @($(if ($one.field -cnotin 'hurt','killed','left') { $l.conditions }) | Where-Object { [string]$_ -cne 'DeathDoor' -and -not ($has['buffs'] -and [string]$_ -ceq 'Fatigued') -and -not ($woken -and $l.hp -le 1 -and [string]$_ -cin 'Helpless','Unconscious') }); if ($more.Count) { throw "$who is up with $($more -join ', '), which nothing gave." } }
            if ($null -ne $was) { $w = $was.look; $between = @(for ($k = $was.step + 1; $k -le $one.step; $k++) { $id = [string]$Run.steps[$k - 1].id; @($Run.plan.steps | Where-Object { [string]$_.id -ceq $id })[0] })
                $made = @($between | Where-Object { ([string]$_.do -ceq 'retrain' -and [string]$_.actor -ceq $one.name) }).Count; $lost = @($between | Where-Object { [string]$_.do -ceq 'inject' -and (Get-KmcPlanField $_ 'remove') -and [string]$_.unit -ceq $one.name }).Count
                foreach ($field in 'portrait','petsOfMaster','features','equipment','area','ai') { $w = $was.look; if ($field -ceq 'ai') { if ($one.field -cin 'hurt','killed','left' -or $null -eq $calm) { continue }; $w = $calm.look }; if (-not $has[$field] -or -not $w.PSObject.Properties[$field]) { if ([bool]$has[$field] -ne [bool]$w.PSObject.Properties[$field]) { throw "$who says nothing of $field, or the look before it does not." }; continue }
                    if ((@($w.$field | Sort-Object) -join ' ') -ceq (@($l.$field | Sort-Object) -join ' ')) { continue }
                    if (($field -cin 'features','equipment' -and $made) -or ($field -ceq 'features' -and ($lost -or $l.level -ne $w.level)) -or ($field -ceq 'area' -and $do -ceq 'travel' -and $one.field -ceq 'after')) { continue }
                    throw "$($one.name) has another $field in $who than in $($was.where), and nothing between them changes it." } }
            $was = $one; if ($one.field -cnotin 'hurt','killed','left') { $calm = $one } } }
}
# Who was called back to life, over the whole run: in a camp, inside one of the game's own recoveries of the dead (whom is said by Assert-RecoveryOnlyDead); and the
# one who is retrained, alive, once, by the game's own retraining. Nothing else in any recorded run does it, a companion that gets up after a fight included.
function Assert-RecoveryRaised($Run) {
    $log = Get-RecoveryLog $Run; $tried = @{}
    foreach ($one in $log) { if ([string]$one.k -cnotin 'try','resurrected') { continue }
        $unit = [string](Get-KmcPlanField $one 'unit'); $in = Get-KmcPlanField $one 'recovery'; $want = @($Run.plan.steps | Where-Object { [string]$_.id -ceq [string]$one.step }); $do = $(if ($want.Count -eq 1) { [string]$want[0].do })
        if ($do -ceq 'camp' -and @($log | Where-Object { [string]$_.k -ceq 'recover' -and $null -ne $in -and $_.n -eq $in -and [string]$_.step -ceq [string]$one.step -and $one.n -gt $_.n -and $one.n -le $_.done }).Count -eq 1) { continue }
        if ($do -ceq 'retrain' -and $null -eq $in -and $unit -ceq [string]$want[0].actor -and [string](Get-KmcPlanField $one 'id') -ceq [string]$Run.units.$unit.id -and $one.is.conscious -eq $true -and $one.is.finallyDead -eq $false) {
            $before = [string]$tried[[string]$one.step]; $tried[[string]$one.step] = $before + [string]$one.k; if ($tried[[string]$one.step] -cin 'try','tryresurrected') { continue } }
        throw "Somebody was called back to life outside the game's rest: '$($one.k)' of $(if ($unit) { $unit } else { 'a stranger' }) in $($one.step) (row $($one.n))." }
}
# What the engine reported, in its order: every event has its number and its frame, none goes back, and every damage says whether it was dealt or only asked about.
function Assert-RecoveryEvents($Run) {
    $n = 0; $f = 0
    foreach ($one in @(Get-KmcPlanField $Run 'events' | Where-Object { $null -ne $_ } | Sort-Object n)) {
        if (-not (Test-RecoveryNumber $one.n) -or ($one.f -isnot [int] -and $one.f -isnot [long]) -or $one.n -le $n -or $one.f -lt $f) { throw "The '$($one.k)' after event $n (number '$($one.n)', frame '$($one.f)') is not in order." }; $n = $one.n; $f = $one.f
        if ([string]$one.k -ceq 'deal' -and (Get-KmcPlanField $one 'fake') -isnot [bool]) { throw "The damage of event $n does not say whether it was dealt." } }
}
# Whom a camp found without an owner, at one of its looks: a list, also of one alone or of nobody.
function Get-RecoveryOthers($Result, [string]$Look) {
    $all = Get-KmcPlanField $Result 'others'; $one = $(if ($all -is [pscustomobject]) { $all.PSObject.Properties[$Look] }); if ($null -eq $one -or $one.Value -isnot [array]) { return $null }
    return ,$one.Value
}
# Every look that a row of the record holds: its unit, the other of the two, how an attempt left it, and both of each member of a recovery call.
function Get-RecoveryLooks($Row) {
    $all = @(foreach ($name in 'is','other','left') { Get-KmcPlanField $Row $name }); foreach ($list in 'roster','ended') { foreach ($one in @(Get-KmcPlanField $Row $list)) { if ($null -ne $one) { foreach ($name in 'is','other') { $all += Get-KmcPlanField $one $name } } } }
    return @($all | Where-Object { $null -ne $_ })
}
# Nobody's, from both sides, in every moment that the record holds from the camp on: the animal without an owner, its last owner without a companion, and
# nobody else with it. What stands beside an animal in a row is its owner or its companion: beside this one there is nobody.
function Assert-RecoveryNobodys($Log, [int]$From, [string]$Id, [string]$OwnerId, [string]$Unit) {
    foreach ($row in @($Log | Where-Object { $_.n -gt $From })) {
        $where = "$($row.k) of $($row.step), row $($row.n)"
        foreach ($look in @(Get-RecoveryLooks $row)) {
            if (-not $look.PSObject.Properties['master'] -or -not $look.PSObject.Properties['pet']) { throw "A look does not say whose companion it is or who is its own ($where)." }
            if ([string]$look.id -ceq $Id) { if ($null -ne $look.master -or $null -ne $look.pet) { throw "$Unit belongs to somebody again ($where)." } }
            elseif ([string]$look.pet -ceq $Id) { throw "Somebody has $Unit as companion again ($where)." }
            elseif ([string]$look.id -ceq $OwnerId -and $null -ne $look.pet) { throw "The last owner of $Unit has a companion again ($where)." }
        }
        foreach ($one in @($row) + @(foreach ($list in 'roster','ended') { Get-KmcPlanField $row $list })) { if ($null -ne $one -and [string](Get-KmcPlanField $one 'id') -ceq $Id -and $null -ne (Get-KmcPlanField $one 'other')) { throw "$Unit has somebody at its side again ($where)." } }
    }
}
# Two companions whose owners lost them after their death. They are nobody's and no owner has one. In the recorded game the rest knows neither: the game takes both
# out of the world soon after the loss, and no recovery call lists, tries, heals or rests them. That is the one outcome this accepts, for the chosen animal exactly as
# for the game's own: each lies as it died until it is gone, and once gone it stays gone. Any treatment of either fails, also if both had the same.
function Assert-RecoveryFormer($Run, [string]$Camp, [string]$Before, [string]$After, [string[]]$Units) {
    $gone = Get-RecoveryReleased $Run $Camp; $log = Get-RecoveryLog $Run; $r = (Get-KmcPlanRow $Run $Camp).result; $said = @{}
    if ((@($gone.Keys | Sort-Object) -join ',') -cne (@($Units | Sort-Object) -join ',')) { throw "The owners lost $(@($gone.Keys) -join ', ') before $Camp." }
    $calls = @(Select-RecoveryRows $log 'recover' '' $r.from $r.to); if ($calls.Count -lt 1) { throw "$Camp called no recovery." }
    foreach ($unit in $Units) {
        $id = $gone[$unit]; $owner = $unit -creplace 'Mount$', ''; if ($id -cne [string]$Run.units.$unit.id) { throw "$owner lost another animal than $unit." }
        foreach ($look in $Before, $After) { if ($null -ne (Get-RecoverySeen $Run $look $owner).pet) { throw "$owner still has a companion in $look." } }
        foreach ($look in 'before','evening','after','later') { $l = Get-KmcPlanField $r.$look $owner; if ($null -eq $l -or -not $l.PSObject.Properties['pet'] -or $null -ne $l.pet) { throw "$owner still has a companion in $Camp ($look)." } }
        Assert-RecoveryNobodys $log $r.from $id ([string]$Run.units.$owner.id) $unit
        # Between its death and the camp it lay dead like any other: the loss of its owner is no recovery.
        $fell = @($log | Where-Object { [string]$_.k -ceq 'life' -and [string](Get-KmcPlanField $_ 'id') -ceq $id -and [string]$_.state -ceq 'Dead' -and $_.n -le $r.from })
        if ($fell.Count -ne 1) { throw "$unit died $($fell.Count) times before $Camp." }
        Assert-RecoveryStayed $Run $unit $fell[0].n ($calls[0].n - 1) $Camp
        # No call of the rest holds it, at its start or at its end, and after the start of the camp nothing at all happens to it.
        foreach ($call in @($log | Where-Object { [string]$_.k -ceq 'recover' })) { foreach ($list in 'roster','ended') { if (@(Get-KmcPlanField $call $list | Where-Object { [string](Get-KmcPlanField $_ 'id') -ceq $id }).Count) { throw "The recovery of $($call.step) (row $($call.n)) still holds $unit, which belongs to nobody." } } }
        $done = @($log | Where-Object { $_.n -gt $r.from -and [string](Get-KmcPlanField $_ 'id') -ceq $id }); if ($done.Count) { throw "$unit belongs to nobody, and $($done[0].step) had a '$($done[0].k)' for it (row $($done[0].n))." }
        # Each look on its way, at the whole world: after the loss, before the camp, at its start, in the evening, at its end, six seconds later, and in the step after it.
        $lay = (Get-RecoverySeen $Run 'lying' $unit); $left = $false; $way = @(foreach ($at in @(@($Before, (Get-KmcPlanRow $Run $Before).result.others), @('before', (Get-RecoveryOthers $r 'before')), @('evening', (Get-RecoveryOthers $r 'evening')), @('after', (Get-RecoveryOthers $r 'after')), @('later', (Get-RecoveryOthers $r 'later')), @($After, (Get-KmcPlanRow $Run $After).result.others))) {
            if ($at[1] -isnot [array]) { throw "$Camp does not say who was there without an owner ($($at[0]))." }
            $one = @($at[1] | Where-Object { [string]$_.id -ceq $id }); if ($one.Count -gt 1) { throw "$unit stands twice in the world ($($at[0]))." }
            if (-not $one.Count) {
                # Before the rest it may be gone only if the look before says that the game is taking it away.
                if ([string]$at[0] -ceq $Before) { throw "$unit does not lie dead without an owner in $Before." }
                if ([string]$at[0] -ceq 'before' -and $going -ne $true) { throw "$unit is gone before $Camp, and nothing said that it was leaving." }
                $left = $true; "$($at[0]): gone"; continue }
            $l = $one[0]; if ($null -ne (Get-KmcPlanField $l 'fault')) { throw "$unit could not be read ($($at[0]))." }
            if ($null -ne (Get-KmcPlanField $l 'master') -or $null -ne (Get-KmcPlanField $l 'masterId')) { throw "$unit has an owner again ($($at[0]))." }
            if ($left) { throw "$unit is back in the world ($($at[0]))." }
            if ($l.finallyDead -ne $true -or $l.dead -ne $true -or $l.conscious -ne $false -or $l.hp -ne $lay.hp -or $l.damage -ne $lay.damage) { throw "$unit belongs to nobody and is $($l.life) with $($l.hp) hit points ($($at[0])), and it died with $($lay.hp)." }
            $going = Get-KmcPlanField $l 'leaving'; if ($going -isnot [bool]) { throw "Nothing says whether $unit is leaving ($($at[0]))." }; "$($at[0]): lies dead, leaving $going" })
        $said[$unit] = $way -join '; '
    }
    if (@($said.Values | Select-Object -Unique).Count -ne 1) { throw "The game did not treat both alike: $(@($Units | ForEach-Object { "$_ $($said[$_])" }) -join ' | ')." }
}
# A creature that a spell called up: its caster's, no companion, without the mark; killed by the hostile's blow, and nothing in the rest was for it.
function Assert-RecoverySummoned($Run, [string]$Cast, [string]$Death, [string]$Camp, [string]$Unit, [string]$Caster, [string]$By = '') {
    $call = (Get-KmcPlanRow $Run $Cast).result; $row = Get-KmcPlanRow $Run $Death; $id = [string]$Run.units.$Unit.id; $born = Get-KmcPlanField $call 'summoned'; $dead = Get-KmcPlanField $row.result 'killed'
    if ($null -eq $born -or [string]$born.id -cne $id -or [string]$call.summoner -cne [string]$Run.units.$Caster.id -or $born.conscious -ne $true -or $born.isPet -ne $false -or $born.resurrectOnRest -ne 0) { throw "$Cast called up no creature of $Caster that a rest passes over." }
    $spell = [string]@($Run.plan.steps | Where-Object { [string]$_.id -ceq $Cast })[0].ability; if (-not $spell -or ([string](Get-KmcPlanField $call 'ability')).Split(':')[-1] -cne $spell -or (Get-KmcPlanField $call 'acted') -ne $true -or [string](Get-KmcPlanField $call 'result') -cne 'Success') { throw "$Cast is not the declared spell, carried out: '$(Get-KmcPlanField $call 'ability')', '$(Get-KmcPlanField $call 'result')'." }
    # And the game's own word of it: one order of the caster, that spell from its beginning over its act to its end, with success.
    if (-not (Test-KmcPlanInteger (Get-KmcPlanField $call 'command')) -or $call.command -lt 1) { throw "$Cast does not say which order it was ('$(Get-KmcPlanField $call 'command')')." }
    $told = @($Run.events | Where-Object { [string]$_.step -ceq $Cast -and [string]$_.k -ceq 'command' -and [string]$_.unit -ceq $Caster } | Sort-Object n); $said = @($told | ForEach-Object { "$($_.phase) $($_.result) of $(([string](Get-KmcPlanField $_ 'ability')).Split(':')[-1]) in $($_.command)" }) -join ', '
    $due = @('start None','act Success','end Success' | ForEach-Object { "$_ of $spell in $(Get-KmcPlanField $call 'command')" }) -join ', '; if ($said -cne $due) { throw "The game's own record of $Cast is '$said', not '$due'." }
    if ((Get-KmcPlanField $born 'frame') -lt $told[1].f) { throw "$Unit was there before the spell of $Cast took effect." }
    if ($null -eq $dead -or [string]$dead.id -cne $id -or $dead.dead -ne $true -or $dead.finallyDead -ne $true) { throw "$Death did not kill $Unit for good." }
    if ($By) { Assert-RecoveryBlow $Run $Death $Unit $By $dead }
    else {   # By the declared wounds, with nobody else's hand in it: whole until then, and what they left is what it died with.
        $wound = @($Run.plan.steps | Where-Object { $_.id -ceq $Death })[0]; $hit = @($Run.events | Where-Object { [string]$_.step -ceq $Death -and [string]$_.k -ceq 'deal' })
        if ([string]$wound.do -cne 'inject' -or [string]$wound.unit -cne $Unit -or -not (Test-KmcPlanInteger (Get-KmcPlanField $wound 'damage')) -or $hit.Count) { throw "$Death is not the declared wounds of $Unit alone." }
        if ($born.hp -ne $born.maxHp -or $dead.hp -ne $born.maxHp - $wound.damage -or $row.result.after -ne $dead.hp) { throw "The wounds of $Death took $Unit from $($born.hp) of $($born.maxHp) hit points to $($row.result.after), and it died with $($dead.hp)." }
    }
    $log = Get-RecoveryLog $Run; $from = (Get-KmcPlanRow $Run $Camp).result.from
    $fell = @($log | Where-Object { [string]$_.k -ceq 'life' -and [string](Get-KmcPlanField $_ 'id') -ceq $id -and [string]$_.state -ceq 'Dead' }); if ($fell.Count -ne 1 -or [string]$fell[0].step -cne $Death) { throw "The record of the lives has $($fell.Count) deaths of $Unit." }
    foreach ($one in $fell + @($log | Where-Object { [string]$_.k -ceq 'finally' -and [string](Get-KmcPlanField $_ 'id') -ceq $id })) { if ([string]$one.step -cne $Death -or $one.f -gt $dead.frame -or $one.is.hp -ne $dead.hp) { throw "The game's word of the death of $Unit (row $($one.n)) is not of the death that $Death confirmed." } }
    foreach ($one in @(Select-RecoveryRows $log 'recover' '' $from)) {
        # Whom a call finds, it shows once as it begins and once as it ends; the game may pass the creature over, and then it is in neither list.
        $in = @($one.roster | Where-Object { [string]$_.id -ceq $id }).Count; $out = @(Get-KmcPlanField $one 'ended' | Where-Object { [string](Get-KmcPlanField $_ 'id') -ceq $id }).Count
        if ($in -gt 1 -or $in -ne $out) { throw "A recovery of $Camp (row $($one.n)) shows $Unit $in time(s) as it began and $out as it ended." }
        foreach ($asked in @($one.roster | Where-Object { [string]$_.id -ceq $id })) { if ($asked.resurrectOnRest -ne 0) { throw "$Camp found a mark on $Unit." } }
        # The recovery wakes without an event: what it left of the creature stands in the call's own end.
        foreach ($end in @(@($one.roster) + @(Get-KmcPlanField $one 'ended') | Where-Object { [string](Get-KmcPlanField $_ 'id') -ceq $id })) { $is = Get-KmcPlanField $end 'is'; if ($is -isnot [pscustomobject] -or $end.finallyDead -ne $true -or $is.finallyDead -ne $true -or $is.conscious -ne $false -or $is.hp -ne $dead.hp) { throw "$Unit is up after its death: in the recovery of row $($one.n)." } } }
    # Nothing of the rest is for it, also not for one moment before the game takes it away: from its death to the end of the run.
    $gift = @($log | Where-Object { $_.n -gt $fell[0].n -and [string](Get-KmcPlanField $_ 'id') -ceq $id -and [string]$_.k -cin 'try','resurrected','rest','night','life' }); if ($gift.Count) { throw "$($gift[0].step) tried to bring $Unit back ($($gift[0].k), row $($gift[0].n))." }
    $away = $false
    foreach ($name in 'before','evening','after','later') {
        $look = Get-KmcPlanField (Get-KmcPlanRow $Run $Camp).result.$name $Unit; if ($null -eq $look -or [string](Get-KmcPlanField $look 'id') -cne $id) { throw "$Camp does not say what became of $Unit ($name)." }
        if ((Get-KmcPlanField $look 'missing') -eq $true) {   # The game took it away: a unit it still knew by its identity, and no longer in the world. What its last state still says is no better.
            $away = $true; $last = Get-KmcPlanField $look 'last'; if ($last -is [pscustomobject] -and ($last.finallyDead -ne $true -or $last.conscious -ne $false -or $last.hp -ne $dead.hp)) { throw "$Unit is up after its death: $($last.life) with $($last.hp) hit points as it went ($name of $Camp)." }; continue }
        if ($away) { throw "$Unit is back in the world ($name of $Camp)." }
        if ($look.finallyDead -ne $true -or $look.conscious -ne $false -or $look.hp -ne $dead.hp) { throw "$Unit is up after its death: $($look.life) with $($look.hp) hit points ($name of $Camp)." }
    }
}
