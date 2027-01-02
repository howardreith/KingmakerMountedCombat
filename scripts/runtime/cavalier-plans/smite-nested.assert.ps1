param($Run)
# KI02A-4 (docs/SPRINT8-PALADIN-MOUNT.md): Celestial Smite in the game, attack by attack. The Hit Dice come from the native level record, the Charisma from
# the mount's own state; the bonuses are read from each attack's own statistics, roll and calculated damage, never from the last one seen.
$mark = 'DivineMountSmiteBuff'; $uses = 'DivineMountSmiteResource'
$hitDice = [int](Get-KmcPlanRow $Run 'divine').result.second.hd
# One attack by itself: everything that names it, by its own identity. Wanted is the unit it must have struck.
function Blow([string]$Step, [string]$By, [string]$To) {
    $attacks = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = $By; to = $To }); if ($attacks.Count -ne 1) { throw "$Step holds $($attacks.Count) attacks of $By on $To, not one." }
    $a = $attacks[0]
    $one = { param($Kind, [scriptblock]$Match) $all = @($Run.events | Where-Object { $_.k -ceq $Kind } | Where-Object $Match); if ($all.Count -ne 1 -or $all[0].step -cne $Step -or $all[0].by -cne $By) { throw "$Step does not bind one $Kind to the attack of $By on $To." }; $all[0] }
    $roll = & $one 'roll' { $_.attack -eq $a.id }; $weapon = & $one 'weapon' { $_.attack -eq $a.id }
    if ($roll.id -ne $a.roll -or $roll.to -cne $To -or $roll.hit -ne $true) { throw "$Step`: the attack of $By on $To did not hit." }
    $deal = & $one 'deal' { $_.attack -eq $a.id -and -not $_.fake }; $calc = & $one 'calc' { $_.deal -eq $deal.id }
    if ($deal.id -ne $a.deal -or $deal.roll -ne $a.roll -or $deal.to -cne $To -or $calc.id -ne $deal.calc) { throw "$Step`: the damage of $By on $To is not that attack's own." }
    $own = @($calc.chunks | Where-Object { $_.weapon -eq $true }); if ($own.Count -ne 1) { throw "$Step`: the damage of $By on $To has $($own.Count) parts of its weapon." }
    # In the game's own order, and every number measured: PowerShell takes a missing one for 0.
    if (-not ($weapon.n -lt $roll.n -and $roll.n -lt $calc.n -and $calc.n -lt $deal.n -and $deal.n -lt $a.n)) { throw "$Step`: the attack of $By on $To is not roll, calculation, delivery and end in this order." }
    foreach ($number in @(@('bonus',$roll), @('flanking',$roll.calculation), @('statBonus',$weapon), @('damage',$deal), @('hp',$deal)) + @($calc.chunks | ForEach-Object { , @('bonus',$_); , @('bonusTarget',$_) })) {
        if (-not (Test-KmcPlanInteger (Get-KmcPlanField $number[1] $number[0]))) { throw "$Step`: the attack of $By on $To has no measured $($number[0])." }
    }
    return [pscustomobject]@{ attack = $a; roll = $roll; weapon = $weapon; deal = $deal; part = $own[0]; rest = @($calc.chunks | Where-Object { $_.weapon -ne $true } | ForEach-Object { "$($_.dice)+$($_.bonus)+$($_.bonusTarget) $($_.type)" } | Sort-Object) }
}
# What one attack has beyond another of the same unit with the same weapon that no Smite touched: on its roll, in its statistics, in the weapon's own part of the
# damage it dealt, and nothing in any other part.
function Beyond($Blow, $Plain, [int]$Roll, [int]$Damage, [string]$What) {
    Assert-KmcPlanEqual $Blow.weapon.weapon $Plain.weapon.weapon "$What weapon"
    Assert-KmcPlanEqual ((Get-KmcPlanBonus $Blow.roll) - (Get-KmcPlanBonus $Plain.roll)) $Roll "$What attack bonus beyond an unmarked one"
    Assert-KmcPlanEqual ([int]$Blow.weapon.statBonus - [int]$Plain.weapon.statBonus) $Damage "$What weapon statistics beyond an unmarked one"
    Assert-KmcPlanEqual ([int]$Blow.part.bonus - [int]$Plain.part.bonus) $Damage "$What dealt weapon part beyond an unmarked one"
    Assert-KmcPlanEqual ([int]$Blow.part.bonusTarget - [int]$Plain.part.bonusTarget) 0 "$What bonus against this target beyond an unmarked one"
    Assert-KmcPlanEqual ($Blow.rest -join ';') ($Plain.rest -join ';') "$What other parts of the damage"
}
# A step records only the units it is about, so each foe is asked at a step of its own.
function Marks([string]$Step, [string]$Unit, [switch]$Before) { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $Unit -Before:$Before) $mark 'riderMount').Count }
# The attack made inside another: a rule of its own whose parent is the outer one, after that one's own damage, and no order of its own.
function Inside($Inner, $Outer, [string]$What) {
    if ($Inner.attack.id -eq $Outer.attack.id -or $Inner.roll.id -eq $Outer.roll.id -or $Inner.deal.id -eq $Outer.deal.id) { throw "$What`: the two attacks are not told apart." }
    Assert-KmcPlanEqual $Inner.attack.parent $Outer.attack.id "$What parent attack"
    Assert-KmcPlanTrue ($Inner.roll.n -gt $Outer.deal.n) "$What`: the inner attack did not follow the outer one's damage."
    Assert-KmcPlanTrue ($Inner.attack.order -ne $Outer.attack.order) "$What`: the inner attack is a swing of the order, not one made inside it."
    Assert-KmcPlanEqual $Inner.attack.order 0 "$What`: the inner attack's own order"
    Assert-KmcPlanTrue ([int]$Outer.deal.hp -le 0) "$What`: the outer attack felled nobody."
}
$charisma = Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run 'log-start' 'riderMount') 'Charisma'
Assert-KmcPlanTrue ($hitDice -ge 5 -and $charisma -ge 1) "The mount has $hitDice Hit Dice and a Charisma bonus of $charisma."
$plain = Blow 'plain-b' 'riderMount' 't-b'
Case 'KI02A-4 the mount adds its Hit Dice and its Charisma once to its own attacks on its own mark, and its rider and another foe get nothing of it' {
    foreach ($step in 'plain-a','rider-plain') { Assert-KmcPlanEqual (Marks $step 't-a') 0 "$step marks" }; Assert-KmcPlanEqual (Marks 'smite-a' 't-a' -Before) 0 'Before the Smite, marks'
    Beyond (Blow 'plain-a' 'riderMount' 't-a') $plain 0 0 'Before the mark'
    Assert-KmcPlanEqual (Marks 'smite-a' 't-a') 1 'The mark'; Assert-KmcPlanEqual (Marks 'off-mark' 't-b' -Before) 0 'The other foe''s mark'
    Beyond (Blow 'on-mark' 'riderMount' 't-a') $plain $charisma $hitDice 'On the mark'
    Beyond (Blow 'off-mark' 'riderMount' 't-b') $plain 0 0 'On another foe'
    Beyond (Blow 'rider-mark' 'rider' 't-a') (Blow 'rider-plain' 'rider' 't-a') 0 0 'The rider on the mark'
}
Case 'KI02A-4 an attack made inside a smiting attack on a foe it has not marked gets nothing of the Smite' {
    $outer = Blow 'nested-one' 'riderMount' 't-a'; $inner = Blow 'nested-one' 'riderMount' 't-b'
    Inside $inner $outer 'nested-one'
    Beyond $outer $plain $charisma $hitDice 'The smiting attack'
    Beyond $inner $plain 0 0 'The attack inside it'
    Beyond (Blow 'after-one' 'riderMount' 't-b') $plain 0 0 'The next attack'
}
Case 'KI02A-4 an attack on the mark made inside an ordinary attack has its own Hit Dice and Charisma, and the ordinary one has none' {
    Assert-KmcPlanEqual (Marks 'smite-c' 't-c') 1 'The second mark'; Assert-KmcPlanEqual (Marks 'nested-two' 't-d' -Before) 0 'The other foe''s mark'
    $outer = Blow 'nested-two' 'riderMount' 't-d'; $inner = Blow 'nested-two' 'riderMount' 't-c'
    Inside $inner $outer 'nested-two'
    Beyond $outer $plain 0 0 'The ordinary attack'
    Beyond $inner $plain $charisma $hitDice 'The attack inside it on the mark'
}
Case 'KI02A-4 the combat log shows each of these hits with the damage its own rule dealt' {
    $names = @{}; foreach ($spawn in @($Run.plan.steps | Where-Object { $_.do -ceq 'spawn' })) { $names[[string]$spawn.as] = [string]$Run.plan.targets.($spawn.target).called }
    # Who was struck and for how much, from one line together: the number straight after "deals", and the foe named straight after the first "to" that follows
    # the first "damage". Another mod may add words and numbers around them (remarks in brackets are left out), but a line that tells of two hits,
    # in a remark or not, shows neither.
    $foes = (@($names.Values | Select-Object -Unique | ForEach-Object { [regex]::Escape($_) }) -join '|'); $shape = "^.*?\bdeals\s+(?<much>\d+)(?![\d.,]*\d)\b(?:(?!\bdamage\b).)*\bdamage\b(?:(?!\bto\b).)*\bto\s+(?<foe>$foes)(?!\w)"
    foreach ($part in @('log-plain','plain-a','plain-b','rider-plain'), @('log-marked','on-mark','off-mark','rider-mark'), @('log-one','nested-one'), @('log-between','after-one'), @('log-two','nested-two')) {
        # The lines in their order, without the game's own colours; a hit's line names the one struck and the damage.
        $lines = @(@((Get-KmcPlanRow $Run $part[0]).result.log) | ForEach-Object { ([string]$_[0]) -creplace '<[^>]*>', '' } | Where-Object { $_ -match '\bdamage\b' }); $at = 0
        $deals = @($part[1..($part.Count - 1)] | ForEach-Object { Get-KmcPlanEvents $Run $_ 'deal' } | Where-Object { -not $_.fake } | Sort-Object n)
        if (-not $deals.Count) { throw "$($part[0]) has no hit to compare." }
        foreach ($deal in $deals) {
            $found = $false
            while ($at -lt $lines.Count -and -not $found) {
                $line = $lines[$at]; $once = [regex]::Matches($line, '\bdeals\b').Count -eq 1
                while ($line -cmatch '\([^()]*\)') { $line = $line -creplace '\([^()]*\)', ' ' }
                $said = [regex]::Match($line, $shape); $found = $once -and $said.Success -and $said.Groups['foe'].Value -ceq $names[[string]$deal.to] -and [int]$said.Groups['much'].Value -eq [int]$deal.damage; $at++
            }
            if (-not $found) { throw "$($part[0]): the combat log does not show $($deal.damage) damage to $($names[[string]$deal.to]) in its place: $($lines -join ' | ')" }
        }
        Assert-KmcPlanEqual @($lines | Where-Object { $line = $_; @($names.Values | Where-Object { $line.Contains($_) }).Count }).Count $deals.Count "$($part[0]) lines of damage to these foes"
    }
}
Case 'KI02A-4 each Smite costs the mount one use, and no attack spends or returns one' {
    foreach ($row in @('smite-a','plain-b','on-mark'), @('smite-c','log-between','nested-two')) {
        $pool = @((Get-KmcPlanRow $Run $row[0]).result.pool); Assert-KmcPlanEqual $pool[1] 1 "$($row[0]) uses before"; Assert-KmcPlanEqual $pool[2] 1 "$($row[0]) cost"
        Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $row[1] 'riderMount') $uses) 1 "$($row[1]) uses"
        foreach ($step in $row[0], $row[2]) { Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $step 'riderMount') $uses) 0 "$step uses" }
    }
    foreach ($step in 'off-mark','nested-one','log-one','after-one') { Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $step 'riderMount') $uses) 0 "$step uses" }
}
