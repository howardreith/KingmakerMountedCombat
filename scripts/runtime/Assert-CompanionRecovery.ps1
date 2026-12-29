# What a companion's death and the party's rest must show (cavalier-plans/recovery-*.json). A rest counts only as the game's own party rest that came to
# its end; a companion counts as recovered only if this rest brought back the very animal that lay finally dead before it, and it stayed up.
# The stock companion that dies and rests beside Mounted Combat's own animal in one run is held to the same rules by the same lines.
$script:RecoveryAreas = @{ field = '15204920895b4c54a9ac88c58cff10bf'; olegs = 'ead426a6c23d39548a670ee515d77df4' }
$script:RecoveryKeeps = @('id','blueprint','name','customName','portrait','level','experience','features','equipment','master','pet','petsOfMaster')

function Get-RecoveryLife($Rows, [string]$Unit, [string]$What) {
    $life = Get-KmcPlanField $Rows $Unit
    if ($null -eq $life -or $life -isnot [pscustomobject]) { throw "$What says nothing of $Unit." }
    foreach ($field in 'conscious','dead','finallyDead','deathDoor','controllable','inGame','inState','view') { if ((Get-KmcPlanField $life $field) -isnot [bool]) { throw "$What does not say of $Unit whether it is '$field'." } }
    foreach ($field in 'frame','hp','damage','maxHp','level','experience','attributeDamage','attributeDrain') { if (-not (Test-KmcPlanInteger (Get-KmcPlanField $life $field))) { throw "$What has no '$field' of $Unit." } }
    return $life
}
function Get-RecoverySeen($Run, [string]$Step, [string]$Unit) { return Get-RecoveryLife (Get-KmcPlanRow $Run $Step).result.life $Unit $Step }
function Get-RecoveryKeep($Life) { return ConvertTo-Json -Compress -Depth 4 -InputObject @(foreach ($field in $script:RecoveryKeeps) { ,@($field, (Get-KmcPlanField $Life $field)) }) }

# The same one animal of the same owner, with everything it is and wears. Its buffs are not compared: a rest and a death end some of them by the game's rules.
function Assert-RecoverySameAnimal($Before, $After, [string]$What) {
    foreach ($field in $script:RecoveryKeeps) {
        $was = ConvertTo-Json -Compress -Depth 4 -InputObject @(Get-KmcPlanField $Before $field); $is = ConvertTo-Json -Compress -Depth 4 -InputObject @(Get-KmcPlanField $After $field)
        if ($was -cne $is) { throw "$What changed its ${field}: $was became $is." }
    }
}
# Alive, on its feet, in the world and its owner's only companion.
function Assert-RecoveryAlive($Run, $Life, [string]$Unit, [string]$What) {
    if ($Life.conscious -ne $true -or $Life.dead -ne $false -or $Life.finallyDead -ne $false -or [string]$Life.life -cne 'Conscious' -or $Life.hp -lt 1) { throw "$What is $($Life.life) with $($Life.hp) hit points (finally dead: $($Life.finallyDead))." }
    if ($Life.inGame -ne $true -or $Life.inState -ne $true -or $Life.view -ne $true -or (Get-KmcPlanField $Life 'hidden') -ne $false) { throw "$What is not in the world." }
    $master = [string]$Run.units.($Unit -creplace 'Mount$', '').id
    if ([string]$Life.id -cne [string]$Run.units.$Unit.id -or [string]$Life.master -cne $master -or @($Life.petsOfMaster).Count -ne 1 -or [string]@($Life.petsOfMaster)[0] -cne [string]$Life.id) { throw "$What is not its owner's one companion." }
}
function Assert-RecoveryLying($Life, [string]$What) {
    if ($Life.dead -ne $true -or $Life.finallyDead -ne $true -or $Life.conscious -ne $false -or [string]$Life.life -cne 'Dead') { throw "$What does not lie finally dead: $($Life.life), finally dead $($Life.finallyDead)." }
}

# The death settings the plan declared were the effective ones.
function Assert-RecoveryPolicy($Run, [string]$Step, [bool]$TrueDeath, [bool]$Door) {
    $held = (Get-KmcPlanRow $Run $Step).result.policy.effective
    if ($held.trueDeath -ne $TrueDeath -or $held.deathDoorCondition -ne $Door) { throw "$Step did not hold the declared death settings." }
}

