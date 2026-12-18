# Cavalier Sprint 03A Tactician combat reader (cavalier-tactician-combat; review R4.4, charter C03A-2). A command label and a lower
# daily pool establish different facts, so this reader decides every command's outcome from the native action state recorded
# before it, never from the product: in turn-based combat a not-yet-started command whose caster has a cooldown for its type is
# finished by UnitActionController.TickCommandTurnBased with ForceFinishForTurnBased(ResultType.Success) (refused).
# UnitCommand.ForceFinish sets IsActed on it (SetIsActed(true) for a caster in turn-based combat) but never raises the act event
# (HandleUnitCommandDidAct, only UnitCommand.Tick), and UpdateCooldowns is never reached: acted is true on both, the event only on a paid one;
# otherwise it acts once, UnitEntityData.UpdateCooldowns adds 6 s to its standard or swift cooldown and nothing else, and its ability
# spends exactly one use. HasCooldownForCommand (turn-based): Swift is SwiftAction > 0; Standard is a running Move or !HasStandardAction
# (UsedStandardAction = StandardAction > 0 or IsStandardActionRestricted; UsedTwoMoveAction = MoveAction > (IsMoveActionRestricted ? 0 : 3)).
# The recorded native predicates must agree with that derivation, and each refused command must have been available and targetable,
# so its refusal can only be the action economy. Every check runs on its own; every failure is reported together.

$script:KmcTacticianChallengeAbility = 'baafaf605cf7ae6d09d4f054690406c5'
$script:KmcTacticianCooldownSeconds = 6.0
$script:KmcTacticianCooldownSlack = 0.001
# Kingmaker 2.1.7b BlueprintAbility.GetRange: AbilityRange.Long is 50 feet (15.24 m); the foe must be within it so Challenge never approaches.
$script:KmcTacticianLongRangeMeters = 15.24

function Get-KmcTacticianCombatNumber($Value, [string]$Label) {
    if (!(Test-KmcTacticianNumber $Value)) { throw "$Label is not a number." }
    return [double]$Value
}

# The native predicate HasCooldownForCommand for one command type in turn-based combat, derived from the recorded raw state.
function Get-KmcTacticianCombatBlocked($Native, [string]$Type) {
    foreach ($field in @('moveRunning','standardRestricted','moveRestricted')) { if ($Native.$field -isnot [bool]) { throw "Native state lacks $field." } }
    $standard = Get-KmcTacticianCombatNumber $Native.standard 'standard cooldown'
    $move = Get-KmcTacticianCombatNumber $Native.move 'move cooldown'
    $swift = Get-KmcTacticianCombatNumber $Native.swift 'swift cooldown'
    switch -CaseSensitive ($Type) {
        'Swift' { return $swift -gt 0 }
        'Standard' { return $Native.moveRunning -or $standard -gt 0 -or $Native.standardRestricted -or $move -gt $(if ($Native.moveRestricted) { 0 } else { 3 }) }
        default { throw "Command type '$Type' is neither Swift nor Standard." }
    }
}

# The recorded native predicates agree with the derivation from the raw cooldowns and restrictions.
function Assert-KmcTacticianCombatNative($Native, [string]$Label) {
    foreach ($field in @('blockStandard','blockMove','blockSwift','hasStandard','hasMove','hasSwift','canAct','inCombat','surprising','stateCanAct','nauseated')) {
        if ($Native.$field -isnot [bool]) { throw "$Label native state lacks $field." }
    }
    if ($Native.blockSwift -ne (Get-KmcTacticianCombatBlocked $Native 'Swift') -or $Native.blockStandard -ne (Get-KmcTacticianCombatBlocked $Native 'Standard') -or
        $Native.hasSwift -eq $Native.blockSwift -or !$Native.canAct -or !$Native.inCombat) { throw "$Label native predicates disagree with the recorded cooldowns, or the caster could not act in combat." }
}

function Get-KmcTacticianCombatCooldownName([string]$Type) { if ($Type -ceq 'Swift') { 'swift' } elseif ($Type -ceq 'Standard') { 'standard' } else { throw "Command type '$Type'." } }

function Test-KmcTacticianCombatSame([double]$A, [double]$B) { return [Math]::Abs($A - $B) -le $script:KmcTacticianCooldownSlack }

