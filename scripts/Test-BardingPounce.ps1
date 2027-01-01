# Barding (docs/missions/barding/SPRINT-08-COVERAGE.md). Offline: the plan of a Pounce in plate (cavalier-plans/barding-pounce.json) and its reader, on a run made up from the plan's own steps,
# with faults planted. Not a game run. How the generic reader binds each blow to its command is asked by Test-MountedPounceReader.ps1.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
$n = 'barding-pounce'; $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/$n.json")); $plate = '9ed54d2df18439da00c29efdca719e9a'
Assert-KmcCavalierPlanDocument $plan; Pass "$n is accepted as written"; if (-not (Test-KmcOrdinaryRun "cav08-plan-$n-01")) { throw "No game of $n would be let in." }; Pass "$n may be played"
$weapons = @('SmilodonBite:aa') + @('SmilodonClaw:bb') * 4; $script:at = 0; $events = @(); $steps = @()
function Event([string]$Step, [string]$K, [double]$T, [hashtable]$Row) { $script:at++; $Row.step = $Step; $Row.k = $K; $Row.t = $T; $Row.n = $script:at; $script:events += $Row }
function Body([string]$Unit, [double]$T, [string]$Size, [double]$X, [double[]]$Actions) { return @{ unit = $Unit; t = $T; size = $Size; life = 'Conscious'; combat = $true; at = @($X, 0.0, 1.0); actions = $Actions } }
# One charge as the engine writes it: the ability and its payment, the rider's blow, the mount's five beside it by one command of its own.
function Charge([string]$Id, [string]$Foe, [double]$T, [string]$Size, $Turn) {
    $more = { param([hashtable]$Row) if ($Turn) { $Row.turn = $Turn }; return $Row }; $base = 10 * [int]($T / 100); $move = $(if ($Turn) { 3.0 } else { 0.0 })
    foreach ($p in 'start','act','end') { $e = @{ command = $base + 9; unit = 'rider'; type = 'UnitUseAbility'; ability = 'KMC_MountedChargeAbility:x'; phase = $p; to = $Foe; free = $false; result = $(if ($p -ceq 'start') { 'None' } else { 'Success' }) }; if ($p -ceq 'act') { $e.paid = @(6.0, $move, 0.0) }; Event $Id 'command' $T (& $more $e) }
    Event $Id 'command' $T (& $more @{ command = $base + 1; unit = 'rider'; type = 'MountedPairAttackCommand'; phase = 'start'; to = $Foe; free = $true; result = 'None' })
    Event $Id 'command' $T (& $more @{ command = $base + 2; unit = 'riderMount'; type = 'MountedPairAttackCommand'; phase = 'start'; to = $Foe; free = $false; result = 'None' })
    $left = { param([double]$Now) if ($Turn) { 6.0 } else { [Math]::Round(6.0 - ($Now - $T), 3) } }
    Event $Id 'attack' ($T + 0.4) (& $more @{ by = 'rider'; to = $Foe; id = $script:at; order = $base + 1; number = 0; count = 1; full = $false; charge = $true; opportunity = $false; weapon = 'Sword:cc'; category = 'Longsword' })
    Event $Id 'command' ($T + 0.4) (& $more @{ command = $base + 1; unit = 'rider'; type = 'MountedPairAttackCommand'; phase = 'act'; to = $Foe; free = $true; result = 'Success'; paid = @((& $left ($T + 0.4)), $move, 0.0); attackAge = 0.4 })
    Event $Id 'command' ($T + 0.5) (& $more @{ command = $base + 1; unit = 'rider'; type = 'MountedPairAttackCommand'; phase = 'end'; to = $Foe; free = $true; result = 'Success' })
    for ($i = 0; $i -lt 5; $i++) { $now = $T + 0.6 + 0.5 * $i
        Event $Id 'attack' $now (& $more @{ by = 'riderMount'; to = $Foe; id = $script:at; order = $base + 2; number = $i; count = 5; full = $true; charge = $true; opportunity = $false; weapon = $weapons[$i]; category = ($weapons[$i] -creplace 'Smilodon|:.*', '') })
        Event $Id 'command' $now (& $more @{ command = $base + 2; unit = 'riderMount'; type = 'MountedPairAttackCommand'; phase = 'act'; to = $Foe; free = $false; result = $(if ($i -eq 4) { 'Success' } else { 'None' }); paid = @((& $left $now), 0.0, 0.0); attackAge = [Math]::Round($now - $T, 3); plan = @{ pounce = $true; feature = $true; staggered = $false; slot = $true; full = $true; single = $false; count = 5; charged = $Foe; weapons = $weapons; admitted = @($weapons[0]) } }) }
    Event $Id 'command' ($T + 2.7) (& $more @{ command = $base + 2; unit = 'riderMount'; type = 'MountedPairAttackCommand'; phase = 'end'; to = $Foe; free = $false; result = 'Success' })
    $owed = $(if ($Turn) { 6.0 } else { 3.3 })
    return @{ before = @((Body 'rider' $T $Size 0 @(0.0, 0.0, 0.0)), (Body 'riderMount' $T 'Large' 0 @(0.0, 0.0, 0.0))); after = @((Body 'rider' ($T + 2.7) $Size 6 @($owed, $move, 0.0)), (Body 'riderMount' ($T + 2.7) 'Large' 6 @($owed, 0.0, 0.0)), (Body $Foe ($T + 2.7) 'Large' 8 @(0.0, 0.0, 0.0)))
        result = @{ command = $base + 9; order = $base + 1; alsoOrder = $base + 2; admissions = 1; mountPounce = $true; follow = @{ together = $true; reach = 2.4; others = @() } } }
}
function Drawn-Look([string]$Id, [string]$By) {
    $script:frame++; $r = @{ seat = Model-Seat; rider = Model-Rider; lies = Model-Lies; others = @(); service = @{ parts = 1; renderers = 1; refusals = 0; builds = 2; fits = 2 }; after = @{ dead = $false }
        drawn = @{ unit = 'Cat'; kind = '8a6986e17799d7d4b90f0c158b31c5b9'; frame = $script:frame; wears = $plate; shaped = $false; strays = 0; theirs = 0; dead = $false; size = 'Large'; due = 'Heavy/Plate'; style = 'Heavy/Plate'; count = 1; view = 5; coat = @{ name = 'coat'; points = 3000; mesh = 1; armor = $false; material = 70 }; saddle = @{ own = $true; due = $true; tack = 0 }
            open = 0.65; points = 2200; back = @(0.0, 0.9, 0.0); mesh = 101; material = 5000; picture = 'KMC_Barding_Plate'; shader = 'Coat'; adopted = $true; seen = $true; layer = $true; bones = $true; marked = $true; armorBox = @(-0.4, 0.5, -0.8, 0.4, 1.6, 0.6); coatBox = @(-0.45, 0, -1.2, 0.45, 2.2, 1.4) } }
    if ($By -ceq 'watch') { $script:from = $script:at } else { $r.motion = Model-Motion @('stands','moves','riderStrikes','mountStrikes','riderBlow','mountBlow','charge'); $r.always = Model-Always $script:from $script:at @($script:events | Where-Object { $_.k -ceq 'attack' -and $_.n -gt $script:from } | ForEach-Object { $_.n }) }
    return $r
}
$script:frame = 0; $script:from = 0; $t = 0.0
foreach ($s in $plan.steps) {
    $t += 100; $id = [string]$s.id; $row = @{ id = $id; do = [string]$s.do; t = $t; before = @(); after = @(); result = @{} }
    if ($s.do -ceq 'charge') { $turn = $(if ($id -ceq 'charge-turns') { foreach ($u in 'rider','riderMount') { Event 'spawn-turns' 'init' $t @{ by = $u; result = $(if ($u -ceq 'rider') { 55 } else { -30 }) } }; foreach ($u in 'rider','riderMount') { Event 'turn' 'turn' $t @{ phase = 'start'; unit = $u; turn = @(1, 'rider', 1) } }; , @(1, 'rider', 1) } else { $null })
        $made = Charge $id ([string]$s.target) $t $(if ($id -ceq 'charge-own') { 'Small' } else { 'Medium' }) $turn; foreach ($k in $made.Keys) { $row[$k] = $made[$k] } }
    elseif ($id -ceq 'mount') { $row.result.pair = @{ mount = 'Cat'; rider = 'Man' } }
    elseif ($id -ceq 'strike-next') { foreach ($u in 'rider','riderMount') { Event 'turn-next' 'turn' $t @{ phase = 'start'; unit = $u; turn = @(2, 'rider', 1) } }
        Event $id 'command' $t @{ command = 7001; unit = 'rider'; type = 'MountedPairAttackCommand'; phase = 'start'; to = 't-turns'; free = $false; result = 'None'; turn = @(2, 'rider', 1) }; Event $id 'attack' ($t + 0.4) @{ by = 'rider'; to = 't-turns'; id = $script:at; order = 7001; number = 0; count = 1; full = $false; charge = $false; opportunity = $false; weapon = 'Sword:cc'; category = 'Longsword'; turn = @(2, 'rider', 1) }
        $row.before = @((Body 'rider' $t 'Medium' 6 @(0.0, 0.0, 0.0)), (Body 'riderMount' $t 'Large' 6 @(0.0, 0.0, 0.0))) }
    elseif ((Get-KmcPlanField $s 'act') -ceq 'draw') { $row.result = Drawn-Look $id ([string](Get-KmcPlanField $s 'by')); if ($id -ceq 'draw-off') { $d = $row.result.drawn; foreach ($k in @($d.Keys)) { if ($k -cnotin 'unit','kind','frame','shaped','strays','theirs','dead','size','view','coat','saddle') { $d.Remove($k) } }; $d.wears = $null; $d.due = $null; $d.count = 0; $row.result.service.parts = $row.result.service.renderers = 0; $row.result.Remove('motion'); $row.result.Remove('rider') } }
    $row.done = @{ events = $script:at }; $steps += $row
}
$sound = @{ steps = $steps; events = $events; mountCharges = $true; units = @{ rider = @{ id = 'Man' }; riderMount = @{ id = 'Cat' } } }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan $n $sound $What $Refusal $Change }
function Whole([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0] }
function Blow([string]$Id, [string]$By) { return @($run.events | Where-Object { $_.step -ceq $Id -and $_.k -ceq 'attack' -and $_.by -ceq $By }) }
Try-It 'a sound run' ''
Try-It 'four blows of five' 'mount''s blows' { $last = (Blow 'charge-own' 'riderMount')[4].n; $run.events = @($run.events | Where-Object { $_.n -ne $last }) }
Try-It 'a rider who strikes twice' 'rider''s blows' { $e = ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject (Blow 'charge-tall' 'rider')[0] -Depth 9); $run.events = @($run.events) + $e }
Try-It 'a second command of the mount in one charge' 'commands by which the mount struck' { (Blow 'charge-turns' 'riderMount')[3].order = 77 }
Try-It 'an ability that costs nothing' 'paid' { foreach ($e in $run.events) { if ($e.step -ceq 'charge-tall' -and (Get-KmcPlanField $e 'ability') -and $e.phase -ceq 'act') { $e.paid[0] = 0.0 } } }
Try-It 'a rider whom the spell left small' 'charge-tall, the rider''s size' { foreach ($u in @((Whole 'charge-tall').before) + @((Whole 'charge-tall').after)) { if ($u.unit -ceq 'rider') { $u.size = 'Small' } } }
Try-It 'a Smilodon that had not grown' 'the Smilodon''s size' { foreach ($u in @((Whole 'charge-own').before)) { if ($u.unit -ceq 'riderMount') { $u.size = 'Medium' } } }
Try-It 'a Smilodon without its own Pounce' 'has Pounce' { (Row 'charge-own').mountPounce = $false }
Try-It 'a charge that stood still' 'moved only' { foreach ($u in @((Whole 'charge-tall').after)) { if ($u.unit -ceq 'riderMount') { $u.at[0] = 1.0 } } }
Try-It 'a mount that paid nothing in turns' 'after Pounce' { foreach ($u in @((Whole 'charge-turns').after)) { if ($u.unit -ceq 'riderMount') { $u.actions[0] = 0.0 } } }
Try-It 'a claw on another turn' 'outside the turn' { (Blow 'charge-turns' 'riderMount')[4].turn[0] = 2 }
Try-It 'an action still owed on the next turn' 'action 0 on the next turn' { foreach ($u in @((Whole 'strike-next').before)) { if ($u.unit -ceq 'riderMount') { $u.actions[0] = 3.0 } } }
Try-It 'a next blow that is still a charge' 'ordinary order' { (Blow 'strike-next' 'rider')[0].charge = $true }
Try-It 'mail in the place of the plate' 'the look it has' { (Row 'after-tall').drawn.style = 'Medium/Mail' }
Try-It 'plate through the enlarged rider' 'inside the rider' { (Row 'watch-tall').rider.worn.deep = 90 }
Try-It 'plate through the rider at a blow' 'goes into the rider' { (Row 'after-turns').motion.riderBlow.deepest = 0.2 }
Try-It 'a charge nobody watched' 'nobody looked' { (Row 'after-turns').motion.PSObject.Properties.Remove('charge') }
Try-It 'a back that closes under the enlarged rider' 'the opening on the back is 0' { (Row 'after-tall').drawn.open = 0 }
Try-It 'another armor after the growth' 'the same armor all the way' { (Row 'after-tall').drawn.mesh = 102 }
Try-It 'an armor nobody took off' 'in the whole game' { (Row 'draw-off').service.parts = 1 }
"Barding, a Pounce in plate: $($script:passed) checks passed."