# One native death. By a hostile: the blow is one weapon hit of that hostile in this step, and its own damage took the animal below its last hit point.
# The game's life controller reported the death once, in this step.
function Assert-RecoveryDeath($Run, [string]$Step, [string]$Unit, [string]$By, [bool]$Permanent = $true) {
    $row = Get-KmcPlanRow $Run $Step
    $dead = Get-RecoveryLife ([pscustomobject]@{ $Unit = (Get-KmcPlanField $row.result 'killed') }) $Unit "The death in $Step"
    if ([string]$dead.id -cne [string]$Run.units.$Unit.id -or $dead.dead -ne $true) { throw "$Step did not kill $Unit." }
    if ($Permanent) { Assert-RecoveryLying $dead "$Unit after $Step" } elseif ($dead.finallyDead -ne $false) { throw "$Unit is finally dead after $Step under settings that spare it." }
    $falls = @(Get-KmcPlanEvents $Run $Step 'life' @{ unit = $Unit } | Where-Object { [string]$_.state -ceq 'Dead' })
    if ($falls.Count -ne 1) { throw "$Step shows $($falls.Count) deaths of $Unit." }
    if ($By) {
        $deals = @(Get-KmcPlanEvents $Run $Step 'deal' @{ by = $By; to = $Unit } | Where-Object { -not $_.fake })
        if ($deals.Count -lt 1 -or [int]$deals[-1].roll -eq 0 -or [int]$deals[-1].damage -lt 1) { throw "$Step holds no blow of $By that hurt $Unit." }
        $hit = @(Get-KmcPlanEvents $Run $Step 'roll' @{ by = $By; to = $Unit } | Where-Object { $_.id -eq $deals[-1].roll -and $_.hit -eq $true })
        if ($hit.Count -ne 1 -or $dead.damage -lt [int]$deals[-1].damage) { throw "The death of $Unit in $Step is not the blow's." }
    }
    # Whose rider was thrown: once, by the game's one landing check.
    $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]
    if (Get-KmcPlanField $want 'unseats') {
        if ((Get-KmcPlanField $row.result 'unseated') -ne $true) { throw "$Step did not end the mounted pair." }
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
}

