param($Run)

# The rider of each charge has both an AddPet and a separate mount order.
# Compare the native prerequisite on the actual descriptors, including a fighter with no pet.
function Assert-Companions($Row) {
    Assert-KmcPlanEqual $Row.choice '472091361cf118049a2b4339c4ea836a' 'mixed companion choice'
    Assert-KmcPlanEqual $Row.amount 1 'required companion facts'
    Assert-KmcPlanEqual $Row.fighter $false 'fighter accepted by companion filter'
    foreach ($key in 'rider','second') {
        $owner = $Row.$key
        $pet = $owner.pet
        $sword = $key -ceq 'rider'
        $horse = $Run.units.($key + 'Mount').id
        Assert-KmcPlanEqual $owner.id $Run.units.$key.id "$key owner"
        Assert-KmcPlanEqual $owner.rank $(if ($sword) { 3 } else { 1 }) "$key rank"
        Assert-KmcPlanEqual $owner.source $(if ($sword) { 'b9cfcda10883b8e6a33f85f7ba829127' } else { '7db7c50677e39f09feef56f3831fc723' }) "$key AddPet source"
        Assert-KmcPlanEqual $owner.ownedPets 1 "$key owned pets"
        Assert-KmcPlanEqual $owner.addPetFacts 1 "$key pet grants"
        Assert-KmcPlanEqual $owner.listings 1 "$key listings in the mixed companion filter"
        Assert-KmcPlanEqual $owner.admitted $true "$key companion filter"
        Assert-KmcPlanEqual $owner.spawned $horse "$key spawned Horse"
        Assert-KmcPlanEqual $pet.id $horse "$key Horse"
        Assert-KmcPlanEqual $pet.master $owner.id "$key Horse master"
        Assert-KmcPlanEqual $pet.blueprint '4016c7db400ab721ff125aef9e65e202' "$key Horse blueprint"
        Assert-KmcPlanEqual $pet.characterLevel $(if ($sword) { 3 } else { 2 }) "$key Horse level"
        Assert-KmcPlanEqual $pet.classLevel $pet.characterLevel "$key animal class"
        Assert-KmcPlanEqual $pet.canLevelUp $false "$key unsettled pet level"
    }
}

function Read-Charge([string]$Kind, [string]$Actor) {
    $step = "charge-$Kind"
    $mount = $Actor + 'Mount'
    $sword = $Actor -ceq 'rider'
    $s = Get-KmcPlanStrike $Run $step -By $Actor -To "t-$Kind"
    $path = $s.roll.chargePath
    $root = 'ChargeBuff:f36da144a379d534cad8e21667079066'
    Assert-KmcPlanEqual $s.step.result.admissions 1 "$step admissions"
    Assert-KmcPlanEqual $s.roll.hit $true "$step hit"
    Assert-KmcPlanEqual $path.surface 'native-cotw-1.14.4c-2.1' "$step augmented graph"
    Assert-KmcPlanEqual $path.root 'f36da144a379d534cad8e21667079066' "$step charge root"
    Assert-KmcPlanEqual $path.active $true "$step active root"
    Assert-KmcPlanEqual $path.owner $Run.units.$Actor.id "$step root owner"
    if ($path.children -isnot [array] -or $path.children.Count -ne 3 -or
        ($path.children -join ',') -cne '6683a35444eb42ddbd21f87c3441a50a,b0439659723f4a8da680965c78a8fbf5,61aff33f69d84391b49782fb976cf870') { throw "$step augmented actions" }
    Assert-KmcPlanEqual $path.armor $(if ($sword) { 0 } else { -2 }) "$step stock armor"
    if ($path.stockSources -isnot [array] -or $path.stockSources.Count -ne 1) { throw "$step stock source count" }
    Assert-KmcPlanEqual $path.stockSources[0] 2 "$step buff contribution"
    Assert-KmcPlanModifier $s.roll.modifiers 'ChargeBuff' 2 'None' $step
    $bonus = @($s.roll.sources | Where-Object { $_.s -clike 'CavalierChargeFeature:*' })
    Assert-KmcPlanEqual $bonus.Count ([int]$sword) "$step Cavalier attack sources"
    if ($sword) { Assert-KmcPlanEqual $bonus[0].v 2 "$step Cavalier attack bonus" }
    Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' 0 '' $step

    # The very same instance in the event, the roll and the subsequent cleanup.
    $on = @(Get-KmcPlanEvents $Run $step 'buff+' @{ unit=$Actor; buff=$root })
    $off = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $path.instance })
    if (!(Test-KmcPlanInteger $path.instance) -or $path.instance -le 0 -or $on.Count -ne 1 -or $off.Count -ne 1 -or
        $on[0].instance -ne $path.instance -or $off[0].unit -cne $Actor -or $off[0].buff -cne $root -or
        $on[0].n -ge $s.roll.n -or $off[0].n -le $s.roll.n -or $off[0].n -gt (Get-KmcPlanRow $Run "quiet-$Kind").done.events) { throw "$step charge buff lifetime" }

    Assert-KmcPlanCost $Run $step $Actor 0
    # The rider's two acts, and after them the mount's own one, which its own action pays.
    $all = @(Get-KmcPlanEvents $Run $step 'command' @{ phase='act' }); $acts = @($all | Where-Object { $_.unit -ceq $Actor }); $own = @($all | Where-Object { $_.unit -ceq $mount })
    if ($all.Count -ne 3 -or $own.Count -ne 1 -or $own[0].command -ne $s.step.result.alsoOrder -or $own[0].free -isnot [bool] -or $own[0].free) { throw "$step mount's payment" }
    if ($acts.Count -ne 2 -or $acts[0].command -ne $s.step.result.command -or $acts[1].command -ne $s.step.result.order -or
        $acts[0].free -isnot [bool] -or $acts[0].free -or $acts[1].free -isnot [bool] -or !$acts[1].free) { throw "$step payment ownership" }
    $at = $s.attack.standing
    $from = (Get-KmcPlanState $Run $step $mount -Before).at
    $distance = [Math]::Sqrt([Math]::Pow($from[0]-$at.$mount[0],2) + [Math]::Pow($from[2]-$at.$mount[1],2))
    if ($distance -le 3 -or $distance -gt $s.step.result.distance + 0.5 -or $at.$mount[2] -ne 0 -or
        ([Math]::Abs($at.$mount[0]-$at.$Actor[0]) + [Math]::Abs($at.$mount[1]-$at.$Actor[1])) -ge 1.5) { throw "$step mounted travel" }
    $s
}

