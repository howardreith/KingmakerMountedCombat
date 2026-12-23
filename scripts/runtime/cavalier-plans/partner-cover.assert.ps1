param($Run)
# Sample the installed provider itself and its effective contribution. The partner case must show that Proper Flanking 2 asked about the
# partner and that this mod removed that one answer: a lane on which nobody was asked is no evidence. Any contribution refuses an
# opportunity attack, a High or Low one too, so the partner's must be gone whole.
function Read-Cover([string]$Step, [string]$Who, [string]$Body, [bool]$Attacks = $false) {
    $row = Get-KmcPlanRow $Run $Step
    $mounted = $Step -cin 'between','settle'
    $foe = if ($mounted) { 't-close' } else { 't-far' }
    $rows = $row.result.cover
    if ($rows -isnot [array] -or $rows.Count -ne $(if ($mounted) { 4 } else { 1 })) { throw "Wrong number of cover samples at $Step." }
    $actor = if ($Attacks) { $Who } else { $foe }
    $target = if ($Attacks) { $foe } else { $Who }
    $found = @($rows | Where-Object { $_.actor -ceq $Run.units.$actor.id -and $_.target -ceq $Run.units.$target.id })
    if ($found.Count -ne 1) { throw "Not one cover sample of $actor against $target at $Step." }
    $c = $found[0]; $partner = $Body -cne 'ownerMount'
    $label = "$Step $actor against $target"
    Assert-KmcPlanEqual $c.module '980f03cb-a29f-4ed1-9903-086f5ab23328' "$label PF2 identity"
    Assert-KmcPlanEqual $c.refusals 1 "$label PF2 opportunity refusal"
    Assert-KmcPlanEqual $c.subject.frame $row.done.f "$label sample frame"
    Assert-KmcPlanEqual $c.subject.id $Run.units.$Who.id "$label subject"
    Assert-KmcPlanEqual $c.subject.cavalier $(if ($Who -ceq 'rider') { 5 } else { 0 }) "$label class"
    Assert-KmcPlanEqual $c.subject.paired $mounted "$label relationship"
    Assert-KmcPlanEqual $c.provider $Run.units.$Body.id "$label provider"
    Assert-KmcPlanEqual $c.master $(switch -CaseSensitive ($Body) { 'ownerMount' { $Run.units.owner.id } 'riderMount' { $Run.units.rider.id } 'rider' { $null } }) "$label master"
    foreach ($flag in $c.partner,$c.providerPaired) { Assert-KmcPlanEqual $flag $partner "$label relationship" }
    if ($c.weapon -isnot [string] -or $c.weapon -cnotmatch '^[a-f0-9]{32}$') { throw "Missing weapon at $label." }
    foreach ($mask in $c.raw,$c.effective) {
        if (!(Test-KmcPlanInteger $mask) -or $mask -lt 0 -or $mask -gt 31) { throw "Invalid PF2 mask at $label." }
    }
    if ($c.excluded -isnot [array] -or $c.excluded.Count -ne 2 -or !(Test-KmcPlanInteger $c.excluded[0]) -or !(Test-KmcPlanInteger $c.excluded[1]) -or
        $c.excluded[0] -lt 0 -or $c.excluded[1] -lt $c.excluded[0]) { throw "Invalid exclusion count at $label." }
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
    $clear = Read-Cover 'clear' 'main' 'ownerMount'
    $stock = Read-Cover 'stock-cover' 'main' 'ownerMount'
    $foot = Read-Cover 'foot-cover' 'rider' 'ownerMount'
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
Case 'Q12 an unrelated Horse between a mounted pair and its foe keeps its whole cover in all four directions' {
    foreach ($who in 'rider','riderMount') {
        foreach ($attacks in $true,$false) {
            $c = Read-Cover 'between' $who 'ownerMount' $attacks
            if (!($c.raw -band 14) -or ($c.effective -band 14) -ne ($c.raw -band 14)) { throw "The unrelated Horse lost its cover beside the mounted pair ($who, $attacks)." }
        }
    }
}
Case 'Q12 neither partner gives cover in any of the four directions, and rider and Horse each take an opportunity attack past the other' {
    foreach ($who in 'rider','riderMount') {
        $other = if ($who -ceq 'rider') { 'riderMount' } else { 'rider' }
        foreach ($attacks in $true,$false) {
            $c = Read-Cover 'settle' $who $other $attacks
            # A Horse larger than its rider and nearer to him than to the foe: Proper Flanking 2 itself gives it no cover of his against that foe.
            $own = [int]!($who -ceq 'riderMount' -and $attacks)
            if ([int]($c.raw -ne 0) -ne $own -or $c.effective -or $c.excluded[1] -ne $c.excluded[0] + $own) { throw "No exclusion of the mounted partner ($who, $attacks)." }
        }
    }
    $strike = Get-KmcPlanStrike $Run 'reaction' -To 't-close' -Charge $false -Opportunity
    Assert-KmcPlanEqual (Get-KmcPlanGuid $strike.attack.weapon) (Read-Cover 'settle' 'rider' 'riderMount' $true).weapon 'same melee weapon'
    Assert-KmcPlanEqual (Get-KmcPlanDie $strike.roll.d20) 16 'opportunity roll'
    Assert-KmcPlanEqual $strike.roll.hit $true 'opportunity hit'
    $bite = Get-KmcPlanStrike $Run 'reaction-horse' -By 'riderMount' -To 't-close' -Charge $false -Opportunity
    Assert-KmcPlanEqual (Get-KmcPlanDie $bite.roll.d20) 15 'opportunity roll of the Horse'
    Assert-KmcPlanEqual $bite.roll.hit $true 'opportunity hit of the Horse'
}
