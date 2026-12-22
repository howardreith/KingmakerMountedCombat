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
}