# The shape every command shares: its caster, ability, declared and runtime action, target, turn, and a clean dispatch.
function Assert-KmcTacticianCombatShape($C, [string]$Kind, [string]$Caster, [string]$Foe, [string]$PickKey) {
    if ([string]$C.kind -cne $Kind -or [string]$C.caster -cne $Caster -or [string]$C.commandExecutor -cne $Caster -or [string]$C.commandSpell -cne [string]$C.ability -or
        $null -ne $C.runFault -or $C.interruptedUnfinished -isnot [bool] -or $C.interruptedUnfinished -or $C.finished -isnot [bool] -or !$C.finished) {
        throw "The $Kind command is not $Caster's own, cleanly dispatched and finished command."
    }
    $type = if ($Kind -ceq 'standard') { 'Standard' } else { 'Swift' }
    if ([string]$C.commandType -cne $type -or [string]$C.runtimeAction -cne $type -or [string]$C.abilityAction -cne $type) { throw "The $Kind command is not a $type action (command, runtime and declared)." }
    if ($Kind -ceq 'challenge') {
        if ([string]$C.ability -cne $script:KmcTacticianChallengeAbility -or [string]$C.target -cne $Foe) { throw 'The Challenge command is not the Challenge ability against the foe.' }
    }
    else {
        $form = if ($Kind -ceq 'swift') { 'Swift' } else { 'Standard' }
        if ((Get-KmcTacticianVariantKey ([string]$C.ability) $form) -cne $PickKey -or [string]$C.target -cne $Caster) { throw "The $Kind command is not the $form variant of the pick, cast on the caster." }
    }
    if ($C.available -isnot [bool] -or !$C.available -or $C.canTarget -isnot [bool] -or !$C.canTarget) { throw "The $Kind ability was not available and targetable before its command." }
    if ($C.turnBefore.turnBased -isnot [bool] -or !$C.turnBefore.turnBased -or [string]$C.turnBefore.unit -cne $Caster -or
        $C.turnAfter.turnBased -isnot [bool] -or !$C.turnAfter.turnBased -or [string]$C.turnAfter.unit -cne $Caster -or
        (Get-KmcTacticianInt $C.turnBefore.token 'turn') -ne (Get-KmcTacticianInt $C.turnAfter.token 'turn') -or
        (Get-KmcTacticianInt $C.turnBefore.round 'round') -ne (Get-KmcTacticianInt $C.turnAfter.round 'round') -or
        [string]$C.turnBefore.status -cnotin @('Preparing','Acting') -or [string]$C.turnAfter.status -cne 'Acting' -or $C.turnAfter.acting -isnot [bool] -or !$C.turnAfter.acting) {
        # A turn starts Preparing and acts once a command runs (TurnController.Tick); it must still be acting afterwards (not ending or ended).
        throw "The $Kind command did not run within $Caster's own turn-based turn (same turn, unit and round; still acting after)."
    }
    if ($C.acts -isnot [array]) { throw 'Act events are not an array.' }
    if ($C.ignoreCooldown -isnot [bool] -or $C.ignoreCooldown -or $C.enoughClose -isnot [bool]) { throw "The $Kind command ignored the cooldown or its approach state is not recorded." }
    $null = Get-KmcTacticianCombatNumber $C.foeDistance 'caster-to-foe distance'
    Assert-KmcTacticianCombatNative $C.nativeBefore "$Kind before"
    Assert-KmcTacticianCombatNative $C.nativeAfter "$Kind after"
    return $type
}

# The pool the command's ability spends, and the other one.
function Get-KmcTacticianCombatPools([string]$Kind) { if ($Kind -ceq 'challenge') { @('challenge','tactician') } else { @('tactician','challenge') } }

