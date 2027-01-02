# The reader of the plan smite-nested (runtime/cavalier-plans/smite-nested.assert.ps1) on made-up runs: it accepts a sound one and names each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$ran = New-Object Collections.Generic.List[string]
function Case([string]$Name, [scriptblock]$Body) { [void]$ran.Add($Name); & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/smite-nested.assert.ps1'
$plan = ConvertFrom-Json -InputObject (Read-KmcPlanText (Join-Path $PSScriptRoot 'runtime/cavalier-plans/smite-nested.json'))
$script:n = 0; $script:id = 100; $events = New-Object Collections.ArrayList; $log = @{}; $hp = @{}; $marked = @(); $uses = 1; $hitDice = 9; $charisma = 2
$called = @{ 't-a' = 'Marked Foe'; 't-b' = 'Other Foe'; 't-c' = 'Later Foe'; 't-d' = 'Other Foe' }; $pending = @()
function Next { $script:id++; return $script:id }
function Put([hashtable]$Event) { $script:n++; $Event.n = $script:n; [void]$events.Add($Event) }
# One attack as the recorder writes it, the inner one between the outer one's damage and its end. Returns nothing; the log's line comes with the damage.
function Add-Blow([string]$Step, [string]$By, [string]$To, [int]$Die, [string]$Inner, [int]$Parent = 0) {
    $smites = $By -ceq 'riderMount' -and $script:marked -ccontains $To; $a = Next; $r = Next; $d = Next; $c = Next
    $plus = $(if ($smites) { $hitDice } else { 0 }); $base = $(if ($By -ceq 'rider') { 3 } else { 5 }); $weapon = $(if ($By -ceq 'rider') { 'Bardiche:b' } else { 'Hoof:h' })
    Put @{ k = 'weapon'; step = $Step; id = (Next); by = $By; attack = $a; weapon = $weapon; statBonus = $base + $plus }
    Put @{ k = 'roll'; step = $Step; id = $r; by = $By; to = $To; attack = $a; hit = $true; bonus = 12 + $(if ($smites) { $charisma } else { 0 }); calculation = @{ flanking = 0 } }
    Put @{ k = 'calc'; step = $Step; id = $c; by = $By; to = $To; deal = $d; chunks = @(@{ weapon = $true; dice = '1d6'; bonus = $base + $plus; bonusTarget = 0; type = 'Bludgeoning' }, @{ weapon = $false; dice = '1d6'; bonus = 0; bonusTarget = 0; type = 'Fire' }) }
    $damage = $Die + $base + $plus + 2; $script:hp[$To] -= $damage
    Put @{ k = 'deal'; step = $Step; id = $d; by = $By; to = $To; attack = $a; calc = $c; roll = $r; fake = $false; damage = $damage; hp = $script:hp[$To] }
    $script:pending += , @("<color=#1>$By</color> deals <b>$damage</b> damage to <b>$($called[$To])</b>.", 'tip')
    if ($Inner) { Add-Blow $Step $By $Inner 4 '' $a }
    Put @{ k = 'attack'; step = $Step; id = $a; by = $By; to = $To; roll = $r; deal = $d; parent = $Parent; order = $(if ($Parent) { 0 } else { Next }) }
}
$steps = @(foreach ($step in $plan.steps) {
    $result = @{}; $before = $uses; $had = @($marked)
    switch ([string]$step.do) {
        'levelUp' { $result.second = @{ hd = $hitDice } }
        'rest' { $uses = 1 }
        'spawn' { $hp[[string]$step.as] = 3000 }
        'inject' { if ($step.PSObject.Properties['damage']) { $hp[[string]$step.unit] = 1 } }
        'cast' { $marked += [string]$step.target; $result.pool = @('DivineMountSmiteResource:r', $uses, 1); $uses-- }
        'attack' { $inner = @{ 'nested-one' = 't-b'; 'nested-two' = 't-c' }[[string]$step.id]; Add-Blow $step.id $step.actor $step.target 3 $inner }
        'observe' { $result.log = @($pending) + , @('Somebody uses an ability.', $null); $pending = @() }
    }
    # As the game records it: a step holds only the units it is about, and an observation holds them in its result.
    $about = @(foreach ($name in 'actor','unit','target','units') { if ($step.PSObject.Properties[$name]) { $step.$name } })
    $state = { param($Left, $marked) @(@(@{ unit = 'riderMount'; stats = @{ Charisma = 14 }; buffs = @(); resources = @(, @('DivineMountSmiteResource:r', $Left)) }) + @(foreach ($foe in 't-a','t-b','t-c','t-d') {
        @{ unit = $foe; stats = @{ Charisma = 10 }; resources = @(); buffs = @(if ($marked -ccontains $foe) { @{ buff = 'DivineMountSmiteBuff:b'; caster = 'riderMount' } }) } }) | Where-Object { $about -ccontains $_.unit }) }
    if ($step.do -ceq 'observe') { $result.units = @(& $state $uses $marked); @{ id = $step.id; do = $step.do; result = $result; before = $null; after = $null }; continue }
    @{ id = $step.id; do = $step.do; result = $result; before = @(& $state $before $had); after = @(& $state $uses $marked) }
})
$healthy = ConvertTo-Json -Depth 12 -Compress -InputObject @{ events = @($events); steps = $steps; plan = $plan }
$passed = 0
function Test-Smite([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; & $Change; $ran.Clear()
    $said = $null; try { [void](& $reader $run) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    if (-not $Refusal -and ($ran -join '|') -cne (@($plan.cases) -join '|')) { throw "FAIL ${What}: the cases are not the plan's own." }
    $script:passed++; Write-Output "PASS $What"
}
function Rows([string]$Step, [string]$Kind) { return @($run.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind }) }
function Row([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0] }
# The fault of every release before the repair: the outer attack's Hit Dice in the inner attack on the foe without a mark.
function Lend([string]$Step, [int]$More) { $w = @(Rows $Step 'weapon')[1]; $w.statBonus += $More; $c = @(Rows $Step 'calc')[1]; $c.chunks[0].bonus += $More }
Test-Smite 'a sound run' ''
Test-Smite 'the released fault: Hit Dice lent to the inner attack on another foe' 'The attack inside it weapon statistics beyond' { Lend 'nested-one' $hitDice }
Test-Smite 'the same fault only in the damage dealt' 'The attack inside it dealt weapon part' { @(Rows 'nested-one' 'calc')[1].chunks[0].bonus += $hitDice }
Test-Smite 'Charisma lent to the inner attack' 'The attack inside it attack bonus' { @(Rows 'nested-one' 'roll')[1].bonus += $charisma }
Test-Smite 'an inner attack on the mark without its bonus' 'The attack inside it on the mark weapon statistics' { Lend 'nested-two' (-$hitDice) }
Test-Smite 'an outer attack on no mark that got one' 'The ordinary attack attack bonus' { @(Rows 'nested-two' 'roll')[0].bonus += $charisma }
Test-Smite 'the bonus counted twice' 'On the mark weapon statistics' { @(Rows 'on-mark' 'weapon')[0].statBonus += $hitDice }
Test-Smite 'the bonus in the fire, too' 'On the mark other parts' { @(Rows 'on-mark' 'calc')[0].chunks[1].bonus = $hitDice }
Test-Smite 'a bonus against this target in the inner attack' 'The attack inside it bonus against this target' { @(Rows 'nested-one' 'calc')[1].chunks[0].bonusTarget = 10 }
Test-Smite 'the same in its fire' 'The attack inside it other parts' { @(Rows 'nested-one' 'calc')[1].chunks[1].bonusTarget = 10 }
Test-Smite 'damage dealt after the attack had ended' 'in this order' { $d = @(Rows 'nested-one' 'deal' | Where-Object { $_.to -ceq 't-b' })[0]; $d.n = 99999 }
Test-Smite 'a calculation after its delivery' 'in this order' { $c = @(Rows 'nested-one' 'calc')[1]; $d = @(Rows 'nested-one' 'deal')[1]; $n = $c.n; $c.n = $d.n; $d.n = $n }
Test-Smite 'a foe whose hit points nobody read' 'no measured hp' { @(Rows 'nested-two' 'deal')[0].hp = $null }
Test-Smite 'a roll without its bonus' 'no measured bonus' { @(Rows 'nested-one' 'roll')[1].bonus = '' }
Test-Smite 'a roll whose flanking nobody read' 'no measured flanking' { @(Rows 'nested-one' 'roll')[1].calculation.flanking = $null }
Test-Smite 'the rider shares it' 'The rider on the mark attack bonus' { @(Rows 'rider-mark' 'roll')[0].bonus += $charisma }
Test-Smite 'it reaches another foe' 'On another foe weapon statistics' { @(Rows 'off-mark' 'weapon')[0].statBonus += $hitDice }
Test-Smite 'it stays after the nested attack' 'The next attack weapon statistics' { @(Rows 'after-one' 'weapon')[0].statBonus += $hitDice }
Test-Smite 'a bonus before any mark' 'Before the mark attack bonus' { @(Rows 'plain-a' 'roll')[0].bonus += $charisma }
Test-Smite 'no second attack at all' 'holds 0 attacks of riderMount on t-b' { $gone = @(Rows 'nested-one' 'attack' | Where-Object { $_.to -ceq 't-b' })[0]; $run.events = @($run.events | Where-Object { $_ -ne $gone }) }
Test-Smite 'a second attack after the first one, not inside it' 'parent attack' { @(Rows 'nested-one' 'attack' | Where-Object { $_.to -ceq 't-b' })[0].parent = 0 }
Test-Smite 'a second swing of the same order' 'a swing of the order' { $both = @(Rows 'nested-one' 'attack'); $both[0].order = $both[1].order }
Test-Smite 'an inner attack on a command of its own' 'the inner attack''s own order' { @(Rows 'nested-one' 'attack' | Where-Object { $_.to -ceq 't-b' })[0].order = 9999 }
Test-Smite 'damage that names another roll' 'is not that attack''s own' { @(Rows 'nested-one' 'deal')[1].roll = @(Rows 'nested-one' 'roll')[0].id }
Test-Smite 'an outer attack that felled nobody' 'felled nobody' { @(Rows 'nested-two' 'deal')[0].hp = 5 }
Test-Smite 'an inner attack that missed' 'did not hit' { @(Rows 'nested-two' 'roll')[1].hit = $false }
Test-Smite 'damage of another attack' 'does not bind one deal' { @(Rows 'on-mark' 'deal')[0].attack = 1 }
Test-Smite 'another weapon than the comparison''s' 'On the mark weapon' { @(Rows 'on-mark' 'weapon')[0].weapon = 'Bite:b' }
Test-Smite 'a mark that never came' 'The mark is' { @((Row 'smite-a').after | Where-Object { $_.unit -ceq 't-a' })[0].buffs = @() }
Test-Smite 'a mark on both' 'The other foe''s mark' { @((Row 'nested-two').before | Where-Object { $_.unit -ceq 't-d' })[0].buffs = @([pscustomobject]@{ buff = 'DivineMountSmiteBuff:b'; caster = 'riderMount' }) }
Test-Smite 'the first other foe marked as well' 'The other foe''s mark' { @((Row 'off-mark').before | Where-Object { $_.unit -ceq 't-b' })[0].buffs = @([pscustomobject]@{ buff = 'DivineMountSmiteBuff:b'; caster = 'riderMount' }) }
Test-Smite 'a mark from before the Smite' 'Before the Smite, marks' { @((Row 'smite-a').before | Where-Object { $_.unit -ceq 't-a' })[0].buffs = @([pscustomobject]@{ buff = 'DivineMountSmiteBuff:b'; caster = 'riderMount' }) }
Test-Smite 'a mount without a Charisma bonus' 'a Charisma bonus of 0' { @((Row 'log-start').result.units | Where-Object { $_.unit -ceq 'riderMount' })[0].stats.Charisma = 10 }
Test-Smite 'a log with another number' 'does not show' { (Row 'log-one').result.log[1][0] = (Row 'log-one').result.log[1][0] -creplace '\d+</b>', '99</b>' }
# One line of the log, changed as another mod might change it.
function Line([string]$Id, [int]$At, [scriptblock]$To) { $row = (Row $Id).result.log[$At]; $text = [string]$row[0] -creplace '<[^>]*>', ''; $null = $text -cmatch 'deals (\d+) damage to (.*)\.$'; $row[0] = & $To $Matches[1] $Matches[2] }
Test-Smite 'a log in which another mod adds words and numbers' '' { Line 'log-one' 0 { param($n, $foe) "[12:03] riderMount deals $n (3 absorbed) damage with 1 bite to $foe (99 before reduction)." }; Line 'log-one' 1 { param($n, $foe) "riderMount deals <b>$n</b> damage to $foe, beside Marked Foe." } }
Test-Smite 'a remark about damage between the number and the foe' '' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n (2 damage converted to fire) damage to $foe." } }
Test-Smite 'a remark with no space around it' '' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n(2 absorbed)damage to $foe." } }
Test-Smite 'a remark inside a remark' '' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n (2 (of 5) damage converted to fire) damage to $foe." } }
Test-Smite 'a second hit told in a remark' 'does not show' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n damage to $foe (riderMount deals 3 damage to a bystander)." } }
Test-Smite 'the right number only in an added remark' 'does not show' { Line 'log-one' 1 { param($n, $foe) "riderMount deals 3 damage to $foe ($n before reduction)." } }
Test-Smite 'the foe only in an added remark about another hit' 'does not show' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n damage to a bystander (3 damage to $foe)." } }
Test-Smite 'the right number for somebody else' 'does not show' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n damage to Marked Foe, beside $foe." } }
Test-Smite 'two hits in one line' 'does not show' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n damage to a bystander and deals 3 damage to $foe." } }
Test-Smite 'a bystander struck beside the foe' 'does not show' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n damage to a bystander, next to $foe." } }
Test-Smite 'the right number as part of another' 'does not show' { Line 'log-one' 1 { param($n, $foe) "riderMount deals $n.5 damage to $foe." } }
Test-Smite 'a log without the inner hit' 'does not show' { (Row 'log-one').result.log = @(, (Row 'log-one').result.log[0]) }
Test-Smite 'a log without the hit after the nested attack' 'log-between: the combat log does not show' { (Row 'log-between').result.log = @((Row 'log-between').result.log | Where-Object { [string]$_[0] -cnotlike '*damage*' } | ForEach-Object { , $_ }) }
Test-Smite 'another number for the hit after the nested attack' 'log-between: the combat log does not show' { (Row 'log-between').result.log[0][0] = (Row 'log-between').result.log[0][0] -creplace '\d+</b>', '99</b>' }
Test-Smite 'a log with one hit too many' 'lines of damage' { (Row 'log-two').result.log = @((Row 'log-two').result.log) + , @('riderMount deals 9 damage to Later Foe.', $null) }
Test-Smite 'a Smite that cost nothing' 'smite-a uses' { @((Row 'smite-a').after | Where-Object { $_.unit -ceq 'riderMount' })[0].resources[0][1] = 1 }
foreach ($none in $null, '') { Test-Smite "uses after the Smite that nobody read ($(if ($null -eq $none) { 'null' } else { 'an empty text' }))" 'no measured amount' { @((Row 'smite-a').after | Where-Object { $_.unit -ceq 'riderMount' })[0].resources[0][1] = $none } }
Test-Smite 'an attack that gave a use back' 'log-one uses' { @((Row 'log-one').result.units | Where-Object { $_.unit -ceq 'riderMount' })[0].resources[0][1] = 1 }
Test-Smite 'a use that came back at the hit after the nested attack' 'after-one uses' { @((Row 'after-one').after | Where-Object { $_.unit -ceq 'riderMount' })[0].resources[0][1] = 1 }

function Refuses([string]$What, [string]$Refusal, [scriptblock]$Do) {
    $said = $null; try { [void](& $Do) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
# The declared second roll belongs to one attack only: the same attacker's on the named foe, made inside the ordered one. The general reader judges it. The rows stand in
# the order of run 53105476730: the outer attack's own row, then the attack that its end brings about, then the act of the order.
function Inner([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $made = @(
        @{ n = 1; k = 'weapon'; attack = 20; by = 'riderMount' }, @{ n = 2; k = 'die'; roll = 'attack'; by = 'riderMount'; rule = 21; forced = 1; value = 17 }, @{ n = 3; k = 'roll'; id = 21; parent = 20; attack = 20; by = 'riderMount'; to = 't-a'; charge = $false },
        @{ n = 4; k = 'deal'; id = 22; attack = 20; roll = 21; by = 'riderMount'; to = 't-a'; fake = $false }, @{ n = 5; k = 'attack'; id = 20; parent = 0; order = 9; number = 0; roll = 21; deal = 22; by = 'riderMount'; to = 't-a'; charge = $false; opportunity = $false },
        @{ n = 6; k = 'weapon'; attack = 30; by = 'riderMount' }, @{ n = 7; k = 'die'; roll = 'attack'; by = 'riderMount'; rule = 31; forced = 1; value = 17 }, @{ n = 8; k = 'roll'; id = 31; parent = 30; attack = 30; by = 'riderMount'; to = 't-b'; charge = $false },
        @{ n = 9; k = 'attack'; id = 30; parent = 20; order = 0; number = 0; roll = 31; by = 'riderMount'; to = 't-b'; charge = $false; opportunity = $false },
        @{ n = 10; k = 'command'; phase = 'act'; command = 9; type = 'UnitAttack'; unit = 'riderMount'; to = 't-a' })
    $want = @($plan.steps | Where-Object { $_.id -ceq 'nested-one' })[0]
    $run = ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 20 -Compress -InputObject @{ plan = $plan; events = $made; forced = @(@{ number = 1; step = 'nested-one'; unit = 'riderMount'; roll = 'attack'; die = '1d20'; values = @(17, 17); used = @(2, 7) }) })
    $row = ConvertFrom-Json -InputObject '{"id":"nested-one","events":0,"result":{"issued":0,"order":9,"attacks":1,"command":9},"done":{"events":10}}'; $want = ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 9 -InputObject $want)
    & $Change; Refuses $What $Refusal { Assert-KmcPlanAttackOwnership $run $row $want }
}
function Of([int]$N) { return @($run.events | Where-Object { $_.n -eq $N })[0] }
function Renumber([int[]]$Order) { $run.events = @($Order | ForEach-Object { Of $_ }); $i = 0; $at = @{}; foreach ($e in $run.events) { $i++; $at[[int]$e.n] = $i }; foreach ($e in $run.events) { $e.n = $at[[int]$e.n] }; $run.forced[0].used = @($run.forced[0].used | ForEach-Object { $at[[int]$_] }) }
Inner 'the declared second roll on the attack inside the ordered one' ''
Inner 'the same where the outer attack''s row comes last' '' { Renumber 1, 2, 3, 4, 6, 7, 8, 9, 5, 10 }
Inner 'a second roll against another foe' 'is not a roll of riderMount against t-b' { (Of 8).to = 't-c' }
Inner 'a second roll of another attack' 'is not its originating attack' { (Of 9).roll = 99 }
Inner 'an attack on another foe under the right roll' 'is not its originating attack' { (Of 9).to = 't-a' }
Inner 'a roll that reports a charge its attack does not' 'is not its originating attack' { (Of 8).charge = $true }
Inner 'a second attack that is inside none' 'is not the attack inside the ordered one' { (Of 9).parent = 0 }
Inner 'a second attack inside another rule' 'is not the attack inside the ordered one' { (Of 9).parent = 77 }
Inner 'a second attack that ends after the order has acted' 'does not fall between' { Renumber 1, 2, 3, 4, 5, 6, 7, 8, 10, 9 }
Inner 'a second attack before the first one''s damage' 'does not fall between' { Renumber 1, 2, 3, 6, 7, 8, 9, 4, 5, 10 }
Inner 'the same with an outer attack that dealt nothing' 'does not fall between' { (Of 5).deal = 0 }
Inner 'weapon statistics after the roll' 'outside its weapon rule' { Renumber 1, 2, 3, 4, 5, 7, 6, 8, 9, 10 }
Inner 'a reaction in its place' 'is not the attack inside the ordered one' { (Of 9).opportunity = $true }
Inner 'a charge in its place' 'is not the attack inside the ordered one' { (Of 9).charge = $true; (Of 8).charge = $true }
Inner 'another order''s attack in its place' 'is not the attack inside the ordered one' { (Of 9).order = 12 }
Inner 'another attacker''s roll' 'does not match its declaration' { (Of 7).by = 'rider' }
Inner 'a second declared roll that never came' 'lacks the declared attack die' { $run.events = @($run.events | Where-Object { $_.n -ne 7 }); $row.done.events = 9 }
Inner 'the same record where the plan names no inner attack' 'is not a roll of riderMount against t-a' { $want.PSObject.Properties.Remove('inner') }
# The plan itself: one attack, one more inside it, two rolls of the same attacker.
$text = Read-KmcPlanText (Join-Path $PSScriptRoot 'runtime/cavalier-plans/smite-nested.json')
function Document([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { $made = ConvertFrom-Json -InputObject $text; $step = @($made.steps | Where-Object { $_.id -ceq 'nested-one' })[0]; & $Change; Refuses $What $Refusal { Assert-KmcCavalierPlanDocument $made } }
Document 'the plan as it is' ''
Document 'an inner attack on the same foe' 'with one more inside it' { $step.inner = 't-a' }
Document 'an inner attack on the attacker' 'with one more inside it' { $step.inner = 'riderMount' }
Document 'an inner attack on nobody the plan knows' 'names the unknown unit' { $step.inner = 't-x' }
Document 'an inner attack without its own roll' 'with one more inside it' { $step.dice[0].values = @(17) }
Document 'two dice at once' 'with one more inside it' { $step.dice[0].die = '2d20' }
Document 'three rolls' 'with one more inside it' { $step.dice[0].values = @(17, 17, 17) }
Document 'rolls of anybody' 'with one more inside it' { $step.dice[0].unit = '*' }
Document 'a full attack' 'with one more inside it' { $step | Add-Member full $true }
Document 'a reaction' 'with one more inside it' { $step | Add-Member opportunity $true }
# Whether Call of the Wild was there, as the process listed it.
function Wild([string]$What, [string]$Id, [string]$Refusal, [scriptblock]$Change = { }) {
    $own = @{ id = 'KingmakerMountedCombat'; active = $true; enabled = $true }; $mods = @(, $own); $loaded = @(, @{ name = 'KingmakerMountedCombat'; dynamic = $false; location = 'C:\Game\Mods\KingmakerMountedCombat\KingmakerMountedCombat.dll'; sha256 = 'b' * 64 })
    if ($Id -clike 'cav07*') { $mods += @{ id = 'CallOfTheWild'; active = $true; enabled = $true }; $loaded += @{ name = 'CallOfTheWild'; dynamic = $false; location = 'C:\Game\Mods\CallOfTheWild\CallOfTheWild.dll.36045.cache'; sha256 = 'a' * 64 } }
    $inventory = ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 9 -InputObject @{ status = 'PASS'; observations = @{ capturedInNativeProcess = $true; processId = 7; modEntries = $mods; loadedAssemblies = $loaded } }); $game = [pscustomobject]@{ processId = 7 }
    $seen = $inventory.observations; & $Change; Refuses $What $Refusal { Assert-KmcPlanWildProfile $inventory ([pscustomobject]@{ runId = $Id }) $game }
}
$beside = 'cav07-plan-smite-nested-01'; $alone = 'cav08-plan-smite-nested-01'
Wild 'Call of the Wild loaded in a run beside it' $beside ''
Wild 'Mounted Combat alone' $alone ''
Wild 'Call of the Wild switched off' $beside 'not enabled and active' { $seen.modEntries[1].enabled = $false }
Wild 'Call of the Wild on but not active' $beside 'not enabled and active' { $seen.modEntries[1].active = $false }
Wild 'Call of the Wild not installed' $beside 'not enabled and active' { $seen.modEntries = @(, $seen.modEntries[0]); $seen.loadedAssemblies = @(, $seen.loadedAssemblies[0]) }
Wild 'Call of the Wild listed but never loaded' $beside 'is not loaded' { $seen.loadedAssemblies = @(, $seen.loadedAssemblies[0]) }
Wild 'another file under its name' $beside 'is not loaded' { $seen.loadedAssemblies[1].location = 'C:\Game\Mods\Another\CallOfTheWild.dll' }
Wild 'another mod in a run of Mounted Combat alone' $alone 'not Mounted Combat alone' { $seen.modEntries += [pscustomobject]@{ id = 'Another'; active = $true; enabled = $true } }
Wild 'Call of the Wild''s assembly in a run of Mounted Combat alone' $alone 'not Mounted Combat alone' { $seen.loadedAssemblies += [pscustomobject]@{ name = 'CallOfTheWild'; dynamic = $false; location = 'x'; sha256 = 'x' } }
Wild 'another process''s list' $beside 'not this process' { $game.processId = 8 }
Wild 'a run that names no profile' 'cav04-plan-smite-nested-01' 'names no profile'
Refuses 'a copy of a result without the list' 'cannot be judged here' { Read-KmcPlanWildProfile ([pscustomobject]@{ runId = $beside; evidenceRoot = $PSScriptRoot }) ([pscustomobject]@{ processId = 7 }) }
Write-Output "TOTAL PASS=$passed FAIL=0"
