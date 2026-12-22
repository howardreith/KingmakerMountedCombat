param($Run)
# Sample the installed provider itself and its effective contribution. The partner
# case must demonstrate an actual exclusion, not merely a naturally clear lane.
function Read-Cover([string]$Step, [string]$Who, [bool]$Pair) {
    $row = Get-KmcPlanRow $Run $Step
    $c = $row.result.cover
    $body = if ($Pair) { 'riderMount' } else { 'ownerMount' }
    $master = if ($Pair) { 'rider' } else { 'owner' }
    $foe = if ($Pair) { 't-close' } else { 't-far' }
    $actor = if ($Pair) { $Who } else { $foe }
    $target = if ($Pair) { $foe } else { $Who }
    Assert-KmcPlanEqual $c.module '980f03cb-a29f-4ed1-9903-086f5ab23328' "$Step PF2 identity"
    Assert-KmcPlanEqual $c.subject.frame $row.done.f "$Step sample frame"
    Assert-KmcPlanEqual $c.subject.id $Run.units.$Who.id "$Step subject"
    Assert-KmcPlanEqual $c.subject.cavalier $(if ($Who -ceq 'main') { 0 } else { 5 }) "$Step class"
    Assert-KmcPlanEqual $c.actor $Run.units.$actor.id "$Step attacker"
    Assert-KmcPlanEqual $c.target $Run.units.$target.id "$Step target"
    Assert-KmcPlanEqual $c.provider $Run.units.$body.id "$Step provider"
    Assert-KmcPlanEqual $c.master $Run.units.$master.id "$Step master"
    foreach ($flag in $c.paired,$c.providerPaired,$c.subject.paired) { Assert-KmcPlanEqual $flag $Pair "$Step relationship" }
    if ($c.weapon -isnot [string] -or $c.weapon -cnotmatch '^[a-f0-9]{32}$') { throw "Missing weapon at $Step." }
    foreach ($mask in $c.raw,$c.effective) {
        if (!(Test-KmcPlanInteger $mask) -or $mask -lt 0 -or $mask -gt 31) { throw "Invalid PF2 mask at $Step." }
    }
    foreach ($key in 'at','body','foe') {
        $v = $c.$key
        if ($v -isnot [array] -or $v.Length -ne 3) { throw "Missing $key position." }
        foreach ($n in $v) { if (!(Test-KmcPlanNumber $n) -or !([math]::Abs([double]$n) -lt 1000000)) { throw "Invalid $key position." } }
    }
    return $c
}
function Distance($A,$B) {
    $sum = 0.0
    foreach ($i in 0..2) { $sum += [Math]::Pow($A[$i] - $B[$i],2) }
    return [Math]::Sqrt($sum)
}
Case 'Q12 the same unrelated Horse contributes the same cover against the stock and unmounted Cavalier targets' {
    $clear = Read-Cover 'clear' 'main' $false
    $stock = Read-Cover 'stock-cover' 'main' $false
    $foot = Read-Cover 'foot-cover' 'rider' $false
    if (($clear.raw -band 14) -or ($clear.effective -band 14) -or (Distance $clear.body $stock.body) -lt 1) { throw 'No clear baseline.' }
    if ((Distance $stock.at $stock.foe) -lt 5.7 -or (Distance $stock.at $stock.body) -lt 2.7 -or
        (Distance $stock.body $stock.foe) -lt 2.7) { throw 'No separated cover lane.' }
    foreach ($sample in $clear,$foot) {
        Assert-KmcPlanEqual $sample.weapon $stock.weapon 'same hostile weapon'
        foreach ($key in 'at','foe') {
            if ((Distance $sample.$key $stock.$key) -gt 0.15) { throw "Different $key position." }
        }
    }
    if ((Distance $stock.body $foot.body) -gt 0.15) { throw 'Different cover position.' }
    if (!($stock.raw -band 14) -or ($stock.raw -band 14) -ne ($stock.effective -band 14)) { throw 'Missing unrelated cover contribution.' }
    Assert-KmcPlanEqual $foot.raw $stock.raw 'same provider mask'
    Assert-KmcPlanEqual $foot.effective $stock.effective 'same cover'
}
Case 'Q12 the seated rider takes an opportunity attack through its own Horse with no partner cover' {
    $pair = Read-Cover 'close' 'rider' $true
    if (!($pair.raw -band 14) -or ($pair.effective -band 14)) { throw 'No exclusion of the mounted partner.' }
    $strike = Get-KmcPlanStrike $Run 'reaction' -To 't-close' -Charge $false -Opportunity
    Assert-KmcPlanEqual (Get-KmcPlanGuid $strike.attack.weapon) $pair.weapon 'same melee weapon'
    Assert-KmcPlanEqual (Get-KmcPlanDie $strike.roll.d20) 16 'opportunity roll'
    Assert-KmcPlanEqual $strike.roll.hit $true 'opportunity hit'
}