function Assert-KmcTacticianCombatPaid($C, [string]$Kind, [string]$Caster, [string]$Foe, [string]$PickKey) {
    $type = Assert-KmcTacticianCombatShape $C $Kind $Caster $Foe $PickKey
    if (Get-KmcTacticianCombatBlocked $C.nativeBefore $type) { throw "The native state before the $Kind command already blocked its $type action, so it cannot be the paid command." }
    if ($C.acted -isnot [bool] -or !$C.acted -or [string]$C.result -cne 'Success' -or $C.acts.Count -ne 1 -or [string]$C.acts[0].actor -cne $Caster -or [string]$C.acts[0].actionType -cne $type) {
        throw "The $Kind command did not act exactly once as a $type action."
    }
    $name = Get-KmcTacticianCombatCooldownName $type
    foreach ($field in @('standard','move','swift')) {
        $before = Get-KmcTacticianCombatNumber $C.nativeBefore.$field "$field before"
        $after = Get-KmcTacticianCombatNumber $C.nativeAfter.$field "$field after"
        $expected = if ($field -ceq $name) { $before + $script:KmcTacticianCooldownSeconds } else { $before }
        if (!(Test-KmcTacticianCombatSame $after $expected)) { throw "The $Kind command left the native $field cooldown at $after, not $expected (one $type action, nothing else)." }
    }
    if (!(Get-KmcTacticianCombatBlocked $C.nativeAfter $type)) { throw "The $type action was still free after the paid $Kind command." }
    $spent, $other = Get-KmcTacticianCombatPools $Kind
    if ((Get-KmcTacticianInt $C.poolsAfter.$spent "$spent after") -ne (Get-KmcTacticianInt $C.poolsBefore.$spent "$spent before") - 1 -or
        (Get-KmcTacticianInt $C.poolsAfter.$other "$other after") -ne (Get-KmcTacticianInt $C.poolsBefore.$other "$other before") -or
        (Get-KmcTacticianInt $C.poolsAfter."${spent}Max" 'maximum after') -ne (Get-KmcTacticianInt $C.poolsBefore."${spent}Max" 'maximum before')) {
        throw "The paid $Kind command did not spend exactly one $spent use (and nothing else)."
    }
}

function Assert-KmcTacticianCombatRefused($C, [string]$Kind, [string]$Caster, [string]$Foe, [string]$PickKey) {
    $type = Assert-KmcTacticianCombatShape $C $Kind $Caster $Foe $PickKey
    if (!(Get-KmcTacticianCombatBlocked $C.nativeBefore $type)) { throw "The native state before the $Kind command left its $type action free, so a refusal is not the action economy's." }
    # TickCommandTurnBased also force-finishes a command whose caster cannot act or is nauseated, or one on the approach path; a refusal
    # is attributed to the action cooldown only when none of those held.
    if (!$C.nativeBefore.stateCanAct -or $C.nativeBefore.nauseated -or !$C.enoughClose) {
        throw "The refused $Kind command could also have been refused natively for its caster's state (cannot act, nauseated) or its approach (not close enough)."
    }
    # UnitCommand.ForceFinish (2.1.7b) marks the refused command acted; no act event is the sign that it never ran.
    if ($C.acted -isnot [bool] -or !$C.acted -or [string]$C.result -cne 'Success' -or $C.acts.Count -ne 0) {
        throw "The $Kind command was not finished by the native turn-based refusal (ForceFinish: acted, Success, no act event)."
    }
    foreach ($field in @('standard','move','swift')) {
        if (!(Test-KmcTacticianCombatSame (Get-KmcTacticianCombatNumber $C.nativeAfter.$field "$field after") (Get-KmcTacticianCombatNumber $C.nativeBefore.$field "$field before"))) {
            throw "The refused $Kind command changed the native $field cooldown."
        }
    }
    foreach ($field in @('tactician','tacticianMax','challenge','challengeMax','marks')) {
        if ((Get-KmcTacticianInt $C.poolsAfter.$field "$field after") -ne (Get-KmcTacticianInt $C.poolsBefore.$field "$field before")) { throw "The refused $Kind command changed $field." }
    }
    if ([string]$C.poolsAfter.mark -cne [string]$C.poolsBefore.mark -or (Get-KmcTacticianSources $C.everyAfter) -cne (Get-KmcTacticianSources $C.everyBefore)) {
        throw "The refused $Kind command changed a mark or a share."
    }
}