# The rest itself: the declared area, the whole party, the game's own end of it. Every dead companion lay finally dead when it began, and nothing between its
# death and the rest had brought it back.
# Untraced: a loading run keeps no trace of events; there the looks before the rest stand for them.
function Assert-RecoveryRest($Run, [string]$Camp, [string[]]$Dead, [string]$Untraced) {
    $row = Get-KmcPlanRow $Run $Camp; $r = $row.result; $at = [string]$r.at
    if ([string]$row.do -cne 'camp' -or $null -eq $script:RecoveryAreas[$at] -or [string]$r.area -cne $script:RecoveryAreas[$at]) { throw "$Camp is no rest in a declared area." }
    $asleep = [double]$r.gameHoursAfter - [double]$r.gameHoursBefore
    if (-not ($asleep -ge 8)) { throw "$Camp took $([Math]::Round($asleep, 2)) game hours: no full rest." }
    $party = @($Run.party); $rested = @($r.rested)
    # Each living member of the party had the game's own night's rest, those whom this very rest brought back too.
    foreach ($unit in $party) { if (@($rested | Where-Object { [string]$_.unit -ceq $unit -and [string]$_.id -ceq [string]$Run.units.$unit.id }).Count -lt 1 -and $Dead -cnotcontains $unit) { throw "$unit did not rest in $Camp." } }
    $end = 0
    if ($at -ceq 'field') {
        $done = @($r.finished)
        if ($done.Count -ne 1) { throw "$Camp came to its end $($done.Count) times." }
        $done = $done[0]
        if ($done.succeeded -ne $true -or $done.applied -ne $true -or $done.skipped -ne $false -or $done.nightEncounter -ne $false -or $done.huntingEncounter -ne $false -or $null -ne $done.special) { throw "$Camp was cancelled, cut short or no more than waiting ($($done.result))." }
        if ($r.window.startsRest -ne $true -or @($r.phases | Where-Object { [string]@($_)[1] -clike 'Rest/Sleep/*' }).Count -lt 1) { throw "$Camp never slept." }
        if ($r.rations.needed -lt 1 -or $r.rations.before - $r.rations.after -ne $r.rations.needed) { throw "$Camp did not eat its rations." }
        $end = [int]$done.frame
    }
    else {
        # Oleg's own scene: no camp and no end of one. The night of each member, in one frame, is the rest.
        if ($r.scene -ne $true -or @($r.finished).Count) { throw "$Camp is not the rest scene at Oleg's." }
        $end = [int](@($rested | ForEach-Object { [int]$_.frame }) | Measure-Object -Maximum).Maximum
    }
    if ($null -ne (Get-KmcPlanField $r 'autosave') -and $r.autosave.restored -ne $true) { throw "$Camp did not return the autosave setting." }
    foreach ($unit in $Dead) {
        $life = Get-RecoveryLife $r.before $unit "The start of $Camp"
        Assert-RecoveryLying $life "$unit at the start of $Camp"
        if ($life.frame -lt $row.f -or $life.frame -gt $end) { throw "The start of $Camp was recorded at another time." }
        if ($Untraced) {
            $look = Get-RecoverySeen $Run $Untraced $unit; Assert-RecoveryLying $look "$unit in $Untraced"
            if ($look.frame -ge $life.frame -or [string]$look.id -cne [string]$life.id) { throw "$Untraced is no look at $unit before $Camp." }
            continue
        }
        # Since its last death: no step of the plan touched it, and the game never saw it alive.
        $fell = @($Run.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq $unit -and [string]$_.state -ceq 'Dead' -and $_.f -le $row.f })
        if ($fell.Count -lt 1) { throw "$unit never died before $Camp." }
        if (@($Run.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq $unit -and $_.n -gt $fell[-1].n -and $_.f -lt $row.f }).Count) { throw "$unit was brought back before $Camp." }
        $from = [Array]::IndexOf(@($Run.plan.steps | ForEach-Object { [string]$_.id }), [string]$fell[-1].step); $to = [Array]::IndexOf(@($Run.plan.steps | ForEach-Object { [string]$_.id }), $Camp)
        for ($i = $from + 1; $i -lt $to; $i++) { $s = $Run.plan.steps[$i]
            if (([string]$s.do -ceq 'inject' -and [string]$s.unit -ceq $unit) -or [string]$s.do -ceq 'rest') { throw "The plan touched $unit between its death and $Camp ($($s.id))." } }
    }
    return $end
}

# Brought back by this rest: once, by the game's own revival, during it; up again and well when the party woke, and still so six seconds later.
function Assert-RecoveryBack($Run, [string]$Camp, [string]$Unit, [string]$Untraced) {
    $r = (Get-KmcPlanRow $Run $Camp).result; $end = Assert-RecoveryRest $Run $Camp @($Unit) $Untraced
    $lay = Get-RecoveryLife $r.before $Unit "The start of $Camp"
    $back = @($r.resurrected | Where-Object { [string]$_.unit -ceq $Unit })
    if ($back.Count -ne 1) { throw "$Camp brought $Unit back $($back.Count) times: it " + $(if ((Get-RecoveryLife $r.after $Unit "The end of $Camp").finallyDead) { 'still lies dead.' } else { 'is up by other means.' }) }
    if ([string]$back[0].id -cne [string]$lay.id -or $back[0].frame -lt $lay.frame -or $back[0].frame -gt $end) { throw "The revival of $Unit does not belong to $Camp." }
    if (@($r.rested | Where-Object { [string]$_.unit -ceq $Unit -and [string]$_.id -ceq [string]$lay.id }).Count -lt 1) { throw "$Unit did not sleep after it was brought back." }
    $after = Get-RecoveryLife $r.after $Unit "The end of $Camp"; $later = Get-RecoveryLife $r.later $Unit "Six seconds after $Camp"
    if ($after.frame -le $end -or $later.frame -le $after.frame -or [double]$later.seconds - [double]$after.seconds -lt 6) { throw "The looks after $Camp are not of after it." }
    foreach ($look in @(@($after, "$Unit after $Camp"), @($later, "$Unit six seconds after $Camp"))) {
        Assert-RecoveryAlive $Run $look[0] $Unit $look[1]
        Assert-RecoverySameAnimal $lay $look[0] $look[1]
        # A night heals a player's companion whole (UnitRestExtension.CanHealNegativeEffects), after the one hit point it came back with.
        if ($look[0].damage -ne 0 -or $look[0].attributeDamage -ne 0 -or $look[0].attributeDrain -ne 0 -or $look[0].deathDoor -ne $false) { throw "$($look[1]) has $($look[0].damage) damage, $($look[0].attributeDamage) and $($look[0].attributeDrain) attribute points missing." }
    }
    # In the field the party sees it wake in the evening, before the night heals it: one hit point, or more by a spell of the party.
    if ([string]$r.at -ceq 'field') { $evening = Get-RecoveryLife $r.evening $Unit "The evening of $Camp"; if ($evening.dead -ne $false -or $evening.hp -lt 1 -or ($evening.hp -ne 1 -and @($r.healedByParty) -cnotcontains $Unit)) { throw "$Unit spent the evening of $Camp $($evening.life) with $($evening.hp) hit points." } }
}

