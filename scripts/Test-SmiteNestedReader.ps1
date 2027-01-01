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
    Put @{ k = 'calc'; step = $Step; id = $c; by = $By; to = $To; deal = $d; chunks = @(@{ weapon = $true; dice = '1d6'; bonus = $base + $plus; type = 'Bludgeoning' }, @{ weapon = $false; dice = '1d6'; bonus = 0; type = 'Fire' }) }
    $damage = $Die + $base + $plus + 2; $script:hp[$To] -= $damage
    Put @{ k = 'deal'; step = $Step; id = $d; by = $By; to = $To; attack = $a; calc = $c; roll = $r; fake = $false; damage = $damage; hp = $script:hp[$To] }
    $script:pending += , @("<color=#1>$By</color> hits $($called[$To]) and deals <b>$damage</b> damage.", 'tip')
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
Test-Smite 'the rider shares it' 'The rider on the mark attack bonus' { @(Rows 'rider-mark' 'roll')[0].bonus += $charisma }
Test-Smite 'it reaches another foe' 'On another foe weapon statistics' { @(Rows 'off-mark' 'weapon')[0].statBonus += $hitDice }
Test-Smite 'it stays after the nested attack' 'The next attack weapon statistics' { @(Rows 'after-one' 'weapon')[0].statBonus += $hitDice }
Test-Smite 'a bonus before any mark' 'Before the mark attack bonus' { @(Rows 'plain-a' 'roll')[0].bonus += $charisma }
Test-Smite 'no second attack at all' 'holds 0 attacks of riderMount on t-b' { $gone = @(Rows 'nested-one' 'attack' | Where-Object { $_.to -ceq 't-b' })[0]; $run.events = @($run.events | Where-Object { $_ -ne $gone }) }
Test-Smite 'a second attack after the first one, not inside it' 'parent attack' { @(Rows 'nested-one' 'attack' | Where-Object { $_.to -ceq 't-b' })[0].parent = 0 }
Test-Smite 'a second swing of the same order' 'a swing of the order' { $both = @(Rows 'nested-one' 'attack'); $both[0].order = $both[1].order }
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
Test-Smite 'a log without the inner hit' 'does not show' { (Row 'log-one').result.log = @(, (Row 'log-one').result.log[0]) }
Test-Smite 'a log without the hit after the nested attack' 'log-between: the combat log does not show' { (Row 'log-between').result.log = @((Row 'log-between').result.log | Where-Object { [string]$_[0] -cnotlike '*damage*' } | ForEach-Object { , $_ }) }
Test-Smite 'another number for the hit after the nested attack' 'log-between: the combat log does not show' { (Row 'log-between').result.log[0][0] = (Row 'log-between').result.log[0][0] -creplace '\d+</b>', '99</b>' }
Test-Smite 'a log with one hit too many' 'lines of damage' { (Row 'log-two').result.log = @((Row 'log-two').result.log) + , @('riderMount hits Later Foe and deals 9 damage.', $null) }
Test-Smite 'a Smite that cost nothing' 'smite-a uses' { @((Row 'smite-a').after | Where-Object { $_.unit -ceq 'riderMount' })[0].resources[0][1] = 1 }
Test-Smite 'an attack that gave a use back' 'log-one uses' { @((Row 'log-one').result.units | Where-Object { $_.unit -ceq 'riderMount' })[0].resources[0][1] = 1 }
Write-Output "TOTAL PASS=$passed FAIL=0"