Case 'Q12 the mixed companion choice accepts the Ranger and the Sword with their own Horses before and after combat and refuses the fighter' {
    $ranger = $Run.actors.second.ranger
    Assert-KmcPlanEqual $ranger.rider $Run.units.second.id 'Ranger identity'
    Assert-KmcPlanEqual $ranger.horse $Run.units.secondMount.id 'Ranger companion'
    Assert-KmcPlanEqual $ranger.master $ranger.rider 'Ranger master'
    Assert-KmcPlanEqual $ranger.class 'cda0615668a6df14eb36ba19ee881af6' 'Ranger class'
    foreach ($flag in 'ordinary','private','autoRestored','otherRewardsUnchanged','handsRestored') {
        Assert-KmcPlanEqual $ranger.$flag $true "Ranger $flag"
    }
    if ($ranger.levels -isnot [array] -or $ranger.levels.Count -ne 4) { throw 'Ranger level count' }
    for ($i=0; $i -lt 4; $i++) {
        $entry = $ranger.levels[$i]
        Assert-KmcPlanEqual $entry.class 'RangerClass' 'Ranger progression'
        Assert-KmcPlanEqual $entry.nextLevel ($i+1) 'Ranger level sequence'
        Assert-KmcPlanEqual $entry.mode $(if ($i) { 'LevelUp' } else { 'CharGen' }) 'Ranger build mode'
    }
    Assert-Companions $Run.actors.second.companions
    Assert-Companions $Run.finish.companions
}

Case 'Q12 the Ranger uses the same augmented Charge with no Cavalier acting and against the Sword''s mark without borrowing either bonus' {
    $end = (Get-KmcPlanRow $Run 'clear-plain').done.events
    if (@($Run.events | Where-Object { $_.n -le $end -and $_.k -ceq 'command' -and $_.phase -ceq 'act' -and
            $_.unit -cin 'owner','ownerMount','rider','riderMount' }).Count) { throw 'Cavalier participation in the control' }
    $plain = Read-Charge 'plain' 'second'
    $marked = Read-Charge 'marked' 'second'
    if ($plain.attack.threats -isnot [array] -or @($plain.attack.threats | Where-Object { $_ -cin 'owner','ownerMount','rider','riderMount' }).Count) { throw 'Cavalier participation in the control' }
    $mark = 'CavalierChallengeBuff'
    Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'charge-plain' 't-plain' -Before) $mark).Count 0 'control marks'
    Assert-KmcPlanCost $Run 'mark' 'rider' 2
    $cast = @(Get-KmcPlanEvents $Run 'mark' 'buff+' @{ unit='t-marked';caster='rider' } | Where-Object { $_.buff -clike 'CavalierChallengeBuff:*' })
    $seen = @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'charge-marked' 't-marked' -Before) $mark)
    if ($cast.Count -ne 1 -or $seen.Count -ne 1 -or $seen[0].caster -cne 'rider' -or $seen[0].instance -ne $cast[0].instance -or
        @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $seen[0].instance -and $_.n -le $marked.roll.n }).Count) { throw 'the active Sword mark' }
    Assert-KmcPlanEqual $marked.attack.weapon $plain.attack.weapon 'same Ranger weapon'
    Assert-KmcPlanEqual (Get-KmcPlanGuid $plain.attack.weapon) $Run.actors.second.ranger.weapon 'Ranger starter weapon'
    Assert-KmcPlanEqual (Get-KmcPlanBonus $marked.roll) (Get-KmcPlanBonus $plain.roll) 'Ranger attack comparison'
    Assert-KmcPlanEqual $marked.weapon.additional $plain.weapon.additional 'Ranger damage comparison'
}

Case 'Q12 the Sword rides his own Horse through the same augmented Charge and alone receives the Cavalier bonus and armor exemption' {
    $null = Read-Charge 'sword' 'rider'
}