# As it was before its death: the same animal, and its player's to command as before.
function Assert-RecoveryAsBefore($Run, [string]$Alive, [string]$Woke, [string]$Unit) {
    $was = Get-RecoverySeen $Run $Alive $Unit; $is = Get-RecoverySeen $Run $Woke $Unit
    Assert-RecoveryAlive $Run $was $Unit "$Unit in $Alive"; Assert-RecoveryAlive $Run $is $Unit "$Unit in $Woke"
    Assert-RecoverySameAnimal $was $is "$Unit in $Woke"
    if ($was.controllable -ne $is.controllable) { throw "$Unit is $(if (!$is.controllable) { 'no longer' } else { 'only now' }) the player's to command." }
}

# After the rest: ridden by its owner through the ordinary control as a new pair, moved as a pair, and left again.
function Assert-RecoveryRidden($Run, [string]$Mount, [string]$Move, [string]$Dismount, [string]$Rider) {
    $pair = (Get-KmcPlanRow $Run $Mount).result.pair
    Assert-KmcPlanMountRecord $pair ([string]$Run.units.$Rider.id) ([string]$Run.units.($Rider + 'Mount').id)
    foreach ($earlier in @($Run.steps | Where-Object { [string]$_.do -ceq 'mount' -and [string]$_.id -cne $Mount -and [int]$_.f -lt (Get-KmcPlanRow $Run $Mount).f })) { if ([string]$earlier.result.pair.id -ceq [string]$pair.id) { throw "$Mount is the pair that ended in $($earlier.id)." } }
    $moved = Get-KmcPlanRow $Run $Move
    foreach ($unit in $Rider, ($Rider + 'Mount')) {
        $from = @($moved.before | Where-Object { [string]$_.unit -ceq $unit }); $to = @($moved.after | Where-Object { [string]$_.unit -ceq $unit })
        if ($from.Count -ne 1 -or $to.Count -ne 1) { throw "$Move does not say where $unit was." }
        $way = [Math]::Sqrt([Math]::Pow([double]$to[0].at[0] - [double]$from[0].at[0], 2) + [Math]::Pow([double]$to[0].at[2] - [double]$from[0].at[2], 2))
        if (-not ($way -ge 2)) { throw "$unit went $([Math]::Round($way, 2)) m in $Move." }
    }
    if ((Get-KmcPlanRow $Run $Dismount).result.dismounted -ne $true) { throw "$Rider did not get off in $Dismount." }
}
# The next fight: an ordinary attack of the pair on a hostile in combat.
function Assert-RecoveryFought($Run, [string]$Step, [string]$Rider, [string]$Target) {
    if (@(Get-KmcPlanEvents $Run $Step 'roll' @{ by = $Rider; to = $Target }).Count -lt 1) { throw "$Rider did not attack in $Step." }
}
# The game's other setting: whoever fell in the fight gets up after it, before and without any rest, and a rest afterwards revives nobody.
function Assert-RecoveryRose($Run, [string]$Death, [string]$Seen, [string]$Unit) {
    Assert-RecoveryDeath $Run $Death $Unit '' $false
    $life = Get-RecoverySeen $Run $Seen $Unit
    Assert-RecoveryAlive $Run $life $Unit "$Unit in $Seen"
    Assert-RecoverySameAnimal (Get-KmcPlanRow $Run $Death).result.killed $life "$Unit in $Seen"
}