function Assert-KmcCavalierTacticianCombatEvidence($Request, $Cold, [switch]$PassThru) {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) {
        try { $null = & $Body; $passed.Add($Name) }
        catch { $failures.Add($Name + ': ' + $_.Exception.Message) }
    }
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    $t = $f.tactician
    $a = $null; $b = $null; $foe = $null; $key = $null; $pick = $null
    try { $a = [string]$t.hire0[0].id; $b = [string]$t.hire1[0].id; $foe = [string]$t.foe.id } catch { }
    try { $pick = ([string]$t.hire0[0].picks[0]).Split(':')[1]; $key = Get-KmcTacticianNativeKey $pick } catch { }
    function Get-Ids { if ([string]::IsNullOrEmpty($a) -or [string]::IsNullOrEmpty($b) -or [string]::IsNullOrEmpty($foe) -or [string]::IsNullOrEmpty($key)) { throw 'A hire, the foe or the pick is unreadable.' } }
    function Get-KmcTurnCommand($Record, [int]$Index, [int]$Count) {
        if ($Record.commands -isnot [array] -or $Record.commands.Count -ne $Count) { throw "The turn does not hold exactly $Count command(s)." }
        return $Record.commands[$Index]
    }

    Step 'scenario' { if ($Request.scenario -cne 'cavalier-tactician-combat') { throw 'Not the Tactician combat scenario.' } }
    Step 'identity' {
        if ($Request.runId -cnotin @('cav03-tactician-combat-01','cav03-tactician-combat-02') -or $f.runId -cne $Request.runId -or $f.candidate -cne $Request.commit -or
            $f.dll -cne $Request.dllSha256 -or $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
            $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
            $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Source, candidate or actor differs.' }
        Get-Ids
        $ids = @($f.rider,$f.horse,$f.control,$a,$b,$foe)
        if (@($ids | Select-Object -Unique).Count -ne 6 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Six distinct native identities required.' }
        if (!(Test-KmcTacticianV2 $t) -or (Get-KmcTacticianInt $t.combatVersion 'combat version') -ne 2 -or (Get-KmcTacticianInt $f.stage 'stage') -ne 13) { throw 'Not a record version 2, combat version 2 receipt finished through step 13.' }
        if (@($f.levels).Count -ne 0) { throw 'The foundation owner was levelled.' }
    }
    Step 'control identity' {
        if ($f.controlBefore.feature -isnot [bool] -or $f.controlBefore.feature) { throw 'The control holds Challenge.' }
        foreach ($control in @($f.controlIdentityBefore,$f.controlIdentityAfter)) {
            if ($control.id -cne $f.control -or $control.hasPet -isnot [bool] -or $control.hasPet -or (Get-KmcTacticianInt $control.cavalierLevel 'control Cavalier level') -ne 0) { throw 'Ordinary control identity is incomplete.' }
        }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'Full ordinary control identity changed.' }
    }
    Step 'cleanup' {
        $c = $f.cleanup
        if ($c.errors -isnot [array] -or $c.errors.Count -ne 0) { throw 'Fixture cleanup faulted.' }
        foreach ($field in @('targetRemoved','groupRemoved','factionRemoved','memoryRemoved','brainReleased','sleeplessReleased','aiRestored','pairAiRestored','pauseRestored')) {
            if ($c.$field -isnot [bool] -or !$c.$field) { throw "Cleanup did not record $field." }
        }
    }
    Step 'restored' {
        foreach ($field in @('modeRestored','autoEndRestored','autoLevelRestored','withdrawnExact')) { if ($t.$field -isnot [bool] -or !$t.$field) { throw "$field is not true." } }
        if ($t.mode.temporary -isnot [bool] -or !$t.mode.temporary) { throw 'The run did not ask for turn-based mode.' }
    }
    Step 'older checkpoint' {
        $o = $t.olderCheckpoint
        if ($o.id -cne $f.rider -or (Get-KmcTacticianInt $o.cavalier 'older Cavalier level') -ne 1 -or $o.tactician -isnot [bool] -or $o.tactician -or
            $o.picks -isnot [array] -or $o.picks.Count -ne 0) { throw 'The pre-Sprint-03 owner received a retroactive Tactician.' }
    }
    Step 'hires' {
        Get-Ids
        if ($t.hire0 -isnot [array] -or $t.hire0.Count -ne 9 -or $t.hire1 -isnot [array] -or $t.hire1.Count -ne 1) { throw 'A is not levelled 1 to 9 and B not hired at 1.' }
        for ($i = 0; $i -lt 9; $i++) {
            $r = $t.hire0[$i]; $level = $i + 1
            if ([string]$r.id -cne $a -or (Get-KmcTacticianInt $r.cavalier 'A level') -ne $level -or $r.greater -isnot [bool] -or $r.greater -ne ($level -ge 9) -or
                (Get-KmcTacticianInt $r.poolMax 'A pool maximum') -ne 1 + [Math]::Floor($level / 5)) { throw "A's level $level record is not Cavalier $level with its native Tactician maximum." }
        }
        $top = $t.hire0[8]
        if (@($top.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):hidden" }).Count -ne 1 -or
            @($top.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianSwiftParent):shown" }).Count -ne 1) { throw 'A at 9 does not show the swift form alone.' }
        $low = $t.hire1[0]
        if ([string]$low.id -cne $b -or (Get-KmcTacticianInt $low.cavalier 'B level') -ne 1 -or $low.greater -isnot [bool] -or $low.greater -or
            @($low.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -ne 1 -or
            @($low.visible | Where-Object { ([string]$_).StartsWith($script:KmcTacticianSwiftParent) }).Count -ne 0) { throw 'B is not an L1 Cavalier showing the standard form alone.' }
        if (@($top.picks | Where-Object { [string]$_ -ceq "1:$pick" }).Count -ne 1 -or [string]$low.picks[0] -cne "1:$pick" -or @($low.picks).Count -ne 1 -or
            (Get-KmcTacticianFeatGuid ([string]$t.feat)) -cne $pick) { throw 'A and B do not share the same level-1 pick, or the recorded feat differs.' }
    }
    Step 'rests' {
        Get-Ids
        if ($t.rests -isnot [array] -or $t.rests.Count -ne 2 -or [string]$t.rests[0].id -cne $a -or [string]$t.rests[1].id -cne $b) { throw 'Not one rest each for A then B.' }
        foreach ($pair in @(@($t.rests[0], 9), @($t.rests[1], 1))) {
            $r = $pair[0]; $level = $pair[1]
            if ((Get-KmcTacticianInt $r.after.tacticianMax 'Tactician maximum') -ne 1 + [Math]::Floor($level / 5) -or
                (Get-KmcTacticianInt $r.after.challengeMax 'Challenge maximum') -ne 1 + [Math]::Floor(($level - 1) / 3) -or
                (Get-KmcTacticianInt $r.after.tactician 'Tactician after rest') -ne [long]$r.after.tacticianMax -or
                (Get-KmcTacticianInt $r.after.challenge 'Challenge after rest') -ne [long]$r.after.challengeMax -or
                (Get-KmcTacticianInt $r.before.tactician 'Tactician before rest') -gt [long]$r.after.tactician -or
                (Get-KmcTacticianInt $r.before.challenge 'Challenge before rest') -gt [long]$r.after.challenge -or
                $null -ne $r.after.mark -or [string]$r.after.id -cne [string]$r.id) { throw "The rest of $($r.id) did not fill both native pools at level $level." }
        }
    }
    Step 'foe' {
        Get-Ids
        if ($t.foe.hostile -isnot [bool] -or !$t.foe.hostile -or $t.foe.noLoot -isnot [bool] -or !$t.foe.noLoot -or $t.foe.noXp -isnot [bool] -or !$t.foe.noXp -or
            (Get-KmcTacticianCombatNumber $t.foe.distanceA 'distance to A') -gt $script:KmcTacticianLongRangeMeters) { throw 'The foe is not a hostile, lootless, rewardless target within Long range of A.' }
    }
    Step 'turns' {
        Get-Ids
        foreach ($pair in @(@($t.shareFirst,$a,2), @($t.challengeFirst,$a,2), @($t.standardForm,$b,1))) {
            $r = $pair[0]
            if ([string]$r.actor -cne $pair[1] -or $r.turn.turnBased -isnot [bool] -or !$r.turn.turnBased -or [string]$r.turn.unit -cne $pair[1]) { throw "A turn record is not $($pair[1])'s turn-based turn." }
            foreach ($c in @($r.commands)) {
                if ((Get-KmcTacticianInt $c.turnBefore.token 'turn') -ne (Get-KmcTacticianInt $r.turn.token 'turn')) { throw 'A command ran outside its recorded turn.' }
            }
            $null = Get-KmcTurnCommand $r 0 $pair[2]
        }
        if ((Get-KmcTacticianInt $t.shareFirst.turn.token 'turn') -eq (Get-KmcTacticianInt $t.challengeFirst.turn.token 'turn') -or
            (Get-KmcTacticianInt $t.challengeFirst.turn.round 'round') -le (Get-KmcTacticianInt $t.shareFirst.turn.round 'round') -or
            (Get-KmcTacticianInt $t.standardForm.turn.round 'round') -lt (Get-KmcTacticianInt $t.challengeFirst.turn.round 'round')) { throw "A's two turns are not two rounds in order, or B's turn is earlier." }
        if ($t.endedTurns -isnot [array] -or @($t.endedTurns | Where-Object { [string]$_.unit -ceq $foe }).Count -ne 0) { throw 'The run ended a turn of the foe.' }
    }
    Step 'lease plan' {
        # The hires stay under the target service's AI lease: each command was its declared step, pending at least one frame, and settled.
        foreach ($name in @('shareFirst','challengeFirst','standardForm')) {
            foreach ($c in @($t.$name.commands)) {
                if ([string]$c.planned -cne "$name.$($c.kind)" -or $c.settled -isnot [bool] -or !$c.settled -or (Get-KmcTacticianInt $c.pendingFrames 'pending frames') -lt 1) {
                    throw "The $name $($c.kind) command is not its planned lease step, pending and then settled."
                }
            }
        }
    }
    Step 'AI flags' {
        Get-Ids
        if ($t.aiFlags -isnot [array] -or $t.aiFlags.Count -ne 5 -or @($t.aiFlags | ForEach-Object { [string]$_.id } | Select-Object -Unique).Count -ne 5 -or
            @($a,$b,[string]$f.control | Where-Object { @($t.aiFlags | ForEach-Object { [string]$_.id }) -cnotcontains $_ }).Count -ne 0) { throw 'Not one AI flag record for each hire, its Horse and the main character.' }
        # The same five units as the snapshot before combat, in its order (A, its Horse, B, its Horse, the main character), each by ID.
        $expected = @($t.beforeCombat | ForEach-Object { [string]$_.id } | Where-Object { $_ -cne [string]$f.rider -and $_ -cne [string]$f.horse })
        if ($expected.Count -ne 5 -or $expected[0] -cne $a -or $expected[2] -cne $b -or $expected[4] -cne [string]$f.control -or
            (@($t.aiFlags | ForEach-Object { [string]$_.id }) -join '|') -cne ($expected -join '|')) { throw 'The AI flag records are not the two hires, their own Horses and the main character.' }
        foreach ($row in $t.aiFlags) { if ($row.original -isnot [bool] -or $row.final -isnot [bool] -or $row.original -ne $row.final) { throw "The original AI flag of $($row.id) was not returned." } }
    }
    Step 'control out of range' {
        Get-Ids
        # The main character is the unchanged control: natively outside both casters' 30-foot range at placement and at every command.
        if ($t.control -isnot [array] -or $t.control.Count -ne 2 -or [string]$t.control[0].caster -cne $a -or [string]$t.control[1].caster -cne $b) { throw 'The control range is not recorded for both casters.' }
        $rows = @($t.control | ForEach-Object { $_.row })
        foreach ($name in @('shareFirst','challengeFirst','standardForm')) {
            foreach ($c in @($t.$name.commands)) { $rows += @(Get-KmcTacticianUnit $c.range ([string]$f.control)); $worlds = @($c.everyBefore) + @($c.everyAfter)
                if (@($worlds | Where-Object { [string]$_.id -ceq [string]$f.control }).Count -ne 0) { throw 'The main character held a share.' } }
        }
        foreach ($row in $rows) {
            if ([string]$row.id -cne [string]$f.control -or $row.inRange -isnot [bool] -or $row.inRange -or [string]$row.refusal -cne 'OutOfRange') { throw 'The main character was within a caster''s range.' }
        }
        if (@(@($t.everyAfterCommands) + @($t.everyFinal) | Where-Object { [string]$_.id -ceq [string]$f.control }).Count -ne 0) { throw 'The main character held a share after the commands.' }
        $facts = @($t.beforeCombat,$t.afterCommands,$t.final | ForEach-Object { (@((Get-KmcTacticianUnit $_ ([string]$f.control)).featFacts) | Sort-Object) -join ',' } | Select-Object -Unique)
        if ($facts.Count -ne 1) { throw 'The main character''s teamwork facts changed.' }
    }
    Step 'share first: swift share' {
 Get-Ids; Assert-KmcTacticianCombatPaid (Get-KmcTurnCommand $t.shareFirst 0 2) 'swift' $a $foe $key }
    Step 'share first: Challenge refused' {
        Get-Ids
        $c = Get-KmcTurnCommand $t.shareFirst 1 2
        Assert-KmcTacticianCombatRefused $c 'challenge' $a $foe $key
        if ($null -ne $c.poolsAfter.mark) { throw 'A holds a mark after the refused Challenge.' }
    }
    Step 'challenge first: Challenge' {
        Get-Ids
        $c = Get-KmcTurnCommand $t.challengeFirst 0 2
        Assert-KmcTacticianCombatPaid $c 'challenge' $a $foe $key
        if ($null -ne $c.poolsBefore.mark -or [string]$c.poolsAfter.mark -cne $foe) { throw 'The paid Challenge did not mark the foe from no mark.' }
    }
    Step 'challenge first: swift share refused' { Get-Ids; Assert-KmcTacticianCombatRefused (Get-KmcTurnCommand $t.challengeFirst 1 2) 'swift' $a $foe $key }
    Step 'standard form' { Get-Ids; Assert-KmcTacticianCombatPaid (Get-KmcTurnCommand $t.standardForm 0 1) 'standard' $b $foe $key }
    Step 'continuity' {
        Get-Ids
        # Within each turn the second command starts from the first's native state and pools; across turns no use returns and
        # the new turn starts with the swift action free (TurnController.Prepare clears the cooldowns natively).
        foreach ($r in @($t.shareFirst,$t.challengeFirst)) {
            $one = Get-KmcTurnCommand $r 0 2; $two = Get-KmcTurnCommand $r 1 2
            foreach ($field in @('standard','move','swift')) {
                if (!(Test-KmcTacticianCombatSame (Get-KmcTacticianCombatNumber $two.nativeBefore.$field $field) (Get-KmcTacticianCombatNumber $one.nativeAfter.$field $field))) { throw "The $field cooldown changed between two commands of one turn." }
            }
            foreach ($field in @('tactician','challenge')) { if ([long]$two.poolsBefore.$field -ne [long]$one.poolsAfter.$field) { throw "The $field pool changed between two commands of one turn." } }
        }
        $last = Get-KmcTurnCommand $t.shareFirst 1 2; $next = Get-KmcTurnCommand $t.challengeFirst 0 2; $end = Get-KmcTurnCommand $t.challengeFirst 1 2; $std = Get-KmcTurnCommand $t.standardForm 0 1
        if ([long]$next.poolsBefore.tactician -ne [long]$last.poolsAfter.tactician -or [long]$next.poolsBefore.challenge -ne [long]$last.poolsAfter.challenge) { throw "A's pools changed between its turns." }
        $first = Get-KmcTurnCommand $t.shareFirst 0 2
        foreach ($field in @('tactician','challenge')) {
            if ([long]$first.poolsBefore.$field -ne [long]$t.rests[0].after.$field -or [long]$t.afterCombat.poolsA.$field -ne [long]$end.poolsAfter.$field -or
                [long]$std.poolsBefore.$field -ne [long]$t.rests[1].after.$field -or [long]$t.afterCombat.poolsB.$field -ne [long]$std.poolsAfter.$field) { throw "A $field use was spent outside a command or returned afterwards." }
        }
    }
    Step 'recipients' {
        Get-Ids
        foreach ($pair in @(@((Get-KmcTurnCommand $t.shareFirst 0 2), $a), @((Get-KmcTurnCommand $t.standardForm 0 1), $b))) {
            $c = $pair[0]; $caster = $pair[1]
            Assert-KmcTacticianRefusals $c.range $caster
            $derived = Get-KmcTacticianDerived $c.range
            if ((Get-KmcTacticianShareSet $c.everyBefore $caster).Count -ne 0) { throw "$caster already had a share before its cast." }
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $c.everyAfter $caster) $derived)) { throw "The recipients of $caster's cast differ from the native range derivation." }
            foreach ($u in @($c.everyAfter)) { foreach ($s in @($u.shares | Where-Object { [string]$_.caster -ceq $caster })) { if ([string]$s.feat -cne $pick) { throw "A share of $caster is not the pick." } } }
        }
    }
    Step 'after combat' {
        Get-Ids
        $x = $t.afterCombat
        if ($x.inCombat -isnot [bool] -or $x.inCombat -or (Get-KmcTacticianInt $x.marks 'marks') -ne 0 -or $null -ne $x.markOfA) { throw 'Combat or a mark outlived the foe.' }
        if ((ConvertTo-Json -InputObject $t.rewardsBefore -Depth 10 -Compress) -cne (ConvertTo-Json -InputObject $t.rewardsAfter -Depth 10 -Compress)) { throw 'The disposable combat changed experience, money or inventory.' }
    }

    if ($failures.Count -ne 0) { throw ('Tactician combat evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,$passed.ToArray() }
}
