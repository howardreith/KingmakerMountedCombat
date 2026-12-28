# Offline attack-order cases for Test-CavalierPlan. Exercise the patched die on genuine rules first,
# then challenge the reader with otherwise plausible substitutions in those synthetic records.
& {
    function World([string]$Name, [string]$Fault = '') {
        $sample = ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc "cav08-plan-$Name-01" $Fault)
        $run = $sample.game.cavalierIsolatedCold.combatFixture.plan
        $run | Add-Member -NotePropertyName plan -NotePropertyValue (ConvertFrom-Json -InputObject $sample.request.cavalierPlan.text)
        return [pscustomobject]@{ Sample = $sample; Run = $run }
    }
    function ReadWorld($World) {
        $sample = $World.Sample
        Assert-KmcCavalierPlanEvidence $sample.request $sample.game.cavalierIsolatedCold
        Assert-KmcPlanFinalControls $sample.game $sample.request
    }
    function RefuseOrder($World, [string]$Step, [string]$Label, [scriptblock]$Change, [string]$Expected, [switch]$Full) {
        # An independent copy for each edit. Nothing is written into a native receipt.
        $copy = ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $World.Sample -Depth 40 -Compress)
        $run = $copy.game.cavalierIsolatedCold.combatFixture.plan
        $row = Get-KmcPlanRow $run $Step
        $want = @($run.plan.steps | Where-Object id -ceq $Step)[0]
        $events = @($run.events | Where-Object step -ceq $Step)
        $null = & $Change $run $row $events
        # The reader itself says from the declared writer whether the mount charges too; a direct call below it needs the same answer.
        if (!$Full) { $run | Add-Member -NotePropertyName mountCharges -NotePropertyValue ($script:KmcPlanPlainMounts -cnotcontains [string]$copy.request.commit) }
        $why = Reason {
            if ($Full) { Assert-KmcCavalierPlanEvidence $copy.request $copy.game.cavalierIsolatedCold }
            elseif ($want.do -ceq 'charge') { Get-KmcPlanStrike $run $Step -Several }
            elseif ((Get-KmcPlanField $want 'opportunity')) { Get-KmcPlanStrike $run $Step -By $want.actor -Charge $false -Opportunity }
            else { Assert-KmcPlanAttackOwnership $run $row $want }
        }
        Check ($why -clike "*$Expected*") "OFFLINE $Step refuses $Label ($why)"
    }

    foreach ($timing in 'before','after') {
        foreach ($foe in 'other','same') {
            $flame = World 'flame-l5' "reaction-$timing-$foe"
            $run = $flame.Run
            $why = Reason { ReadWorld $flame }
            $row = Get-KmcPlanRow $run 'strike-e'
            $reaction = @(Get-KmcPlanEvents $run 'strike-e' 'attack' @{ opportunity = $true; by = 'rider' })
            $order = @(Get-KmcPlanEvents $run 'strike-e' 'attack' @{ opportunity = $false; by = 'rider' })
            $forced = @(Get-KmcPlanEvents $run 'strike-e' 'die' @{ roll = 'attack'; by = 'rider' } | Where-Object { $_.PSObject.Properties['forced'] })
            Check (!$why -and !$flame.Sample.reports.Count -and $reaction.Count -eq 1 -and $order.Count -eq 1 -and $forced.Count -eq 1 -and
                $reaction[0].to -ceq $(if ($foe -ceq 'same') { 't-e' } else { 't-d' }) -and $reaction[0].n -lt $forced[0].n -and
                ($reaction[0].n -le $row.result.issued) -eq ($timing -ceq 'before') -and $forced[0].rule -eq $order[0].roll -and
                $forced[0].value -eq 16 -and $order[0].order -eq $row.result.order -and $row.result.attacks -eq 1) "OFFLINE Flame reaction $timing readiness, $foe target, declared 16 retained and pending-blow intact $why"
        }
    }

    # Last world above has a reaction against the exact same target during the order.
    RefuseOrder $flame 'strike-e' 'a reaction alone, despite an acted step' {
        param($run,$row,$events)
        $own = @($events.Where({ $_.k -ceq 'attack' -and !$_.opportunity }))[0]
        $own.opportunity = $true
    } 'orders: Step strike-e holds no attack of its actor' -Full
    RefuseOrder $flame 'strike-e' 'the same natural number on the requested swing while the reaction spent its die' {
        param($run,$row,$events)
        $dice = @($events.Where({ $_.k -ceq 'die' -and $_.roll -ceq 'attack' }))
        $dice[0].value = $dice[1].value
        $events.Where({ $_.k -ceq 'roll' -and $_.id -eq $dice[0].rule })[0].d20 = $dice[0].value
        $dice[0] | Add-Member -NotePropertyName forced -NotePropertyValue $dice[1].forced
        $run.forced[$dice[1].forced - 1].used[0] = $dice[0].n
        $dice[1].PSObject.Properties.Remove('forced')
    } 'owner of the declared attack die is not swing 0' -Full
    RefuseOrder $flame 'strike-e' 'a moved readiness boundary' {
        param($run,$row,$events)
        $row.result.issued = $events.Where({ $_.k -ceq 'die' -and $_.PSObject.Properties['forced'] })[0].n
    } 'forced a die before the order was issued'
    RefuseOrder $flame 'strike-e' 'the wrong actor' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'die' -and $_.PSObject.Properties['forced'] })[0].by = 'main'
    } 'does not match its declaration'
    RefuseOrder $flame 'strike-e' 'the other foe' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'attack' -and !$_.opportunity })[0].to = 't-d'
    } 'lacks the declared attack'
    RefuseOrder $flame 'strike-e' 'the reaction command credited as the order' {
        param($run,$row,$events)
        $row.result.order = $events.Where({ $_.k -ceq 'attack' -and $_.opportunity })[0].order
    } 'lacks the declared attack'
    RefuseOrder $flame 'pending-blow' 'a different roll of 16' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'die' -and $_.roll -ceq 'attack' })[0].rule = $run.events.Where({ $_.step -ceq 'strike-e' -and $_.k -ceq 'attack' -and !$_.opportunity })[0].roll
    } 'owner of the declared attack die'
    RefuseOrder $flame 'pending-blow' 'a natural roll in place of the declared reaction die' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'die' -and $_.roll -ceq 'attack' })[0].PSObject.Properties.Remove('forced')
    } 'lacks the declared attack die'
    RefuseOrder $flame 'pending-blow' 'a non-reaction command' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $row.result.order })[0].type = 'UnitAttack'
    } 'lacks the declared attack'
    RefuseOrder $flame 'kill-d' 'a different calculation with the same 8' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'die' -and $_.roll -ceq 'damage' })[0].rule = $run.events.Where({ $_.step -ceq 'kill-a' -and $_.k -ceq 'calc' })[0].id
    } 'owner of the declared damage die'
    $opportunity = World 'orders-gendarme'
    RefuseOrder $opportunity 'crit-own' 'an opportunity confirmation tied to another roll' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'die' -and $_.roll -ceq 'confirm' })[0].rule = $run.events.Where({ $_.step -ceq 'crit-both' -and $_.k -ceq 'attack' -and $_.by -ceq 'second' })[0].roll
    } 'owner of the declared confirm die'
    $pounce = World 'charge-tb'
    $why = Reason { ReadWorld $pounce }
    Check (!$why) "OFFLINE Pounce owns all three swings and the first swing's confirmation $why"
    RefuseOrder $pounce 'charge-pounce' 'the two equal 18s exchanged between swings' {
        param($run,$row,$events)
        $dice = @($events.Where({ $_.k -ceq 'die' -and $_.roll -ceq 'attack' }))
        $dice[1].rule,$dice[2].rule = $dice[2].rule,$dice[1].rule
    } 'owner of the declared attack die is not swing 1'
    RefuseOrder $pounce 'charge-pounce' 'the two equal 18s exchanged in the declaration' {
        param($run,$row,$events)
        $used = $run.forced.Where({ $_.step -ceq 'charge-pounce' -and $_.roll -ceq 'attack' })[0].used
        $used[1],$used[2] = $used[2],$used[1]
    } 'out of declaration order'
    RefuseOrder $pounce 'charge-pounce' 'the confirmation on a later swing' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'die' -and $_.roll -ceq 'confirm' })[0].rule = $events.Where({ $_.k -ceq 'attack' -and $_.number -eq 1 })[0].roll
    } 'owner of the declared confirm die'
    RefuseOrder $pounce 'charge-pounce' 'an attack of the rider beside his charge''s own order' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'attack' -and $_.by -ceq 'riderMount' })[0].by = 'rider'
    } 'beside his charge''s own order'
    RefuseOrder $pounce 'charge-pounce' 'a second attack of the rider that only calls itself a reaction' {
        param($run,$row,$events)
        $second = $events.Where({ $_.k -ceq 'attack' -and $_.by -ceq 'riderMount' })[0]
        $second.by = 'rider'; $second.opportunity = $true
    } 'beside his charge''s own order'
    foreach ($wrong in 'unit','to') {
        RefuseOrder $pounce 'charge-pounce' "a second attack of the rider under a reaction with another $wrong" {
            param($run,$row,$events)
            $second = $events.Where({ $_.k -ceq 'attack' -and $_.by -ceq 'riderMount' })[0]; $second.by = 'rider'; $second.opportunity = $true
            $act = $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $second.order })[0]
            $act.type = 'UnitAttackOfOpportunity'; $act.unit = 'rider'; $act.$wrong = 'main'
        } 'beside his charge''s own order'
    }
    RefuseOrder $pounce 'charge-pounce' 'two attacks of the rider under one reaction' {
        param($run,$row,$events)
        $second = $events.Where({ $_.k -ceq 'attack' -and $_.by -ceq 'riderMount' })[0]; $second.by = 'rider'; $second.opportunity = $true
        $act = $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $second.order })[0]; $act.type = 'UnitAttackOfOpportunity'; $act.unit = 'rider'
        # In the place of another record of the step: the reader takes the step's events by their places.
        $place = [array]::IndexOf(@($run.events), $events.Where({ $_.k -cnotin 'attack','roll','deal','calc','die','command' })[0])
        $third = ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $second -Compress -Depth 9); $third.id = 987654; $third.n = $run.events[$place].n; $run.events[$place] = $third
    } 'two attacks of rider on one reaction'
    RefuseOrder $pounce 'charge-guarded' 'a full attack after Pounce was taken away again' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'attack' -and $_.by -ceq 'rider' })[0].count = 3
    } 'who has no Pounce'
    RefuseOrder $pounce 'charge-pounce' 'a stock attack in place of the paired charge' {
        param($run,$row,$events)
        foreach ($cmd in $events.Where({ $_.k -ceq 'command' -and $_.command -eq $row.result.order })) { $cmd.type = 'UnitAttack' }
    } 'lacks the declared attack'

    $terrain = World 'flame-pair'
    RefuseOrder $terrain 'charge-terrain' 'a missing mounted Charge identity' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $row.result.command })[0].PSObject.Properties.Remove('ability')
    } 'lacks its charge shell' -Full
    RefuseOrder $terrain 'charge-terrain' 'the stock Charge shell with a paired command' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $row.result.command })[0].ability = 'ChargeAbility:c78506dd0e14f7c45a599990e4e65038'
    } 'lacks its charge shell' -Full
    $blaze = World 'flame-blaze'
    $why = Reason { ReadWorld $blaze }
    foreach ($foot in 'charge-foot','charge-blazing') {
        $row = Get-KmcPlanRow $blaze.Run $foot
        $act = @(Get-KmcPlanEvents $blaze.Run $foot 'command' @{ phase = 'act'; command = $row.result.order })
        Check (!$why -and $act.Count -eq 1 -and $act[0].type -ceq 'UnitAttack' -and $act[0].shell -eq $row.result.command) "OFFLINE $foot binds the stock child and shell $why"
        RefuseOrder $blaze $foot 'a different stock charge child' {
            param($run,$row,$events)
            $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $row.result.order })[0].shell = $row.result.order
        } 'lacks the attack issued by its charge shell'
        RefuseOrder $blaze $foot 'a mounted attack command on foot' {
            param($run,$row,$events)
            $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $row.result.order })[0].type = 'MountedPairAttackCommand'
        } 'lacks the declared attack'
    }
    RefuseOrder $blaze 'neutral-foot' 'a mounted command in a stock ordinary attack' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $row.result.order })[0].type = 'MountedPairAttackCommand'
    } 'lacks the declared attack'
    foreach ($fault in 'stock-replaced','stock-context') {
        $wrong = World 'flame-blaze' $fault
        foreach ($foot in 'charge-foot','charge-blazing') {
            $row = Get-KmcPlanRow $wrong.Run $foot
            $dice = @(Get-KmcPlanEvents $wrong.Run $foot 'die' @{ roll = 'attack' })
            Check ($row.result.attacks -eq 0 -and $dice.Count -eq 1 -and !$dice[0].PSObject.Properties['forced']) "OFFLINE $foot leaves $fault natural and credits no attack"
        }
    }

    $glory = World 'glory-pair'
    $why = Reason { ReadWorld $glory }
    $ask = @(Get-KmcPlanEvents $glory.Run 'crit-ally' 'request' @{ unit = 'owner' })[0]
    $answer = @(Get-KmcPlanEvents $glory.Run 'crit-ally' 'attack' @{ by = 'owner'; opportunity = $true })[0]
    Check (!$why -and $ask.accepted -and $ask.command -eq $answer.order -and $ask.answer -eq $answer.roll) "OFFLINE Glory Pair binds one accepted native request to its answer $why"
    foreach ($fault in 'request-suppressed','request-replaced') {
        $wrong = World 'glory-pair' $fault
        $ask = @(Get-KmcPlanEvents $wrong.Run 'crit-ally' 'request' @{ unit = 'owner' })[0]
        $answers = @(Get-KmcPlanEvents $wrong.Run 'crit-ally' 'attack' @{ by = 'owner'; opportunity = $true })
        $dice = @(Get-KmcPlanEvents $wrong.Run 'crit-ally' 'die' @{ by = 'owner'; roll = 'attack' })
        Check ($ask.accepted -eq ($fault -ceq 'request-replaced') -and $answers.Count -eq 1 -and $answers[0].to -ceq $ask.to -and
            $answers[0].order -ne (Get-KmcPlanField $ask 'command') -and $dice.Count -eq 2 -and $dice[0].forced -and
            $dice[1].rule -eq $answers[0].roll -and !$dice[1].PSObject.Properties['forced']) "OFFLINE Glory Pair $fault leaves the same ally's incidental reaction to the same foe natural"
    }
    foreach ($field in 'accepted','command','answer') {
        RefuseOrder $glory 'crit-ally' "a native request with the wrong $field" {
            param($run,$row,$events)
            $ask = $events.Where({ $_.k -ceq 'request' -and $_.unit -ceq 'owner' })[0]
            $ask.$field = if ($field -ceq 'accepted') { $false } else { $row.result.order }
        } 'lacks the command and roll of its accepted native request'
    }
    RefuseOrder $glory 'crit-ally' 'a natural reaction on the same foe with no issued request' {
        param($run,$row,$events)
        $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' -and $_.unit -ceq 'owner' })[0].PSObject.Properties.Remove('request')
    } 'lacks a native request'
    RefuseOrder $glory 'crit-ally' 'a source-less reaction reclassified as an answer by the mod' {
        param($run,$row,$events)
        $act = $events.Where({ $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' -and $_.unit -ceq 'owner' })[0]
        $act.PSObject.Properties.Remove('request')
        $act.cause = $events.Where({ $_.k -ceq 'request' -and $_.unit -ceq 'owner' })[0].roll
    } 'changed the cause of its opportunity'
}
