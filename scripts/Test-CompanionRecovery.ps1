# The reader of a companion's death and the party's rest (scripts/runtime/Assert-CompanionRecovery.ps1) and the plans it judges, against SYNTHETIC records
# made from the plans themselves: a right record passes every case, and each single fault is refused for its own reason. Then the same over a restart
# (scripts/runtime/CompanionRecoverySave.ps1): the names of that route, its save step and its loading run. Offline; no evidence about the game.
# -Configuration: the build whose DLL the compiled part at the end runs.
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Ok, [string]$Name) { if ($Ok) { $script:pass++; Write-Output "    PASS $Name" } else { $script:fail++; Write-Output "    FAIL $Name" } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'

function Read-Plan([string]$Name) { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans "$Name.json"))) }
# ---- the record of the lives (CompanionRecoveryLog.cs) as a world without fault would write it
function Log([string]$Kind, [hashtable]$With = @{}) { $row = [ordered]@{ n = $script:log.Count + 1; f = $script:f; s = $script:t; step = $script:stepId; k = $Kind }; foreach ($key in $With.Keys) { $row[$key] = $With[$key] }; $script:log.Add($row); return $row }
# Both of a pair as the record sees them inside a call of the game: the unit, and its owner or companion. 'returned' is how the game's Resurrect leaves
# one: no longer finally dead and with hit points, its life state still Dead. 'one' is what the recovery call makes of it: awake, with one hit point.
# Who one is now: a rider who is retrained later still has the Horse that the retraining will send away.
$script:first = @()
function Id([string]$Unit) { return "id-$Unit" + $(if ($script:first -ccontains $Unit) { '-first' }) }
function Glance([string]$Unit, [string]$State) { $pet = $Unit -clike '*Mount'; $up = $State -cin 'up','one'
    return [ordered]@{ id = (Id $Unit); isPet = $pet; master = $(if ($pet) { 'id-' + ($Unit -creplace 'Mount$', '') } else { $null }); pet = $(if (-not $pet -and $Unit -cne 'main') { Id "${Unit}Mount" } else { $null })
        life = $(if ($up) { 'Conscious' } else { 'Dead' }); conscious = $up; dead = -not $up; finallyDead = ($State -ceq 'gone'); hp = $(switch ($State) { 'up' { 30 } 'returned' { 3 } 'one' { 1 } default { -200 } }); party = $true; listed = $true } }
function Pair([string]$Unit, [string]$State) { return @{ unit = $Unit; id = (Id $Unit); is = (Glance $Unit $State); other = $(if ($Unit -clike '*Mount') { Glance ($Unit -creplace 'Mount$', '') 'up' } elseif ($Unit -cne 'main') { Glance "${Unit}Mount" 'up' } else { $null }) } }
function Log-Death([string]$Unit, [bool]$Permanent) { if ($Permanent) { $null = Log 'finally' (Pair $Unit 'gone') }; $null = Log 'life' ((Pair $Unit $(if ($Permanent) { 'gone' } else { 'dead' })) + @{ state = 'Dead'; was = 'Conscious' }) }
# One rest of the game: its recovery of the dead, its night, its end. $Lives: the state of each unit, changed as the rest changes it.
function Log-Recovery($Names, $Lives, [string]$Phase, [bool]$Scripted, $Interval) {
    $call = Log 'recover' @{ phase = $Phase; scripted = $Scripted; others = 0; roster = @(foreach ($unit in $Names) { [pscustomobject]((Pair $unit $Lives[$unit]) + @{ finallyDead = ($Lives[$unit] -ceq 'gone'); resurrectOnRest = 1 }) }) }
    if ($Interval) { $call.interval = $Interval }
    foreach ($unit in $Names) { if ($Lives[$unit] -ceq 'gone') { $try = Log 'try' ((Pair $unit 'gone') + @{ recovery = $call.n }); $null = Log 'resurrected' ((Pair $unit 'returned') + @{ recovery = $call.n }); $try.done = $script:log.Count; $try.left = Glance $unit 'returned'; $Lives[$unit] = 'one' } }
    $call.done = $script:log.Count; $call.ended = @(foreach ($unit in $Names) { [pscustomobject]((Pair $unit $Lives[$unit]) + @{ finallyDead = ($Lives[$unit] -ceq 'gone'); resurrectOnRest = 1 }) })
    foreach ($unit in $Names) { if ($Lives[$unit] -ceq 'one') { $Lives[$unit] = 'up' } }
}
function Log-Night($Names, $Lives, [string]$Phase, [bool]$Scripted) {
    $night = Log 'interval' @{ phase = $Phase; scripted = $Scripted }
    Log-Recovery $Names $Lives $Phase $Scripted $night.n
    foreach ($unit in $Names) { $null = Log 'night' ((Pair $unit 'up') + @{ interval = $night.n }); $null = Log 'rest' ((Pair $unit 'up') + @{ interval = $night.n }) }
    $night.done = $script:log.Count
}
function Log-End { $null = Log 'finished' @{ result = 'Success'; succeeded = $true; applied = $true; skipped = $false; sleepHours = 8.0; nightEncounter = $false; huntingEncounter = $false; rationsNeeded = 6; special = $null } }
function Lives-Record { return [ordered]@{ rows = $script:log.ToArray(); overflow = $false; released = $true } }
# A row put into a finished record after row $After, every number behind it moved on; and rows made to say nothing.
function Put($Record, $Steps, [int]$After, [hashtable]$Row) {
    $move = { param($x) if ($null -ne $x -and [int]$x -gt $After) { [int]$x + 1 } else { $x } }
    foreach ($one in $Record.rows) { foreach ($field in 'n','done','recovery','interval') { if ($one.PSObject.Properties[$field]) { $one.$field = & $move $one.$field } } }
    foreach ($step in $Steps) { if ($step.result.PSObject.Properties['to'] -and $step.do -ceq 'camp') { if ($step.result.from -ge $After) { $step.result.from++ }; $step.result.to = & $move $step.result.to }
        foreach ($looks in @($step.result.PSObject.Properties | Where-Object { $_.Value -is [pscustomobject] } | ForEach-Object { $_.Value })) { foreach ($look in @($looks) + @($looks.PSObject.Properties | ForEach-Object { $_.Value })) { if ($look -is [pscustomobject] -and $look.PSObject.Properties['n']) { if ($step.do -ceq 'camp' -and $look.n -eq $After) { $look.n++ } else { $look.n = & $move $look.n } } } } }
    $near = @(@($Record.rows)[0]) + @($Record.rows | Where-Object { $_.n -le $After }); $near = $near[-1]; $new = [ordered]@{ n = $After + 1; f = $near.f; s = $near.s; step = $near.step }; foreach ($key in $Row.Keys) { $new[$key] = $Row[$key] }
    $Record.rows = @(@($Record.rows) + [pscustomobject]$new | Sort-Object { [int]$_.n })
}
function Mute($Record, [string]$Step, [string[]]$Kinds, [string]$Unit) { foreach ($one in $Record.rows) { if ($one.step -ceq $Step -and $Kinds -ccontains $one.k -and (-not $Unit -or $one.unit -ceq $Unit)) { $one.k = 'night' } } }
function Logged($Record, [string]$Step, [string]$Kind, [string]$Unit = '') { return @($Record.rows | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind -and (-not $Unit -or $_.unit -ceq $Unit) }) }
function Set-Size($Run, [string]$Step, [string]$Unit, [string]$Size) { @((Row $Run $Step).result.units | Where-Object { $_.unit -ceq $Unit })[0].size = $Size }
# The defect: the game finds no mark on this one and passes over it, in the evening and in the night.
function Set-Unmarked($Record, $Row, [string]$Unit) {
    foreach ($look in 'evening','after','later') { $old = Get-KmcPlanField $Row.result $look; if ($null -ne $old) { $n = $old.$Unit.n; $frame = $old.$Unit.frame; $seconds = $old.$Unit.seconds; $old.$Unit = ConvertFrom-Json (ConvertTo-Json $Row.result.before.$Unit -Depth 9); $old.$Unit.n = $n; $old.$Unit.frame = $frame; $old.$Unit.seconds = $seconds } }
    Mute $Record $Row.id @('try','resurrected','rest') $Unit
    foreach ($call in Logged $Record $Row.id 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq $Unit) { $one.finallyDead = $true; $one.resurrectOnRest = 0; Set-Gone $one.is } }; foreach ($one in $call.ended) { if ($one.unit -ceq $Unit) { $one.finallyDead = $true; Set-Gone $one.is } } }
}
function Set-Gone($Look) { $Look.life = 'Dead'; $Look.conscious = $false; $Look.dead = $true; $Look.finallyDead = $true; $Look.hp = -200 }
# Due for its revival, tried by the game in the evening, and left dead by the attempt.
function Set-Refused($Record, $Row, [string]$Unit) {
    $try = (Logged $Record $Row.id 'try' $Unit)[0]; Set-Unmarked $Record $Row $Unit; $try.k = 'try'; $try.left = ConvertFrom-Json (ConvertTo-Json $try.is); $try.done = $try.n
    foreach ($call in Logged $Record $Row.id 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq $Unit) { $one.resurrectOnRest = 1 } } }
}
# The game's choice of one unit, in the evening's call.
function Asked($Record, [string]$Step, [string]$Unit) { return @((Logged $Record $Step 'recover')[0].roster | Where-Object { $_.unit -ceq $Unit })[0] }
# A curse, fatigue and a carried disease: only the last outlives a death, only the curse a night of the living.
$curse = 'caae9592917719a41b601b678a8e6ddf'; $tired = 'e6f2fc5d73d88064583cb828801212f4'; $carries = 'd97e60ae53bb37742beb787678cb9552'
# A record of the plan as a world without fault would write it.
function New-Record([string]$Name) {
    $plan = Read-Plan $Name; $frame = 100; $n = 0; $time = 1000.0
    $units = [ordered]@{ owner = [ordered]@{ id = 'id-owner' }; ownerMount = [ordered]@{ id = 'id-ownerMount'; blueprint = '4016c7db400ab721ff125aef9e65e202' }; main = [ordered]@{ id = 'id-main' } }
    foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $units[$actor] = [ordered]@{ id = "id-$actor" }; $units[$actor + 'Mount'] = [ordered]@{ id = "id-${actor}Mount"; blueprint = $script:KmcPlanMounts[[string]$plan.actors.$actor.mount][1]; size = $(switch ([string]$plan.actors.$actor.mount) { 'Horse' { 'Large' } 'Leopard' { 'Small' } default { 'Medium' } }) } }
    # The size an animal is bound with is of its owner's first level; what a look finds later has the lasting growth of the level the plan gives.
    $sizes = @{}; foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $kind = [string]$plan.actors.$actor.mount; $sizes[$actor + 'Mount'] = $(if ($kind -ceq 'Leopard') { if ($plan.actors.$actor.level -ge 4) { 'Medium' } else { 'Small' } } elseif ($kind -ceq 'Horse' -or ($kind -cne 'RidingDog' -and $plan.actors.$actor.level -ge 7)) { 'Large' } else { 'Medium' }) }; $sizes['ownerMount'] = 'Large'
    $script:first = @($plan.steps | Where-Object { [string]$_.do -ceq 'retrain' } | ForEach-Object { [string]$_.actor + 'Mount' })
    $actors = [ordered]@{}; foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $kind = Get-KmcPlanField $plan.actors.$actor 'archetype'; $actors[$actor] = [ordered]@{ sheet = [ordered]@{ archetypes = @($(if ($kind) { 'GendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b' })) } } }
    # The companion a plan gives a retrained Fighter by the game's own companion feature.
    foreach ($step in $plan.steps) { $gift = @{ 'e992949eba096644784592dc7f51a5c7' = 'ef4e6551044872b4cb99dff10f707971'; 'f9ef7717531f5914a9b6ecacfad63f46' = 'f9df16ffd0c8cec4d99a0ae6f025a3f8' }[[string](Get-KmcPlanField $step 'fact')]; if ($gift) { $units[[string]$step.unit + 'Mount'].blueprint = $gift; $sizes[[string]$step.unit + 'Mount'] = 'Medium' } }
    $names = @($units.Keys); $names_ = @{}; $lives = @{}; $events = New-Object 'System.Collections.Generic.List[object]'; $steps = @(); $permanent = $true; $ridden = @{}; $pairs = 0
    $seated = @{}; $lost = @(); $turnBased = $false; $round = 0; $door = $false; $doored = @(); $levels = @{}; $ails = @{}; $hurt = @{}; foreach ($unit in $names) { $lives[$unit] = 'up'; $ails[$unit] = @(); $levels[$unit] = 3 }; $script:log = New-Object 'System.Collections.Generic.List[object]'
    function Life([string]$Unit, [string]$State, [int]$Hp = 30) {
        $up = $State -ceq 'up'; if ($hurt.ContainsKey($Unit)) { $Hp = $hurt[$Unit] }; $pet = $Unit -clike '*Mount'; $master = $(if ($pet) { 'id-' + ($Unit -creplace 'Mount$', '') } else { $null })
        return [ordered]@{ n = $script:log.Count; isPet = $pet; party = $true; listed = $true; awake = $up; nonLethal = 0; constitution = 14; negativeLevels = 0; conditions = @($(if (-not $up) { 'Unconscious' }; if ($doored -ccontains $Unit) { 'DeathDoor' })); generation = $seated[($Unit -creplace 'Mount$', '')]
            frame = $script:f; seconds = $script:t; id = (Id $Unit); blueprint = $(if ($pet) { $units[$Unit].blueprint } else { 'person' }); name = $Unit; customName = $names_[$Unit]; portrait = $null
            life = $(if ($up) { 'Conscious' } else { 'Dead' }); conscious = $up; dead = -not $up; finallyDead = ($State -ceq 'gone'); deathDoor = ($doored -ccontains $Unit); resurrectOnRest = $(if ($Unit -clike 's-*') { 0 } else { 1 }); forceKill = $false
            hp = $(if ($up) { $Hp } else { -200 }); damage = $(if ($up) { 30 - $Hp } else { 230 }); maxHp = 30; attributeDamage = 0; attributeDrain = 0; controllable = $up; inGame = $true; inState = $true; hidden = $false; view = $true
            at = @(0.0, 0.0, 0.0); level = $levels[$Unit]; experience = $(if ($levels[$Unit] -eq 4) { 9000 } else { 5000 }); master = $master; pet = $(if (-not $pet -and $Unit -cne 'main' -and $Unit -cnotlike 's-*' -and $lost -cnotcontains "${Unit}Mount") { Id "${Unit}Mount" } else { $null }); petsOfMaster = $(if ($pet) { @(Id $Unit) } else { $null })
            features = @('one:1','two:2') + @($(if (-not $pet -and $Unit -cne 'main') { "1670990255e4fe948a863bafd5dbda5d:$($levels[$Unit])" })) + @($(if ($pet -and $levels[$Unit] -eq 4) { $(if ($units[$Unit].blueprint -ceq '4016c7db400ab721ff125aef9e65e202') { '98e651899e6278d938de77af1d69bd32:1' } else { 'e31d6f08a95c47b2b8c4f27a6d10e5c7:1' }) })); buffs = @($ails[$Unit]); equipment = @() }
    }
    function All([int]$Hp = 30) { $rows = [ordered]@{}; foreach ($unit in $names) { if ($lost -cnotcontains $unit) { $rows[$unit] = Life $unit $lives[$unit] $Hp } }; return $rows }   # whom an owner has lost is no unit of the plan any more
    function Event([string]$Kind, [hashtable]$With) { $script:n++; $row = [ordered]@{ n = $script:n; f = $script:f; k = $Kind; step = [string]$step.id }; foreach ($key in $With.Keys) { $row[$key] = $With[$key] }; $events.Add($row) }
    $unranked = @(foreach ($step in $plan.steps) { if ([string](Get-KmcPlanField $step 'fact') -cin 'e992949eba096644784592dc7f51a5c7','f9ef7717531f5914a9b6ecacfad63f46') { $levels[[string]$step.unit + 'Mount'] = 0; [string]$step.unit + 'Mount' } })
    $script:f = $frame; $script:n = $n; $script:t = $time
    $fresh = $null
    # The companion rank as the driver reads it, of a level 3 owner unless another level of a retraining is named.
    function Ranked([string]$Owner, [string]$Pet, [int]$Level = 3) { return [ordered]@{ frame = $script:f; owner = "id-$Owner"; level = $Level; experience = 5000; rank = $Level; source = 'a' * 32; givers = @([ordered]@{ progression = 'a' * 32; levels = @(1..20) }); grants = @('b' * 32); due = @(0,2,3,3)[$Level]; pet = $Pet; petLevel = 3; petExperience = 5000; petNext = 9000 } }
    # One unit's row in a step inside a fight: where it is, and what it has spent of its standard, move and swift action.
    function Spent([string]$Unit, [double]$At, $Actions) { return [ordered]@{ unit = $Unit; at = @($At, 0.0, 0.0); combat = $true; life = 'Conscious'; actions = @($Actions) } }
    foreach ($step in $plan.steps) {
        if ([string]$step.do -cne 'observe') { $fresh = $null }
        $script:stepId = [string]$step.id; $script:f += 10; $script:t += 1; $from = $script:f; $result = [ordered]@{}; $before = @(); $after = @()
        $dies = $(if (Get-KmcPlanField $step 'kills') { [string]$(if ($step.do -ceq 'inject') { $step.unit } else { $step.target }) })
        switch ([string]$step.do) {
            'policy' { $permanent = [string]$step.death -ceq 'permanent'; $door = [string]$step.death -ceq 'door'; $result.policy = [ordered]@{ effective = [ordered]@{ trueDeath = ($permanent -or $door); deathDoorCondition = $door } } }
            'travel' { $result.before = All; foreach ($grown in $unranked) { $levels[$grown] = 3; $null = Log 'rest' @{ unit = $grown; id = (Id $grown); is = (Life $grown 'up') } }; $unranked = @(); $result.after = All }
            'levelUp' { foreach ($unit in [string]$step.actor, ([string]$step.actor + 'Mount')) { $levels[$unit] = [int]$step.to }; $grown = [string]$step.actor + 'Mount'; $null = Log 'rest' @{ unit = $grown; id = (Id $grown); is = (Life $grown $lives[$grown]) } }
            'rename' { $names_[[string]$step.unit] = [string]$step.name }
            'observe' { if (Get-KmcPlanField $step 'ability') { $result.targets = @(foreach ($unit in $step.units) { ,@([string]$unit, $false, ([string]$unit -ceq 'second')) }) } else { $result.life = All; if ($fresh) { $result.life[$fresh].awake = $false }; if (Get-KmcPlanField $step 'others') { $result.others = @(foreach ($unit in $lost) { $one = Life $unit $lives[$unit]; $one.master = $null; $one.petsOfMaster = $null; $one }) } }; $result.units = @(foreach ($unit in $step.units) { [ordered]@{ unit = [string]$unit; size = $(if ($sizes.ContainsKey([string]$unit)) { $sizes[[string]$unit] } else { 'Medium' }) } }) }
            'save' {
                $result.lives = All; $away = $lives['riderMount'] -cne 'up'; $big = $(if ($Name -clike '*-ridingdog-*') { 'Medium' } else { 'Large' })
                $man = [ordered]@{ id = 'id-rider'; name = 'Rider'; customName = $null; blueprint = 'b' * 32; size = 'Medium'; originalSize = 'Medium'; level = 3; hp = 30; conscious = $true; dead = $false; inGame = $true }
                $pet = [ordered]@{ id = 'id-riderMount'; name = 'Pet'; customName = $names_['riderMount']; blueprint = $units['riderMount'].blueprint; size = $big; originalSize = $big; level = 3; hp = 30; conscious = -not $away; dead = $away; inGame = $true }
                $state = [ordered]@{ rider = $man; mount = $pet; mounted = $false; activePair = $false; pairId = $null; pairRider = $null; pairMount = $null; profile = 'some-seat-v1'; petOfRider = 'id-riderMount'; masterOfMount = 'id-rider'; inCombat = $false; paused = $false; mode = 'Default'; gameSeconds = $script:t }
                $result.atSave = $state; $result.committed = $state
                $result.saved = [ordered]@{ riderId = 'id-rider'; mountId = 'id-riderMount'; profile = 'recovery'; pairId = $null; riderSize = 'Medium'; mountSize = $big; mounted = $false; gameSeconds = $script:t; manual = [ordered]@{ fileName = 'Manual_2_KMC_RECOVERY.zks'; internalName = 'KMC_RECOVERY'; gameId = 'game'; gameName = 'x'; area = 'c' * 32; sha256 = 'd' * 64; length = 1000 } }
            }
            'mount' {
                if (Get-KmcPlanField $step 'refuse') { $idle = [ordered]@{ rider = @(0.0, 0.0, 0.0); mount = @(0.0, 0.0, 0.0) }; $result.clicked = $false; $result.ordered = $false; $result.mounted = $false; $result.had = $idle; $result.has = $idle; $result.reason = 'Rider and Horse must both be alive and conscious.'; $result.counted = [ordered]@{ shells = 0; bindings = 0; requests = 0; accepted = 0; rejected = 0; refused = 1 }; break }
                $pairs++; $seated[[string]$step.actor] = $pairs; $result.pair = [ordered]@{ id = [guid]::NewGuid().ToString(); generation = $pairs; rider = 'id-' + $step.actor; mount = 'id-' + $step.actor + 'Mount' } }
            'dismount' { $result.dismounted = $true; $seated.Remove([string]$step.actor) }
            'mode' { $turnBased = [bool]$step.turnBased }
            'spawn' { if ($turnBased) { $round = 0; $roll = 30; foreach ($unit in $names) { $roll--; Event 'init' @{ by = $unit; result = $roll } } } }
            'cast' { $called = [string]$step.as; $names = @($names) + $called; $lives[$called] = 'up'; $ails[$called] = @(); $levels[$called] = 1; $units[$called] = [ordered]@{ id = "id-$called"; blueprint = 'creature' }; $result.summoned = Life $called 'up'; $result.summoner = "id-$($step.actor)" }
            'retrain' { $result.rankBefore = Ranked ([string]$step.actor) (Id ([string]$step.actor + 'Mount'))
                 $new = [string]$step.actor + 'Mount'; $lives[$new] = 'up'; $result.before = [ordered]@{ archetypes = @() }; $was = Id $new; $script:first = @($script:first | Where-Object { $_ -cne $new }); $result.mount = @($was, (Id $new)); $result.commits = @(foreach ($level in 1..3) { Ranked ([string]$step.actor) (Id $new) $level }); $result.rankAfter = Ranked ([string]$step.actor) (Id $new); $fresh = $new   # not yet on the game's list of the awake
                $result.sheet = [ordered]@{ archetypes = @($(if (Get-KmcPlanField $step 'archetype') { 'GendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b' })) } }
            'move' { if ($turnBased -and $round) {
                    # One ground order inside the pair's turn: the animal's own move action, and nothing of its rider's.
                    $pet = [string]$step.actor + 'Mount'; $before = @((Spent ([string]$step.actor) 0 @(0.0, 0.0, 0.0)), (Spent $pet 0 @(0.0, 0.0, 0.0))); $after = @((Spent ([string]$step.actor) 4 @(0.0, 0.0, 0.0)), (Spent $pet 4 @(0.0, 3.0, 0.0)))
                    foreach ($phase in 'start','act','end') { Event 'command' @{ unit = $pet; phase = $phase; command = 70; type = 'UnitMoveTo'; result = 'Success'; turn = @($round, [string]$step.actor, 1.0) } }; $result.gap = 0.1; $result.orders = 1; $result.walks = @(,@(,@(4.1, 0, 0, 40, 40))); break }
                foreach ($unit in [string]$step.actor, ([string]$step.actor + 'Mount')) { $before += [ordered]@{ unit = $unit; at = @(0.0, 0.0, 0.0) }; $after += [ordered]@{ unit = $unit; at = @(7.0, 0.0, 0.0) } } }
            'remove' { if (-not $permanent) { foreach ($unit in $names) { if ($lives[$unit] -ceq 'dead') { $lives[$unit] = 'up'; Event 'life' @{ unit = $unit; state = 'Conscious'; hp = 3 }; $null = Log 'life' @{ unit = $unit; id = "id-$unit"; state = 'Conscious'; was = 'Dead' } } } } }
            'wait' { if ([string]$step.for -ceq 'turn') {
                # A whole round in the order of the rolls; a ridden animal begins with its rider, whoever is seated or not.
                $round++; $turnOf = [string]$step.unit; $rides = $seated.ContainsKey($turnOf)
                foreach ($unit in $names) { if ($rides -and $unit -ceq "${turnOf}Mount" -or ($rides -and $unit -cne $turnOf -and $lives[$unit] -cne 'up')) { continue }; if (-not $rides -and $unit -cne $turnOf) { continue }; $script:f++
                    Event 'turn' @{ unit = $unit; phase = 'start'; turn = @($round, $unit, 1.0) }; if ($rides -and $unit -ceq $turnOf) { Event 'turn' @{ unit = "${turnOf}Mount"; phase = 'start'; turn = @($round, $unit, 1.0) } } }
                if ($names -cnotcontains $turnOf) { $script:f++; Event 'turn' @{ unit = $turnOf; phase = 'start'; turn = @($round, $turnOf, 1.0) } } } }
            'inject' { if (Get-KmcPlanField $step 'remove') { $gone = [string]$step.unit + 'Mount'; if ($lives[$gone] -ceq 'gone') { $lost += $gone; $result.released = "id-$gone"; $result.stays = $true } }
                if (@('fact','condition' | Where-Object { Get-KmcPlanField $step $_ }).Count) { $result.injected = $true }; $gift = [string](Get-KmcPlanField $step 'fact'); if ($gift -cin $curse, $tired, $carries) { $ails[[string]$step.unit] += $gift }; if ([string]$step.id -ceq 'collapse') { Event 'life' @{ unit = 'riderMount'; state = 'Unconscious'; hp = -5 }; $null = Log 'life' @{ unit = 'riderMount'; id = 'id-riderMount'; state = 'Unconscious'; was = 'Conscious' }; $null = Log 'life' @{ unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Unconscious' } } }
            'attack' {
                if ($turnBased -and $round -and [string]$step.actor -cnotlike 't-*') {
                    # One standard action from the saddle, inside the pair's turn: one order, one swing, one act.
                    $who = [string]$step.actor; $pet = "${who}Mount"; $now = @($round, $who, 1.0); $same = @{ unit = $who; to = [string]$step.target; command = 71; type = 'MountedPairAttackCommand'; free = $false; action = 'Standard'; turn = $now; t = 1.0 }
                    $before = @((Spent $who 4 @(0.0, 0.0, 0.0)), (Spent $pet 4 @(0.0, 0.0, 0.0))); $after = @((Spent $who 4 @(6.0, 0.0, 0.0)), (Spent $pet 4 @(0.0, 0.0, 0.0))); $result.acted = $true; $result.order = 71
                    Event 'command' ($same + @{ phase = 'start' }); Event 'attack' @{ by = $who; to = [string]$step.target; order = 71; number = 0; full = $false; charge = $false; opportunity = $false; turn = $now; t = 1.0; standing = [ordered]@{ $who = @(1, 1, 0.0, 0.0, 0.0) } }; Event 'command' ($same + @{ phase = 'act'; paid = @(6.0, 0.0, 0.0) }); break }
                Event 'roll' @{ by = [string]$step.actor; to = [string]$step.target; id = 500 + $script:n; hit = $true }
                Event 'deal' @{ by = [string]$step.actor; to = [string]$step.target; roll = 499 + $script:n; damage = 120; fake = $false }
            }
            'camp' {
                $result.at = [string]$step.at; $result.area = $(if ($step.at -ceq 'field') { '15204920895b4c54a9ac88c58cff10bf' } else { 'ead426a6c23d39548a670ee515d77df4' })
                $script:f++; $result.gameHoursBefore = 10.0; $result.gameHoursAfter = 18.5; $result.from = $script:log.Count; $result.before = All; $script:f += 100
                if (Get-KmcPlanField $step 'cancel') {
                    $result.phases = @(@(($script:f - 50), 'Rest/None/CampPreparing/False'), @($script:f, 'Default/None/None/False')); $result.window = [ordered]@{ startsRest = $true }; $result.closed = 1; $result.cancelled = $true; $result.rations = [ordered]@{ needed = 6; had = 0; before = 6; after = 6 }
                    $end = Log 'finished' @{ result = 'Unknown'; succeeded = $false; applied = $false; skipped = $false; nightEncounter = $false; huntingEncounter = $false; special = $null }; $result.to = $script:log.Count; $result.gameHoursAfter = 10.1
                    $script:f += 60; $result.after = All; $script:f += 200; $script:t += 6.1; $result.later = All; $result.autosave = [ordered]@{ before = $true; during = $false; restored = $true }; break }
                if ($step.at -ceq 'field') {
                    foreach ($unit in $names) { if ($unit -cnotlike '*Mount') { $walk = 900 + $script:n; foreach ($phase in 'start','act','end') { Event 'command' @{ unit = $unit; phase = $phase; command = $walk; type = 'UnitApproachCamp'; action = 'Move'; free = $false; result = $(if ($phase -ceq 'start') { 'None' } else { 'Success' }); paid = @(0.0, 0.0, 0.0) } } } }
                    Log-Recovery @($names | Where-Object { $_ -cnotlike 's-*' }) $lives 'Camp' $false $null
                    $result.evening = All 1; $result.healedByParty = @($names); foreach ($unit in $names) { if ($unit -cnotlike '*Mount') { $result.evening[$unit] = Life $unit 'up' } }
                    $doored = @(); foreach ($unit in $names) { $ails[$unit] = @($ails[$unit] | Where-Object { $_ -cne $tired -and ($_ -cne $curse -or $unit -cnotlike '*Mount') }) }
                    $script:f += 100; $result.phases = @(@(($script:f - 150), 'Rest/None/CampPreparing/False'), @($script:f, 'Rest/Sleep/CampProcess/False')); Log-Night @($names | Where-Object { $_ -cnotlike 's-*' }) $lives 'Sleep' $false; $script:f += 5; Log-End
                    $result.window = [ordered]@{ startsRest = $true }; $result.rations = [ordered]@{ needed = 6; had = 0; before = 6; after = 0 }
                } else {
                    # As a real run recorded it: the scene starts the rest and is over, the night comes a frame later, and the rest ends itself.
                    $scene = Log 'scene' @{ phase = 'Manage'; scripted = $false; immediate = $false }; $scene.done = $script:log.Count; $script:f++; Log-Night $names $lives 'Sleep' $true; $script:f += 2; Log-End; $result.phases = @(); $result.scene = $true
                }
                $result.to = $script:log.Count
                foreach ($unit in @($hurt.Keys)) { $hurt[$unit] += $levels[$unit] }; $script:f += 60; $script:t += 30600; $result.after = All; $script:f += 200; $script:t += 6.1; $result.later = All; foreach ($unit in @($names | Where-Object { $_ -clike 's-*' })) { $result.after[$unit] = [ordered]@{ missing = $true; n = 1; frame = $script:f; id = "id-$unit" }; $result.later[$unit] = $result.after[$unit] }; $result.autosave = [ordered]@{ before = $true; during = $false; restored = $true }
            }
        }
        if ([string]$step.do -ceq 'inject' -and -not $dies -and [string]$step.unit -cnotlike '*Mount' -and (Get-KmcPlanField $step 'damage')) {
            # Out of a fight the game puts them up in the same moment, with a hit point for each level.
            $down = [string]$step.unit; $low = Life $down 'up'; $low.life = 'Unconscious'; $low.conscious = $false; $low.hp = -3; $hurt[$down] = $levels[$down]
            $null = Log 'life' @{ unit = $down; id = (Id $down); is = $low; state = 'Unconscious'; was = 'Conscious' }; $null = Log 'life' @{ unit = $down; id = (Id $down); is = (Life $down 'up'); state = 'Conscious'; was = 'Unconscious' }
        }
        if ($dies) {
            $both = @(@(($dies -creplace 'Mount$', ''), $dies) | Select-Object -Unique); $seated.Remove($both[0]); $result.hurt = [ordered]@{}; foreach ($unit in $both) { $result.hurt[$unit] = Life $unit $lives[$unit] }
            $ails[$dies] = @($ails[$dies] | Where-Object { $_ -ceq $carries })  # The game ends every other buff with a death.
            $final = $permanent -or $dies -clike 's-*' -or ($door -and $doored -ccontains $dies); if ($door -and -not $final) { $doored += $dies }
            $lives[$dies] = $(if ($final) { 'gone' } else { 'dead' }); Log-Death $dies $final; Event 'life' @{ unit = $dies; state = 'Dead'; hp = -200 }; $result.killed = Life $dies $lives[$dies]
            $result.left = [ordered]@{}; foreach ($unit in $both) { $result.left[$unit] = Life $unit $lives[$unit] }
        }
        if (Get-KmcPlanField $step 'unseats') {
            $rider = ([string]$(if ($step.do -ceq 'inject') { $step.unit } else { $step.target })) -creplace 'Mount$', ''; $die = @($step.dice | Where-Object { $_.roll -ceq 'skill' })[0].values[0]
            Event 'skill' @{ by = $rider; stat = 'SkillMobility'; dc = 15; passed = ($die -ge 15) }
            if ($die -lt 15) { Event 'deal' @{ by = $rider; to = $rider; roll = 0; damage = 3; fake = $false } }
            $result.unseated = $true
        }
        $script:f += 5; $steps += [ordered]@{ id = [string]$step.id; do = [string]$step.do; f = $from; before = $before; result = $result; after = $after; done = [ordered]@{ f = $script:f } }
    }
    return ConvertTo-Json -Depth 20 -Compress -InputObject ([ordered]@{ units = $units; actors = $actors; steps = $steps; events = $events.ToArray(); party = @($names | Where-Object { $_ -cnotlike 's-*' }); life = (Lives-Record) })
}
# The plan's own assertions on one record: the reasons of the cases that fail.
function Judge([string]$Name, [string]$Record, [scriptblock]$Edit) {
    $run = ConvertFrom-Json -InputObject $Record; $run | Add-Member plan (Read-Plan $Name); if ($Edit) { $null = . $Edit $run }
    $script:said = @(); $script:ran = @()
    function Case([string]$Case, [scriptblock]$Body) { $script:ran += $Case; try { $null = & $Body } catch { $script:said += $_.Exception.Message } }
    . (Join-Path $plans "$Name.assert.ps1") $run
    return ,$script:said
}
function Row($Run, [string]$Id) { return @($Run.steps | Where-Object { $_.id -ceq $Id })[0] }
$records = @{}
foreach ($name in 'recovery-mammoth-ridden','recovery-bear-ridden','recovery-elk-ridden','recovery-leopard-ridden','recovery-dog-ridden','recovery-olegs-fight','recovery-druid-fight','recovery-door-fight','recovery-next-fight','recovery-former-summon','recovery-horse-newsave','recovery-horse','recovery-ridingdog','recovery-olegs','recovery-rise','recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave','recovery-mammoth-wolf','recovery-bear-boar','recovery-elk-smilodon','recovery-leopard-monitorlizard','recovery-druid-ranger','recovery-wolf-centipede','recovery-conditions','recovery-gendarme','recovery-gendarme-dead','recovery-turns','recovery-spells','recovery-door','recovery-rider') {
    Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument (Read-Plan $name) })) "${name}: the plan is accepted$(' ' + (Reason { Assert-KmcCavalierPlanDocument (Read-Plan $name) }))"
    $records[$name] = New-Record $name; $why = Judge $name $records[$name] $null
    Check ($why.Count -eq 0 -and ($script:ran -join '|') -ceq (@((Read-Plan $name).cases) -join '|')) "${name}: a right record passes every declared case$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
}
# One fault each. The field is 'recovery-horse' unless named.
$dead = { param($r, $u) Set-Unmarked $r.life (Row $r 'camp') $u }
foreach ($case in @(
    @('the defect itself: the Dog is brought back and the chosen Horse stays dead','*riderMount back 0 times*still lies dead; the game skipped it, because it carries no mark*',{ param($r) & $dead $r 'riderMount' }),
    @('only the Horse of the earlier save stays dead','*ownerMount back 0 times*still lies dead*',{ param($r) & $dead $r 'ownerMount' }),
    @('another animal in the place of the Horse','*the chosen Horse is*',{ param($r) (Row $r 'alive').result.life.riderMount.blueprint = 'e7aa96d15a45238438ae4cfb476f6bb9' }),
    @('another animal as the stock control','*the stock control is*',{ param($r) (Row $r 'alive').result.life.secondMount.blueprint = '4016c7db400ab721ff125aef9e65e202' }),
    @('a Horse that got up after the fight, before the rest','*riderMount at the start of camp does not lie finally dead*',{ param($r) $l = (Row $r 'camp').result.before.riderMount; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true; $l.life = 'Conscious' }),
    @('a revival between the fight and the rest that the looks missed','*was brought back before camp (life in quiet*',{ param($r) $row = (Logged $r.life 'blow-owner' 'life' 'ownerMount')[-1]; Put $r.life $r.steps $row.n @{ k = 'life'; step = 'quiet'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Dead' } }),
    @('a revival and a second death before the rest','*was brought back before camp*',{ param($r) $at = (Logged $r.life 'blow-owner' 'life' 'ownerMount')[-1].n; Put $r.life $r.steps $at @{ k = 'life'; step = 'quiet'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Dead'; was = 'Conscious' }; Put $r.life $r.steps $at @{ k = 'life'; step = 'quiet'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Dead' } }),
    @('a second death in the very step of the first','*2 deaths of riderMount in blow*',{ param($r) $at = (Logged $r.life 'blow' 'life' 'riderMount')[-1].n; Put $r.life $r.steps $at @{ k = 'life'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Dead'; was = 'Conscious' }; Put $r.life $r.steps $at @{ k = 'life'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Dead' } }),
    @('a revival in the frame in which the rest began','*was brought back before camp (life in camp*',{ param($r) $c = Row $r 'camp'; Put $r.life $r.steps $c.result.from @{ k = 'life'; step = 'camp'; f = $c.result.before.riderMount.frame; unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Dead' }; $c.result.from-- }),
    @('another resurrection while the camp was prepared','*was brought back before camp (resurrected in camp*',{ param($r) $c = Row $r 'camp'; Mute $r.life 'camp' @('try','resurrected') 'riderMount'; Put $r.life $r.steps $c.result.from @{ k = 'resurrected'; step = 'camp'; f = $c.f; unit = 'riderMount'; id = 'id-riderMount' }; $c.result.from-- }),
    @('a revival outside the game''s own recovery call','*does not belong to camp*',{ param($r) (Logged $r.life 'camp' 'resurrected' 'riderMount')[0].recovery = $null }),
    @('a revival that the game had no mark for','*no reason of its own*',{ param($r) foreach ($call in Logged $r.life 'camp' 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq 'riderMount') { $one.resurrectOnRest = 0 } } } }),
    @('a Horse the game''s roster does not hold','*still lies dead; the game''s roster does not hold it*',{ param($r) & $dead $r 'riderMount'; foreach ($call in Logged $r.life 'camp' 'recover') { $call.roster = @($call.roster | Where-Object { $_.unit -cne 'riderMount' }) } }),
    @('a marked Horse that the game never tried to bring back','*still lies dead; the game had every reason to bring it back and never tried*',{ param($r) & $dead $r 'riderMount'; foreach ($call in Logged $r.life 'camp' 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq 'riderMount') { $one.resurrectOnRest = 1 } } } }),
    @('a revival that was tried and left the Horse dead','*still lies dead; the game tried to bring it back, and the attempt left it dead*',{ param($r) Set-Refused $r.life (Row $r 'camp') 'riderMount' }),
    @('a revival that was tried and broke off','*still lies dead; the game tried to bring it back, and the attempt never came to its end*',{ param($r) Set-Refused $r.life (Row $r 'camp') 'riderMount'; (Logged $r.life 'camp' 'try' 'riderMount')[0].done = $null }),
    @('a revival that was tried on another animal','*still lies dead; the game had every reason to bring it back and never tried*',{ param($r) Set-Refused $r.life (Row $r 'camp') 'riderMount'; (Logged $r.life 'camp' 'try' 'riderMount')[0].id = 'id-other' }),
    @('a revival that was tried outside this rest''s call','*still lies dead; the game had every reason to bring it back and never tried*',{ param($r) Set-Refused $r.life (Row $r 'camp') 'riderMount'; (Logged $r.life 'camp' 'try' 'riderMount')[0].recovery = $null }),
    @('the rest of another route than the declared one','*a rest at ''olegs'', which the plan does not declare*',{ param($r) $c = (Row $r 'camp').result; $c.at = 'olegs'; $c.area = 'ead426a6c23d39548a670ee515d77df4' }),
    @('a rest whose calls came after its step had ended','*of camp lies outside its step*',{ param($r) $c = Row $r 'camp'; $c.done.f = $c.f }),
    @('a rest whose looks came after its step had ended','*The look ''later'' of camp at * lies outside its step*',{ param($r) $c = Row $r 'camp'; $c.done.f = $c.result.after.rider.frame }),
    @('a rest that does not say when it ended','*does not say when it ended*',{ param($r) (Row $r 'camp').done = $null }),
    @('an owner who did not know the Horse at the start of the rest alone','*The start of camp finds an owner who does not know riderMount*',{ param($r) (Row $r 'camp').result.before.rider.pet = $null }),
    @('an owner who did not know the Horse in the game''s choice alone','*The game''s choice in camp (row *) finds an owner who does not know riderMount*',{ param($r) (Asked $r.life 'camp' 'riderMount').other.pet = $null }),
    @('the same when the Horse was then passed over','*The game''s choice in camp (row *) finds an owner who does not know riderMount*',{ param($r) & $dead $r 'riderMount'; (Asked $r.life 'camp' 'riderMount').other.pet = $null }),
    @('an owner who lay in the game''s choice alone','*The game''s choice in camp (row *) finds the owner of riderMount Unconscious*',{ param($r) $o = (Asked $r.life 'camp' 'riderMount').other; $o.conscious = $false; $o.life = 'Unconscious' }),
    @('a choice of the game without a look at the Horse','*The game''s choice in camp (row *) does not show riderMount*',{ param($r) (Asked $r.life 'camp' 'riderMount').is = $null }),
    @('a choice of the game without a look at its owner','*The game''s choice in camp (row *) does not show rider.*',{ param($r) (Asked $r.life 'camp' 'riderMount').other = $null }),
    @('a look at the Horse that failed inside the attempt','*The attempt in camp could not read riderMount: broken*',{ param($r) (Logged $r.life 'camp' 'try' 'riderMount')[0].is = [pscustomobject]@{ id = 'id-riderMount'; fault = 'broken' } }),
    @('a look at the owner that failed inside the revival','*The revival in camp could not read rider: broken*',{ param($r) (Logged $r.life 'camp' 'resurrected' 'riderMount')[0].other = [pscustomobject]@{ id = 'id-rider'; fault = 'broken' } }),
    @('a failed attempt whose owner had lost the Horse in that moment','*The attempt in camp finds an owner who does not know riderMount*',{ param($r) Set-Refused $r.life (Row $r 'camp') 'riderMount'; (Logged $r.life 'camp' 'try' 'riderMount')[0].other.pet = $null }),
    @('a failed attempt whose Horse could not be read','*The attempt in camp could not read riderMount: broken*',{ param($r) Set-Refused $r.life (Row $r 'camp') 'riderMount'; (Logged $r.life 'camp' 'try' 'riderMount')[0].is = [pscustomobject]@{ id = 'id-riderMount'; fault = 'broken' } }),
    @('a failed attempt whose owner could not be read','*The attempt in camp could not read rider: broken*',{ param($r) Set-Refused $r.life (Row $r 'camp') 'riderMount'; (Logged $r.life 'camp' 'try' 'riderMount')[0].other = [pscustomobject]@{ id = 'id-rider'; fault = 'broken' } }),
    @('a failed attempt without a look at the owner','*The attempt in camp does not show rider.*',{ param($r) Set-Refused $r.life (Row $r 'camp') 'riderMount'; (Logged $r.life 'camp' 'try' 'riderMount')[0].other = $null }),
    @('a revival that left the final death','*does not show the end of the death of riderMount*',{ param($r) (Logged $r.life 'camp' 'try' 'riderMount')[0].left.finallyDead = $true }),
    @('a revival that gave no hit point','*does not show the end of the death of riderMount*',{ param($r) (Logged $r.life 'camp' 'try' 'riderMount')[0].left.hp = 0 }),
    @('a revival whose life state never followed','*The recovery in camp ended with riderMount Dead*',{ param($r) $e = @((Logged $r.life 'camp' 'recover')[0].ended | Where-Object { $_.unit -ceq 'riderMount' })[0].is; $e.life = 'Dead'; $e.dead = $true; $e.conscious = $false }),
    @('a second death inside the same call','*The recovery in camp ended with riderMount Dead, with -200*',{ param($r) Set-Gone @((Logged $r.life 'camp' 'recover')[0].ended | Where-Object { $_.unit -ceq 'riderMount' })[0].is }),
    @('a recovery call that does not show its end','*The recovery in camp does not show riderMount at its end*',{ param($r) (Logged $r.life 'camp' 'recover')[0].ended = @() }),
    @('an attempt whose end was not seen','*The attempt in camp does not show the end of the death of riderMount*',{ param($r) (Logged $r.life 'camp' 'try' 'riderMount')[0].left = $null }),
    @('another owner beside the Horse in the night','*The night of camp shows another than rider*',{ param($r) @(Logged $r.life 'camp' 'rest' 'riderMount')[-1].other.id = 'id-owner' }),
    @('a look that failed at the death itself','*The death in blow (row *) could not read riderMount: broken*',{ param($r) (Logged $r.life 'blow' 'life' 'riderMount')[-1].is = [pscustomobject]@{ id = 'id-riderMount'; fault = 'broken' } }),
    @('an undeclared death','*main died in quiet, which declares no death*',{ param($r) Put $r.life $r.steps (Logged $r.life 'blow-owner' 'life' 'ownerMount')[-1].n @{ k = 'life'; step = 'quiet'; unit = 'main'; id = 'id-main'; state = 'Dead'; was = 'Conscious' } }),
    @('a member of the party who lies at the start of the rest','*main is Dead at the start of camp*',{ param($r) $l = (Row $r 'camp').result.before.main; $l.life = 'Dead'; $l.conscious = $false; $l.dead = $true }),
    @('a Horse that is gone from the world','*finds riderMount gone from the world*',{ param($r) $a = (Row $r 'camp').result.after; $a.riderMount = [pscustomobject]@{ missing = $true; n = 1; frame = $a.rider.frame; id = 'id-riderMount' } }),
    @('an owner who does not know the Horse any more','*does not know it any more*',{ param($r) (Row $r 'woke').result.life.rider.pet = $null }),
    @('an owner who lies beside the Horse','*has an owner who is Unconscious*',{ param($r) $l = (Row $r 'woke').result.life.rider; $l.life = 'Unconscious'; $l.conscious = $false }),
    @('a Horse outside the party''s characters','*not among the party''s characters*',{ param($r) (Row $r 'woke').result.life.riderMount.listed = $false }),
    @('a Horse that lives and cannot act','*lives but cannot act (Paralyzed*',{ param($r) (Row $r 'woke').result.life.riderMount.conditions = @('Paralyzed') }),
    @('a Horse that lives asleep to the game','*lives but cannot act (*awake: False*',{ param($r) (Row $r 'camp').result.later.riderMount.awake = $false }),
    @('a Horse that woke sickened','*not as well as it was: Sickened*',{ param($r) (Row $r 'woke').result.life.riderMount.conditions = @('Sickened') }),
    @('a negative level that a night would have ended','*1 negative levels*',{ param($r) (Row $r 'camp').result.after.riderMount.negativeLevels = 1 }),
    @('no record of the lives','*no record of the lives*',{ param($r) $r.life = $null }),
    @('a record of the lives that was cut','*cut or faulted*',{ param($r) $r.life.overflow = $true }),
    @('a record of the lives with a row missing','*out of order at row*',{ param($r) $r.life.rows = @($r.life.rows | Where-Object { $_.n -ne 3 }) }),
    @('a plan that heals the Horse before the rest','*touched riderMount between*',{ param($r) $s = $r.plan.steps; $at = [Array]::IndexOf(@($s | ForEach-Object { $_.id }), 'quiet'); $s[$at] = [pscustomobject]@{ id = 'quiet'; do = 'inject'; unit = 'riderMount'; damage = 0 } }),
    @('the older injected rest in the place of the camp','*is no rest in a declared area*',{ param($r) (Row $r 'camp').do = 'rest' }),
    @('a cancelled rest','*cancelled, cut short*',{ param($r) $d = (Logged $r.life 'camp' 'finished')[0]; $d.succeeded = $false; $d.result = 'NightRandomEncounter' }),
    @('a night broken by an encounter','*cancelled, cut short*',{ param($r) $d = (Logged $r.life 'camp' 'finished')[0]; $d.nightEncounter = $true }),
    @('time that only passed','*cancelled, cut short*',{ param($r) $d = (Logged $r.life 'camp' 'finished')[0]; $d.skipped = $true; $d.applied = $false }),
    @('a rest without its end','*came to its end 0 times*',{ param($r) Mute $r.life 'camp' @('finished') }),
    @('a rest of two hours','*no full rest*',{ param($r) (Row $r 'camp').result.gameHoursAfter = 12.0 }),
    @('a camp that never slept','*never slept*',{ param($r) (Row $r 'camp').result.phases = @(,@((Row $r 'camp').result.phases[1][0], 'Rest/Camp/CampProcess/False')) }),
    @('the sleep of another time','*never slept*',{ param($r) (Row $r 'camp').result.phases[1][0] = 5 }),
    @('a night outside the sleep of the camp','*never slept, or not before its end*',{ param($r) (Logged $r.life 'camp' 'interval')[0].phase = 'Camp' }),
    @('a rest without its night','*gave the party 0 nights*',{ param($r) Mute $r.life 'camp' @('interval') }),
    @('a night that never came to its end','*never came to its end*',{ param($r) (Logged $r.life 'camp' 'interval')[0].done = $null }),
    @('an evening without the game''s recovery','*its evening has not*',{ param($r) $k = (Logged $r.life 'camp' 'recover')[0]; $k.k = 'night' }),
    @('a scripted rest in the place of the camp','*is not the player''s camp*',{ param($r) (Logged $r.life 'camp' 'recover')[0].scripted = $true }),
    @('a rest outside the declared one','*rested in quiet, outside every declared rest*',{ param($r) Put $r.life $r.steps (Logged $r.life 'blow-owner' 'life' 'ownerMount')[-1].n @{ k = 'rest'; step = 'quiet'; unit = 'main'; id = 'id-main' } }),
    @('a rest without a member of the party','*main did not rest*',{ param($r) Mute $r.life 'camp' @('rest') 'main' }),
    @('healing by something else than the game''s revival','*riderMount back 0 times*by other means*',{ param($r) Mute $r.life 'camp' @('try','resurrected') 'riderMount' }),
    @('two revivals of one Horse','*riderMount back 2 times*more than once*',{ param($r) $row = (Logged $r.life 'camp' 'resurrected' 'riderMount')[0]; Put $r.life $r.steps $row.n @{ k = 'resurrected'; unit = 'riderMount'; id = 'id-riderMount'; recovery = $row.recovery } }),
    @('one animal missing from the look after the rest','*says nothing of ownerMount*',{ param($r) $c = (Row $r 'camp').result; $c.after.PSObject.Properties.Remove('ownerMount') }),
    @('a revival after the rest had ended','*does not belong to camp*',{ param($r) Mute $r.life 'camp' @('resurrected') 'riderMount'; Put $r.life $r.steps (Row $r 'camp').result.to @{ k = 'resurrected'; unit = 'riderMount'; id = 'id-riderMount' } }),
    @('a Horse that slept only before its revival','*did not sleep after it was brought back*',{ param($r) Mute $r.life 'camp' @('rest') 'riderMount' }),
    @('a Horse that fell again before the rest ended','*fell again in camp*',{ param($r) $row = (Logged $r.life 'camp' 'rest' 'riderMount')[0]; Put $r.life $r.steps $row.n @{ k = 'life'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Unconscious'; was = 'Conscious' } }),
    @('the look of an earlier step used again as the start of the rest','*The look ''before'' of camp at riderMount lies outside its step*',{ param($r) (Row $r 'camp').result.before.riderMount = (Row $r 'lying').result.life.riderMount }),
    @('a look at the start of the rest in the frame of the look before it','*no later look at riderMount than lying*',{ param($r) $c = Row $r 'camp'; $c.f = (Row $r 'lying').result.life.riderMount.frame; $c.result.before.riderMount.frame = $c.f }),
    @('a look from before the end of the rest','*not of after it*',{ param($r) $c = (Row $r 'camp').result; $c.after.riderMount.frame = $c.before.riderMount.frame }),
    @('a second look at the same moment','*not of after it*',{ param($r) $c = (Row $r 'camp').result; $c.later.riderMount.seconds = $c.after.riderMount.seconds }),
    @('a Horse that lies again six seconds later','*six seconds after camp is Dead*',{ param($r) $l = (Row $r 'camp').result.later.riderMount; $l.life = 'Dead'; $l.conscious = $false; $l.dead = $true; $l.hp = -4 }),
    @('another Horse in its place','*The start of camp shows another than riderMount*',{ param($r) $c = (Row $r 'camp').result; foreach ($look in $c.after, $c.later) { $look.riderMount.id = 'id-new'; $look.riderMount.petsOfMaster = @('id-new'); $look.rider.pet = 'id-new' }; $r.units.riderMount.id = 'id-new' }),
    @('a second companion beside the first','*not its owner''s one companion*',{ param($r) (Row $r 'camp').result.after.riderMount.petsOfMaster = @('id-riderMount','id-new') }),
    @('a lost name','*changed its customName*',{ param($r) (Row $r 'woke').result.life.riderMount.customName = $null }),
    @('a lost feature','*changed its features*',{ param($r) (Row $r 'woke').result.life.riderMount.features = @('one:1') }),
    @('a lost level','*changed its level*',{ param($r) (Row $r 'camp').result.after.riderMount.level = 2 }),
    @('wounds a night would have healed','*4 damage*',{ param($r) (Row $r 'camp').result.after.riderMount.damage = 4 }),
    @('a Horse its player cannot command','*not the player''s to command*',{ param($r) (Row $r 'woke').result.life.riderMount.controllable = $false }),
    @('a blow of nobody','*holds no blow of t-foe*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'deal' -and $_.step -ceq 'blow' -and $_.by -ceq 't-foe') }) }),
    @('two landings for one death','*not one landing check*',{ param($r) $x = @($r.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'blow' })[0]; $r.events = @($r.events) + $x }),
    @('death settings that were not held','*declared death settings*',{ param($r) (Row $r 'settings').result.policy.effective.trueDeath = $false }),
    @('a ride of the pair that died','*is the pair that ended in again*',{ param($r) (Row $r 'horse-up').result.pair.id = (Row $r 'again').result.pair.id }),
    @('a ride that went nowhere','*went 0 m*',{ param($r) foreach ($row in (Row $r 'horse-ride').after) { $row.at = @(0.0, 0.0, 0.0) } }),
    @('no attack in the next fight','*did not attack*',{ param($r) $r.events = @($r.events | Where-Object { $_.step -cne 'hit' }) }))) {
    $why = Judge 'recovery-horse' $records['recovery-horse'] $case[2]; $hit = @($why | Where-Object { $_ -clike $case[1] })
    Check ($hit.Count -ge 1) "refused: $($case[0])$(if (!$hit.Count) { ' - said: ' + ($why -join ' || ') })"
}
# Whom a rest may touch, on every route that judges one: the runs that save after it, and both rests of a run that loads.
$extra = { param($r, [string]$Camp, [string]$Kind, [string]$Unit) $row = (Logged $r.life $Camp 'recover')[0]; Put $r.life $r.steps $row.n @{ k = $Kind; unit = $Unit; id = "id-$Unit"; recovery = $row.n } }
foreach ($name in 'recovery-horse-wellsave','recovery-ridingdog-wellsave') { foreach ($one in @(@('try','ownerMount'), @('resurrected','main'))) {
    $why = Judge $name $records[$name] { param($r) & $extra $r 'camp' $one[0] $one[1] }; $hit = @($why | Where-Object { $_ -clike "camp revived somebody who was alive: '$($one[0])' of $($one[1]) in camp*" })
    Check ($hit.Count -eq 1 -and $why.Count -eq 1) "refused: ${name}: a camp before the save that also says '$($one[0])' of the living $($one[1])$(if ($why.Count -ne 1 -or !$hit.Count) { ' - said: ' + ($why -join ' || ') })"
} }
$why = Judge 'recovery-horse' $records['recovery-horse'] { param($r) & $dead $r 'riderMount'; & $extra $r 'camp' 'try' 'main' }
$both = (@($why | Where-Object { $_ -clike '*riderMount back 0 times*it carries no mark*' }).Count -ge 1 -and @($why | Where-Object { $_ -clike '*revived somebody who was alive: ''try'' of main*' }).Count -ge 2); Check $both "an animal left dead keeps its own reason beside a wrong revival$(if (-not $both) { ' - said: ' + ($why -join ' || ') })"
foreach ($case in @(
    @('recovery-olegs','a night at Oleg''s that one member did not have','*owner did not rest*',{ param($r) Mute $r.life 'camp' @('rest') 'owner' }),
    @('recovery-olegs','the Riding Dog still dead after Oleg''s','*riderMount back 0 times*still lies dead; the game skipped it*',{ param($r) Set-Unmarked $r.life (Row $r 'camp') 'riderMount' }),
    @('recovery-olegs','a scene that broke off in the night','*never came to its end*',{ param($r) (Logged $r.life 'camp' 'interval')[0].done = $null }),
    @('recovery-mammoth-wolf','a Mammoth that had not grown when it died','*the size of the Mammoth (alive)*',{ param($r) Set-Size $r 'alive' 'riderMount' 'Medium' }),
    @('recovery-mammoth-wolf','a Wolf that lost its growth in the rest','*the size of the Wolf (woke)*',{ param($r) Set-Size $r 'woke' 'secondMount' 'Medium' }),
    @('recovery-bear-boar','a Boar that lost its growth on the ride','*the size of the Boar (end)*',{ param($r) Set-Size $r 'end' 'secondMount' 'Medium' }),
    @('recovery-elk-smilodon','an Elk that no look measured','*does not say what size riderMount is*',{ param($r) (Row $r 'woke').result.units = @((Row $r 'woke').result.units | Where-Object { $_.unit -cne 'riderMount' }) }),
    @('recovery-leopard-monitorlizard','a Leopard that had not grown when it died','*the size of the Leopard (alive)*',{ param($r) Set-Size $r 'alive' 'riderMount' 'Small' }),
    @('recovery-wolf-centipede','a Centipede of another size after the rest','*the size of the Centipede (woke)*',{ param($r) Set-Size $r 'woke' 'secondMount' 'Large' }),
    @('recovery-bear-boar','another animal in the place of the Boar','*the Boar*',{ param($r) foreach ($step in $r.steps) { foreach ($look in @($step.result.PSObject.Properties | ForEach-Object { $_.Value })) { $one = Get-KmcPlanField $look 'secondMount'; if ($null -ne $one -and $one.PSObject.Properties['blueprint']) { $one.blueprint = '918939943bf32ba4a95470ea696c2ba5' } } } }),
    @('recovery-leopard-monitorlizard','a Leopard still dead after the camp','*riderMount back 0 times*',{ param($r) & $dead $r 'riderMount' }),
    @('recovery-druid-ranger','a Horse of the Ranger still dead after the camp','*riderMount back 0 times*',{ param($r) & $dead $r 'riderMount' }),
    @('recovery-wolf-centipede','a Centipede still dead after the camp','*secondMount back 0 times*',{ param($r) & $dead $r 'secondMount' }),
    @('recovery-conditions','a rest that cures the Horse of what the Dog keeps','*riderMount (after) has none of the ailments*',{ param($r) (Row $r 'camp').result.after.riderMount.buffs = @() }),
    @('recovery-conditions','a rest that lifts the curse of a person','*main (woke) has none of the ailments*',{ param($r) (Row $r 'woke').result.life.main.buffs = @() }),
    @('recovery-conditions','a rest that leaves a living animal its curse','*ownerMount (woke) has the curse*',{ param($r) (Row $r 'woke').result.life.ownerMount.buffs = @($curse) }),
    @('recovery-conditions','a rest that leaves a living animal its fatigue','*ownerMount (woke) has fatigue, not none of the ailments*',{ param($r) (Row $r 'woke').result.life.ownerMount.buffs = @($tired) }),
    @('recovery-conditions','a Horse that lies cursed','*riderMount in death has the curse, the carried disease*',{ param($r) (Row $r 'lying').result.life.riderMount.buffs = @($curse, $carries) }),
    @('recovery-conditions','a camp that also tries to bring back the living Horse','*camp revived somebody who was alive: ''try'' of ownerMount in camp*',{ param($r) $row = (Logged $r.life 'camp' 'recover')[0]; Put $r.life $r.steps $row.n @{ k = 'try'; unit = 'ownerMount'; id = 'id-ownerMount'; recovery = $row.n } }),
    @('recovery-conditions','a camp that also brings back the main character','*camp revived somebody who was alive: ''resurrected'' of main in camp*',{ param($r) $row = (Logged $r.life 'camp' 'recover')[0]; Put $r.life $r.steps $row.n @{ k = 'resurrected'; unit = 'main'; id = 'id-main'; recovery = $row.n } }),
    @('recovery-conditions','a revival of the living Horse after the camp','*camp revived somebody who was alive: ''resurrected'' of ownerMount in woke*',{ param($r) Put $r.life $r.steps $r.life.rows[-1].n @{ k = 'resurrected'; step = 'woke'; unit = 'ownerMount'; id = 'id-ownerMount' } }),
    @('recovery-conditions','an attempt on somebody without a name','*camp revived somebody who was alive: ''try'' of a stranger*',{ param($r) $row = (Logged $r.life 'camp' 'recover')[0]; Put $r.life $r.steps $row.n @{ k = 'try'; unit = $null; id = 'id-x'; recovery = $row.n } }),
    @('recovery-conditions','an attempt on another animal under the name of the dead one','*camp revived another animal than riderMount*',{ param($r) $row = (Logged $r.life 'camp' 'recover')[0]; Put $r.life $r.steps $row.n @{ k = 'try'; unit = 'riderMount'; id = 'id-x'; recovery = $row.n } }),
    @('recovery-rider','a Horse that fell with its rider','*The Horse beside its rider is Dead*',{ param($r) Set-Gone (Row $r 'lying').result.life.riderMount }),
    @('recovery-rider','a camp that also revives the healthy Horse','*camp revived somebody who was alive: ''resurrected'' of riderMount*',{ param($r) $row = (Logged $r.life 'camp' 'recover')[0]; Put $r.life $r.steps $row.n @{ k = 'resurrected'; unit = 'riderMount'; id = 'id-riderMount'; recovery = $row.n } }),
    @('recovery-rider','somebody else out cold at the start of the camp','*second is Unconscious at the start of camp, which nothing*',{ param($r) $l = (Row $r 'camp').result.before.second; $l.life = 'Unconscious'; $l.conscious = $false; $l.hp = -3 }),
    @('recovery-rider','a rider dead at the start of the camp','*rider is Dead at the start of camp, which nothing*',{ param($r) $l = (Row $r 'camp').result.before.rider; $l.life = 'Dead'; $l.dead = $true }),
    @('recovery-rider','another Horse after the rest','*The Horse (woke)*',{ param($r) (Row $r 'woke').result.life.riderMount.id = 'id-other' }),
    @('recovery-rider','a stock Dog still dead after the camp','*secondMount back 0 times*',{ param($r) & $dead $r 'secondMount' }),
    @('recovery-rider','a rider out cold at the start of the camp','*rider is Unconscious at the start of camp, which nothing*',{ param($r) $l = (Row $r 'camp').result.before.rider; $l.life = 'Unconscious'; $l.conscious = $false; $l.hp = -3 }),
    @('recovery-rider','a rider killed by the wound','*The wound left the rider Dead*',{ param($r) $l = @(Logged $r.life 'out-cold' 'life')[0].is; $l.life = 'Dead'; $l.dead = $true }),
    @('recovery-rider','a rider who never fell','*The rider changed between life and death 0 times*',{ param($r) foreach ($row in Logged $r.life 'out-cold' 'life') { $row.unit = 'second' } }),
    @('recovery-rider','a rider still up after the wound','*The wound left the rider Conscious*',{ param($r) $l = @(Logged $r.life 'out-cold' 'life')[0].is; $l.life = 'Conscious'; $l.conscious = $true; $l.hp = 2 }),
    @('recovery-rider','a rider who gets up later','*The game left the rider Conscious*1 frames after the fall*',{ param($r) $from = @(Logged $r.life 'out-cold' 'life')[1]; $from.f++ }),
    @('recovery-rider','a rider who gets up with all hit points','*The game left the rider Conscious with 30 hit points*',{ param($r) @(Logged $r.life 'out-cold' 'life')[1].is.hp = 30 }),
    @('recovery-rider','a rider down again before the camp','*The rider before the rest is Unconscious*',{ param($r) $l = (Row $r 'lying').result.life.rider; $l.life = 'Unconscious'; $l.conscious = $false; $l.hp = -3 }),
    @('recovery-rider','a rider whom the night did not heal','*The rider (woke) is Conscious with 3 hit points, no better*',{ param($r) (Row $r 'woke').result.life.rider.hp = 3 }),
    @('recovery-wolf-centipede','an animal without a level','*The Wolf of Ekundayo has no level*',{ param($r) (Row $r 'alive').result.life.riderMount.level = 0 }),
    @('recovery-wolf-centipede','a rest on the journey without a new level','*rested in away, outside every declared rest*',{ param($r) (Row $r 'away').result.after.riderMount.level = 0 }),
    @('recovery-wolf-centipede','a rest on the journey of a dead animal','*rested in away, outside every declared rest*',{ param($r) Set-Gone (Row $r 'away').result.before.riderMount }),
    @('recovery-wolf-centipede','a rest on the journey of another animal','*rested in away, outside every declared rest*',{ param($r) @(Logged $r.life 'away' 'rest')[0].id = 'id-x' }),
    @('recovery-wolf-centipede','a rest of an owner on the journey','*rested in away, outside every declared rest*',{ param($r) $row = @(Logged $r.life 'away' 'rest')[0]; $row.unit = 'rider'; $row.id = 'id-rider' }),
    @('recovery-wolf-centipede','two rests of one animal on the journey','*rested in away, outside every declared rest*',{ param($r) $row = @(Logged $r.life 'away' 'rest')[0]; Put $r.life $r.steps $row.n @{ k = 'rest'; unit = 'riderMount'; id = $row.id; is = $row.is } }),
    @('recovery-wolf-centipede','a night on the journey','*rested in away, outside every declared rest*',{ param($r) @(Logged $r.life 'away' 'rest')[0].k = 'night' }),
    @('recovery-horse','a rest on a journey that raised nobody','*rested in away, outside every declared rest*',{ param($r) $n = (Row $r 'away').result.after.riderMount.n; Put $r.life $r.steps $n @{ k = 'rest'; step = 'away'; unit = 'riderMount'; id = 'id-riderMount'; is = (Row $r 'away').result.after.riderMount } }),
    @('recovery-turns','a blow in another''s turn','*blow is no blow in the hostile''s own turn*',{ param($r) foreach ($e in $r.events) { if ($e.k -ceq 'turn' -and $e.step -ceq 'foe-turn') { $e.unit = 'main' } } }),
    @('recovery-turns','a Horse still dead after the camp','*riderMount back 0 times*',{ param($r) & $dead $r 'riderMount' }),
    @('recovery-turns','a Horse that does not grow with its rider','*riderMount (grown): owner level 4, rank 4, companion level 3 with 5000*',{ param($r) $l = (Row $r 'grown').result.life.riderMount; $l.level = 3; $l.experience = 5000 }),
    @('recovery-turns','a Riding Dog without the growth of its rank','*secondMount (end) has not its growth*',{ param($r) $l = (Row $r 'end').result.life.secondMount; $l.features = @($l.features | Where-Object { $_ -cnotlike 'e31d6f08*' }) }),
    @('recovery-turns','the rest of a level-up given to another one','*rested in grow, outside every declared rest*',{ param($r) (Logged $r.life 'grow' 'rest')[0].unit = 'secondMount' }),
    @('recovery-turns','two rests in one level-up','*rested in grow, outside every declared rest*',{ param($r) $row = (Logged $r.life 'grow' 'rest')[0]; Put $r.life $r.steps $row.n @{ k = 'rest'; unit = 'riderMount'; id = 'id-riderMount'; is = $row.is } }),
    @('recovery-turns','a night in the place of a level-up''s rest','*rested in grow, outside every declared rest*',{ param($r) (Logged $r.life 'grow' 'rest')[0].k = 'night' }),
    @('recovery-turns','a level-up''s rest of a dead Horse','*rested in grow, outside every declared rest*',{ param($r) Set-Gone (Logged $r.life 'grow' 'rest')[0].is }),
    @('recovery-turns','a level-up''s rest while the Horse is due for its revival','*rested in grow, outside every declared rest*',{ param($r) @($r.plan.steps | Where-Object { $_.id -ceq 'first-off' })[0] | Add-Member kills $true; @($r.plan.steps | Where-Object { $_.id -ceq 'first-off' })[0] | Add-Member target 'riderMount' }),
    @('recovery-turns','a level-up''s rest in another step','*rested in settle, outside every declared rest*',{ param($r) (Logged $r.life 'grow' 'rest')[0].step = 'settle' }),
    @('recovery-turns','another Horse after the level','*The level changed the*of riderMount*',{ param($r) (Row $r 'grown').result.life.riderMount.name = 'Other' }),
    @('recovery-turns','the growth of rank 4 before the level','*had the growth of rank 4 before*',{ param($r) foreach ($look in 'alive','woke') { $l = (Row $r $look).result.life.riderMount; $l.features = @($l.features) + '98e651899e6278d938de77af1d69bd32:1' } }),
    @('recovery-spells','a Raise Dead that would take the Horse','*ask-raise: rider=False second=True riderMount=True*',{ param($r) (Row $r 'ask-raise').result.targets[2][2] = $true }),
    @('recovery-spells','a Resurrection that would take the stock Dog alone','*ask-resurrection: *riderMount=False secondMount=True*',{ param($r) (Row $r 'ask-resurrection').result.targets[3][2] = $true }),
    @('recovery-spells','a question that shows nobody it would take','*ask-raise: rider=False second=False*',{ param($r) (Row $r 'ask-raise').result.targets[1][2] = $false }),
    @('recovery-spells','a companion that was up when the game was asked','*riderMount (asked) does not lie finally dead*',{ param($r) $l = (Row $r 'asked').result.life.riderMount; $l.dead = $false; $l.finallyDead = $false; $l.life = 'Conscious'; $l.conscious = $true }),
    @('recovery-door','a first death that is final','*is finally dead after blow*',{ param($r) (Row $r 'blow').result.killed.finallyDead = $true }),
    @('recovery-door','a Horse up without Death''s Door','*riderMount after the fight is Conscious, at Death''s Door: False*',{ param($r) (Row $r 'risen').result.life.riderMount.deathDoor = $false }),
    @('recovery-door','a Horse that keeps Death''s Door after the rest','*DeathDoor*',{ param($r) (Row $r 'woke').result.life.riderMount.conditions = @('DeathDoor') }),
    @('recovery-door','a second death that is not final','*does not lie finally dead*',{ param($r) (Row $r 'dies').result.killed.finallyDead = $false }),
    @('recovery-door','a Horse still dead after the camp','*riderMount back 0 times*it carries no mark*',{ param($r) & $dead $r 'riderMount' }),
    @('recovery-gendarme','an original Horse that is not the one the retraining names','*is not its owner''s one companion*',{ param($r) (Row $r 'gendarme').result.mount[0] = 'id-x' }),
    @('recovery-gendarme-dead','a death of another Horse than the one the retraining names','*dies did not kill riderMount*',{ param($r) (Row $r 'gendarme').result.mount[0] = 'id-x' }),
    @('recovery-gendarme','a retraining that names a stale Horse','*ends with another companion than the rider has*',{ param($r) (Row $r 'gendarme').result.mount[1] = 'id-x' }),
    @('recovery-gendarme','the old Horse still there after the retraining','*The Horse of rider (retrained) is not its owner''s one companion*',{ param($r) $l = (Row $r 'retrained').result.life; $l.riderMount.id = 'id-riderMount-first'; $l.riderMount.petsOfMaster = @('id-riderMount-first'); $l.rider.pet = 'id-riderMount-first' }),
    @('recovery-gendarme','a retraining that kept the Horse','*kept the companion the rider had*',{ param($r) (Row $r 'gendarme').result.mount[0] = 'id-riderMount' }),
    @('recovery-gendarme-dead','a retraining that kept the dead Horse','*kept the companion the rider had*',{ param($r) (Row $r 'gendarme').result.mount[0] = 'id-riderMount' }),
    @('recovery-gendarme','a retraining that did not make a Gendarme','*The rider after the retraining is of no archetype, not a Gendarme*',{ param($r) (Row $r 'gendarme').result.sheet.archetypes = @() }),
    @('recovery-gendarme-dead','a rider who was a Gendarme before','*The rider before the retraining is of the archetype*',{ param($r) (Row $r 'gendarme').result.before.archetypes = @('GendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b') }),
    @('recovery-gendarme','a control who is no Gendarme','*The Gendarme from the first level is of no archetype*',{ param($r) $r.actors.second.sheet.archetypes = @() }),
    @('recovery-gendarme-dead','a new Horse of 15,000 experience','*Horse level 3 with 15000 experience*',{ param($r) (Row $r 'end').result.life.riderMount.experience = 15000 }),
    @('recovery-gendarme','a retrained Horse of level 5','*rank 5, Horse level 5 with 15000 experience*',{ param($r) $l = (Row $r 'retrained').result.life; $l.riderMount.level = 5; $l.riderMount.experience = 15000; $l.rider.features = @($l.rider.features | ForEach-Object { $_ -creplace ':3$', ':5' }) }),
    @('recovery-gendarme-dead','a new Horse that is still asleep to the game later','*The Horse of rider (settled) lives but cannot act*awake: False*',{ param($r) (Row $r 'settled').result.life.riderMount.awake = $false }),
    @('recovery-gendarme-dead','a new Horse that lies helpless','*The Horse of rider (retrained) lives but cannot act*',{ param($r) (Row $r 'retrained').result.life.riderMount.conditions = @('Unconscious') }),
    @('recovery-gendarme-dead','the other rider''s Horse asleep beside the retraining','*The Horse of second (retrained) lives but cannot act*awake: False*',{ param($r) (Row $r 'retrained').result.life.secondMount.awake = $false }),
    @('recovery-gendarme-dead','a new Horse of which nobody says whether it is awake','*retrained does not say of riderMount whether it is ''awake''*',{ param($r) (Row $r 'retrained').result.life.riderMount.awake = $null }),
    @('recovery-gendarme-dead','a retraining that leaves the Horse dead','*The Horse of rider (retrained)*',{ param($r) Set-Gone (Row $r 'retrained').result.life.riderMount }),
    @('recovery-olegs','a night that no scene started','*does not belong to the scene*',{ param($r) (Logged $r.life 'camp' 'interval')[0].scripted = $false }),
    @('recovery-olegs','a night that began before its scene was over','*does not belong to the scene*',{ param($r) $n = (Logged $r.life 'camp' 'interval')[0]; (Logged $r.life 'camp' 'scene')[0].done = $n.n }),
    @('recovery-olegs','a scene whose rest never ended','*came to its end 0 times*',{ param($r) Mute $r.life 'camp' @('finished') }),
    @('recovery-olegs','a scene whose rest was cancelled','*was cancelled, cut short*',{ param($r) (Logged $r.life 'camp' 'finished')[0].succeeded = $false }),
    @('recovery-olegs','the player''s camp in the place of the scene','*not the rest scene*',{ param($r) Mute $r.life 'camp' @('scene') }),
    @('recovery-olegs','an immediate rest in the place of the scene''s own','*not the rest scene*',{ param($r) (Logged $r.life 'camp' 'scene')[0].immediate = $true }),
    @('recovery-olegs','no scene at Oleg''s','*not the rest scene*',{ param($r) (Row $r 'camp').result.scene = $false }),
    @('recovery-rise','a death for good under the gentle setting','*is finally dead after blow*',{ param($r) (Row $r 'blow').result.killed.finallyDead = $true }),
    @('recovery-rise','a Horse that waited for the rest','*riderMount in risen is Dead*',{ param($r) $l = (Row $r 'risen').result.life.riderMount; $l.life = 'Dead'; $l.conscious = $false; $l.dead = $true; $l.hp = -4 }),
    @('recovery-rise','a revival of the living','*revived somebody who was alive*',{ param($r) $row = (Logged $r.life 'camp' 'recover')[0]; Put $r.life $r.steps $row.n @{ k = 'resurrected'; unit = 'riderMount'; id = 'id-riderMount'; recovery = $row.n } }),
    @('recovery-rise','a rest between the death and the rising','*had a rest before risen*',{ param($r) Put $r.life $r.steps (Logged $r.life 'blow-second' 'life' 'secondMount')[-1].n @{ k = 'recover'; step = 'clear' } }),
    # A death in the saddle is no other death, and it ends one pair once.
    @('recovery-bear-ridden','a Bear that died with nobody on it, by its plan','*blow is no death of a ridden animal: nobody was on riderMount*',{ param($r) @($r.plan.steps | Where-Object { $_.id -ceq 'blow' })[0].PSObject.Properties.Remove('unseats') }),
    @('recovery-bear-ridden','a Bear whose rider got off before the blow','*rider did not stay on riderMount*',{ param($r) $s = @($r.plan.steps | Where-Object { $_.id -ceq 'saddled' })[0]; $s.do = 'dismount'; $s | Add-Member actor 'rider' }),
    @('recovery-bear-ridden','a Boar that no look finds under its rider','*No look finds second in the saddle of secondMount*',{ param($r) (Row $r 'saddled').result.life.secondMount.generation = $null }),
    @('recovery-elk-ridden','an Elk seen under its rider in another pair','*No look finds rider in the saddle of riderMount*',{ param($r) (Row $r 'saddled').result.life.rider.generation = 77 }),
    @('recovery-mammoth-ridden','a pair that did not end with the Mammoth''s death','*did not end the mounted pair*',{ param($r) (Row $r 'blow').result.unseated = $false }),
    @('recovery-mammoth-ridden','a pair that still stands beside the dead Mammoth','*The pair of riderMount still stands in lying*',{ param($r) (Row $r 'lying').result.life.riderMount.generation = 1 }),
    @('recovery-mammoth-ridden','a dead Wolf that wounds killed, not the hostile','*blow-second holds no blow of t-foe*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'deal' -and $_.step -ceq 'blow-second') }) }),
    @('recovery-mammoth-ridden','two landings of the Wolf''s rider','*blow-second is not one landing check of second*',{ param($r) $x = @($r.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'blow-second' })[0]; $r.events = @($r.events) + $x }),
    @('recovery-leopard-ridden','a ride of the Leopard''s first pair','*first-up is no new pair*',{ param($r) (Row $r 'first-up').result.pair.id = (Row $r 'mount').result.pair.id }),
    @('recovery-leopard-ridden','a remount numbered before the pair that ended','*first-up is no new pair*',{ param($r) (Row $r 'first-up').result.pair.generation = 1 }),
    @('recovery-leopard-ridden','a Monitor Lizard still dead after the camp','*secondMount back 0 times*',{ param($r) & $dead $r 'secondMount' }),
    @('recovery-dog-ridden','a level 3 Horse still dead after the camp','*secondMount back 0 times*it carries no mark*',{ param($r) & $dead $r 'secondMount' }),
    @('recovery-druid-fight','a Riding Dog that the Druid never sat on','*mount-second to blow-second*',{ param($r) $s = @($r.plan.steps | Where-Object { $_.id -ceq 'saddled' })[0]; $s.do = 'dismount'; $s | Add-Member actor 'second' }),
    @('recovery-olegs-fight','a Dog that was up again on arrival','*secondMount (arrived) does not lie finally dead*',{ param($r) $l = (Row $r 'arrived').result.life.secondMount; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true; $l.life = 'Conscious' }),
    @('recovery-olegs-fight','a Riding Dog brought back on the way to Oleg''s','*riderMount was brought back before camp (resurrected in to-olegs*',{ param($r) Put $r.life $r.steps (Logged $r.life 'blow-owner' 'life' 'ownerMount')[-1].n @{ k = 'resurrected'; step = 'to-olegs'; unit = 'riderMount'; id = 'id-riderMount' } }),
    @('recovery-door-fight','a second blow that nobody dealt','*dies holds no blow of t-last*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'deal' -and $_.step -ceq 'dies') }) }),
    # A dead companion, a closed camp and the next fight.
    @('recovery-next-fight','a Mount refused for another reason','*refused did not refuse a dead companion: The target is too far away*',{ param($r) (Row $r 'refused').result.reason = 'The target is too far away.' }),
    @('recovery-next-fight','an order to mount the dead Riding Dog','*refused-second did not refuse a dead companion*',{ param($r) (Row $r 'refused-second').result.ordered = $true }),
    @('recovery-next-fight','a closed camp that brought the Horse back','*closed was more than a closed window*',{ param($r) Put $r.life $r.steps (Row $r 'closed').result.from @{ k = 'resurrected'; step = 'closed'; unit = 'riderMount'; id = 'id-riderMount' } }),
    @('recovery-next-fight','a closed camp whose recovery was called','*closed was more than a closed window: recover*',{ param($r) Put $r.life $r.steps (Row $r 'closed').result.from @{ k = 'recover'; step = 'closed' } }),
    @('recovery-next-fight','a closed camp that the game calls a success','*did not call closed a rest that came to nothing*',{ param($r) (Logged $r.life 'closed' 'finished')[0].succeeded = $true }),
    @('recovery-next-fight','a closed camp that slept','*closed went on past its window*',{ param($r) $p = (Row $r 'closed').result; $p.phases = @($p.phases) + ,@(1, 'Rest/Sleep/CampProcess/False') }),
    @('recovery-next-fight','a closed camp that never came to its window','*closed went on past its window*',{ param($r) (Row $r 'closed').result.phases = @(,@(1, 'Default/None/None/False')) }),
    @('recovery-next-fight','a closed camp that ate','*closed cost rations or a night*',{ param($r) (Row $r 'closed').result.rations.after = 0 }),
    @('recovery-next-fight','a Riding Dog up after the closed camp','*secondMount in closed (later) does not lie finally dead*',{ param($r) $l = (Row $r 'closed').result.later.secondMount; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true; $l.life = 'Conscious' }),
    @('recovery-next-fight','a closed camp in the place of the rest','*camp is a camp whose window was closed again, no rest*',{ param($r) (Row $r 'camp').result | Add-Member cancelled $true }),
    @('recovery-next-fight','a turn of the Horse beside its rider''s','*riderMount had a turn of its own*',{ param($r) $e = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.step -ceq 'horse-again' })[-1]; $x = ConvertFrom-Json (ConvertTo-Json $e); $x.unit = 'riderMount'; $x.f += 2; $r.events = @($r.events) + $x }),
    @('recovery-next-fight','two turns of the rider in one round','*Somebody had two turns in round 2*',{ param($r) foreach ($e in $r.events) { if ($e.k -ceq 'turn' -and $e.step -ceq 'horse-third') { $e.turn = @(2, $e.unit, 1.0) } } }),
    @('recovery-next-fight','a rider without a turn in a round','*rider had turns in the rounds 1, 2, 4*',{ param($r) foreach ($e in $r.events) { if ($e.k -ceq 'turn' -and $e.step -ceq 'horse-third') { $e.turn = @(4, $e.unit, 1.0) } } }),
    @('recovery-next-fight','a round against its initiative','*against their initiative*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'init' -and $_.step -ceq 'dog-foe' -and $_.by -ceq 'second' })[0].result = 99 }),
    @('recovery-next-fight','an initiative rolled twice','*rider rolled initiative twice*',{ param($r) $r.events = @($r.events) + @($r.events | Where-Object { $_.k -ceq 'init' -and $_.step -ceq 'horse-foe' -and $_.by -ceq 'rider' })[0] }),
    @('recovery-next-fight','a Horse that rolled no initiative','*riderMount rolled no initiative*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'init' -and $_.step -ceq 'horse-foe' -and $_.by -ceq 'riderMount') }) }),
    @('recovery-next-fight','a mounted attack that cost nothing','*horse-hit*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'command' -and $_.step -ceq 'horse-hit' -and $_.phase -ceq 'act' })[0].paid = @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','a mounted attack of the Riding Dog''s rider paid twice','*dog-hit left its rider with 12*',{ param($r) @((Row $r 'dog-hit').after | Where-Object { $_.unit -ceq 'second' })[0].actions[0] = 12.0 }),
    @('recovery-next-fight','a ride that cost the rider an action','*horse-ride cost the rider a move action*',{ param($r) @((Row $r 'horse-ride').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[1] = 3.0 }),
    # Whom a rest is not about.
    @('recovery-former-summon','a former Horse that the rest passes over where it raises the former Dog','*did not treat both alike*',{ param($r) foreach ($call in Logged $r.life 'camp' 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq 'riderMount') { $one.resurrectOnRest = 0 } } }; Mute $r.life 'camp' @('try','resurrected') 'riderMount'; $o = @((Row $r 'woke').result.others | Where-Object { $_.id -ceq 'id-riderMount' })[0]; Set-Gone $o }),
    @('recovery-former-summon','a former Horse raised without being due','*riderMount was not due in camp by the game''s own rule, and the game tried 1*',{ param($r) foreach ($call in Logged $r.life 'camp' 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq 'riderMount') { $one.resurrectOnRest = 0 } } } }),
    @('recovery-former-summon','an owner who still has the Horse','*rider still has a companion in without*',{ param($r) (Row $r 'without').result.life.rider.pet = 'id-riderMount' }),
    @('recovery-former-summon','a Horse that the driver sent away','*lose did not leave the dead animal in the world*',{ param($r) (Row $r 'lose').result.stays = $false }),
    @('recovery-former-summon','a summoned creature with a mark','*called up no creature of owner that a rest passes over*',{ param($r) (Row $r 'call').result.summoned.resurrectOnRest = 1 }),
    @('recovery-former-summon','a summoned creature that the rest tries','*tried to bring s-called back*',{ param($r) $row = (Logged $r.life 'camp' 'recover')[0]; Put $r.life $r.steps $row.n @{ k = 'try'; unit = 's-called'; id = 'id-s-called'; recovery = $row.n } }),
    @('recovery-former-summon','a summoned creature up after the rest','*s-called is up after camp*',{ param($r) $l = (Row $r 'camp').result.later.'s-called'; $l.missing = $false; $l | Add-Member finallyDead $false }),
    @('recovery-horse-newsave','a retraining that gave a rank of five','*The retraining, after it: owner level 3, rank 5*',{ param($r) (Row $r 'gendarme').result.rankAfter.rank = 5 }),
    @('recovery-horse-newsave','a new Horse of 15,000 experience','*with 15000 of 9000*',{ param($r) (Row $r 'gendarme').result.rankAfter.petExperience = 15000 }),
    @('recovery-horse-newsave','a rank that ran ahead during the retraining','*at its level 2: owner level 2, rank 4*',{ param($r) (Row $r 'gendarme').result.commits[1].rank = 4 }),
    @('recovery-horse-newsave','a second companion feature','*more than one companion feature*',{ param($r) (Row $r 'gendarme').result.rankAfter.grants = @('a','b') }),
    @('recovery-ridingdog','a fall in the place of the safe landing','*landing of rider in blow*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'blow' })[0].passed = $false }))) {
    $why = Judge $case[0] $records[$case[0]] $case[3]; $hit = @($why | Where-Object { $_ -clike $case[2] })
    Check ($hit.Count -ge 1) "refused: $($case[0]): $($case[1])$(if (!$hit.Count) { ' - said: ' + ($why -join ' || ') })"
}
# The closed vocabulary of the new steps.
foreach ($case in @(
    @('a recovery step in another plan','*sets no known death settings*',{ param($p) $p.name = 'bearboar-dog-falls' }), @('a death without death settings','*declares no death*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'policy' }) }),
    @('unknown death settings','*sets no known death settings*',{ param($p) $p.steps[1].death = 'kind' }), @('an unknown area','*to another known area*',{ param($p) $p.steps[3].to = 'capital' }), @('a camp in another area than the party''s','*rests no quiet party*',{ param($p) @($p.steps | Where-Object { $_.do -ceq 'camp' })[0].at = 'olegs' }),
    @('a camp beside a living hostile','*rests no quiet party*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'clear' }) }), @('a ride on a dead Horse','*dead companion or its rider*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'camp' }) }),
    @('a lane of the area that was left','*needs an arena*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'dog-lane' }) }), @('a ridden death that unseats nobody','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'blow' })[0].PSObject.Properties.Remove('unseats') }),
    @('a final death where the first is Death''s Door, before the fight is over','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.do -ceq 'policy' })[0].death = 'door'; @($p.steps | Where-Object { $_.id -ceq 'blow-second' })[0].target = 'riderMount' }),
    @('a second death of a dead Horse','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'blow-second' })[0].target = 'riderMount' }), @('the declared death of a rider','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'blow-second' })[0].target = 'second' }),
    @('a human on a Mammoth that has not grown','*seats a human on a Mammoth of level 3*',{ param($p) $p.actors.second = [pscustomobject]@{ level = 3; order = 'Sword'; mount = 'Mammoth' } }), @('a human on a Medium Dog','*seats a human on a Dog of level 3*',{ param($p) $p.actors.second.PSObject.Properties.Remove('race') }),
    @('a halfling on a grown Mammoth','*seats a halfling on a Mammoth*',{ param($p) $p.actors.second.mount = 'Mammoth'; $p.actors.second.level = 7 }), @('a halfling on a Leopard before its growth','*seats a halfling on a Leopard of level 3*',{ param($p) $p.actors.second.mount = 'Leopard' }),
    @('a closed camp that lets the dead be ridden','*dead companion or its rider*',{ param($p) @($p.steps | Where-Object { $_.do -ceq 'camp' })[0] | Add-Member cancel $true }), @('a cancelled camp that does not say yes or no','*cancel is not true or false*',{ param($p) @($p.steps | Where-Object { $_.do -ceq 'camp' })[0] | Add-Member cancel 'yes' }),
    @('a refused ride of a living Horse','*is refused to a rider on foot, and for nothing else*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'horse-up' })[0] | Add-Member refuse $true }), @('a creature called up under a companion''s name','*calls up no new creature*',{ param($p) $s = @($p.steps | Where-Object { $_.id -ceq 'quiet' })[0]; $s.do = 'cast'; foreach ($k in 'for','count') { $s.PSObject.Properties.Remove($k) }; $s | Add-Member actor 'owner'; $s | Add-Member ability ('a' * 32); $s | Add-Member as 'riderMount' }),
    @('a killing blow of a friend','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'blow-second' })[0].actor = 'owner' }))) {
    $plan = Read-Plan 'recovery-horse'; $null = & $case[2] $plan; $why = Reason { Assert-KmcCavalierPlanDocument $plan }
    Check ($null -ne $why -and $why -clike $case[1]) "no such plan: $($case[0])$(if ($why -cnotlike $case[1]) { ' - said: ' + $why })"
}

foreach ($case in @(
    @('a save beside a living hostile','*needs real time, no held order, no hostile*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cnotin 'clear','home','arrived' }) }),
    @('a save in the field after a fight','*needs real time, no held order, no hostile*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'home' }) }),
    @('an order after the save','*follows the save*',{ param($p) $p.steps = @($p.steps) + [pscustomobject]@{ id = 'late'; do = 'wait'; for = 'seconds'; count = 1 } }))) {
    $plan = Read-Plan 'recovery-horse-deadsave'; $null = & $case[2] $plan; $why = Reason { Assert-KmcCavalierPlanDocument $plan }
    Check ($null -ne $why -and $why -clike $case[1]) "no such save plan: $($case[0])$(if ($why -cnotlike $case[1]) { ' - said: ' + $why })"
}

# ---- over a restart: the names
foreach ($animal in 'horse','ridingdog') { foreach ($state in 'dead','well') { foreach ($n in 1..4) {
    $writer = "cav08-plan-recovery-$animal-${state}save-0$n"; $right = (Test-KmcBearBoarWriter $writer) -and (Get-KmcPlanSaveLeaf $writer) -ceq 'Manual_2_KMC_RECOVERY.zks'
    foreach ($letter in @('','b','c','d') + @($(if ($animal -ceq 'horse') { 'r' }))) { $load = "cav08-recovery-cold-$animal-${state}save-0$n$letter"; $right = $right -and (Get-KmcBearBoarProducer $load) -ceq $writer -and (Get-KmcPlanSaveLeaf $load) -ceq 'Manual_2_KMC_RECOVERY.zks' }
    if ($n -eq 1 -or -not $right) { Check $right "the route of $writer" } } } }
Check (@('cav07-plan-recovery-horse-deadsave-01','cav08-plan-recovery-horse-deadsave-05','cav08-plan-recovery-dog-deadsave-01','cav08-plan-recovery-horse-01','cav08-plan-recovery-horse-save-01' | Where-Object { Test-KmcBearBoarWriter $_ }).Count -eq 0 -and
    @('cav08-recovery-cold-horse-deadsave-05','cav08-recovery-cold-horse-deadsave-01e','cav08-recovery-cold-ridingdog-deadsave-01r','cav08-recovery-cold-horse-newsave-01r','cav08-recovery-cold-ridingdog-newsave-01','cav08-recovery-cold-horse-01','cav08-recovery-cold-bear-deadsave-01','cav07-recovery-cold-horse-deadsave-01' | Where-Object { Get-KmcBearBoarProducer $_ }).Count -eq 0) 'no other name takes the route'
Check ((Get-KmcPlanSaveLeaf 'cav08-plan-dwarf-horse-save-01') -ceq 'Manual_2_KMC_DWARFHORSE.zks' -and (Get-KmcPlanSaveLeaf 'cav08-bearboar-cold-bear-save-04b') -ceq 'Manual_2_KMC_BEARBOAR.zks') 'the other two saves keep their Manuals'
$protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeProtocol.cs'))
Check (@('^cav08-(plan-recovery-((horse|ridingdog)-(dead|well)|horse-new)save-0[1-4]|recovery-cold-((horse|ridingdog)-(dead|well)|horse-new)save-0[1-4][b-d]?|recovery-cold-horse-(dead|well)save-0[1-4]r)$','RecoveryName = "KMC_RECOVERY"','RecoveryLeaf = "Manual_2_KMC_RECOVERY.zks"','RecoveryProfile = "recovery"' | Where-Object { -not $protocol.Contains($_) }).Count -eq 0) 'the game side keeps the same names'

# ---- the save step
function New-SaveRequest([string]$Name) { return ConvertFrom-Json (ConvertTo-Json -Depth 9 ([ordered]@{ runId = "cav08-plan-$Name-01"; cavalierCold = [ordered]@{ manual = [ordered]@{ gameId = 'game'; area = 'c' * 32; sha256 = 'e' * 64 } } })) }
function Saved([string]$Name, [scriptblock]$Edit) {
    $run = ConvertFrom-Json -InputObject $records[$Name]; $run | Add-Member plan (Read-Plan $Name)
    if ($Edit) { $null = . $Edit $run }
    $manual = (Row $run 'save').result.saved.manual; $fixture = [pscustomobject]@{ checkpoint = [pscustomobject]@{ manual = $manual; callbacks = 1; loads = 1; writes = 1; inputSha256 = 'e' * 64; inCombat = $false } }
    return Reason { Assert-KmcBearBoarSaveStep (New-SaveRequest $Name) $fixture $run }
}
foreach ($name in 'recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave','recovery-horse-newsave') { $why = Saved $name $null; Check ($null -eq $why) "${name}: the save step$(if ($why) { " - said: $why" })" }
foreach ($case in @(
    @('recovery-horse-deadsave','a dead save of a living companion','*saved companion does not lie finally dead*',{ param($r) $l = (Row $r 'save').result.lives.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true }),
    @('recovery-horse-deadsave','a dead save of an animal that will get up by itself','*saved companion does not lie finally dead*',{ param($r) (Row $r 'save').result.lives.riderMount.finallyDead = $false }),
    @('recovery-horse-wellsave','a well save of a dead companion','*saved companion is Dead*',{ param($r) $l = (Row $r 'save').result.lives.riderMount; $l.life = 'Dead'; $l.dead = $true; $l.finallyDead = $true; $l.conscious = $false }),
    @('recovery-horse-wellsave','a well save of a Horse no rest brought back','*No rest of the plan*',{ param($r) Mute $r.life 'camp' @('resurrected') }),
    @('recovery-ridingdog-deadsave','another animal under the run''s name','*not the animal this run is named for*',{ param($r) (Row $r 'save').result.lives.riderMount.blueprint = '4016c7db400ab721ff125aef9e65e202' }),
    @('recovery-horse-deadsave','a save with somebody in the saddle','*Somebody rode*',{ param($r) $s = (Row $r 'save').result; $s.atSave.mounted = $true; $s.committed.mounted = $true; foreach ($x in $s.atSave, $s.committed) { $x.pairRider = 'id-rider'; $x.pairMount = 'id-riderMount'; $x.pairId = '33333333-3333-4333-8333-333333333333' } }))) {
    $why = Saved $case[0] $case[3]; Check ($null -ne $why -and $why -clike $case[2]) "refused: $($case[1])$(if ($why -cnotlike $case[2]) { " - said: $why" })"
}

# ---- the loading run: the save's own living beings, then a rest, a ride, a death, a rest and a ride
function New-Load([string]$Name, [switch]$Anew) {
    $from = ConvertFrom-Json -InputObject $records[$Name]; $script:base = (Row $from 'save').result.lives; $script:f = 1000; $script:t = 5000.0; $dead = $Name -clike '*-deadsave'; $script:log = New-Object 'System.Collections.Generic.List[object]'; $script:stepId = 'load'
    $names = @($script:base.PSObject.Properties.Name); $rows = New-Object 'System.Collections.Generic.List[object]'
    function Look([bool]$Gone, [int]$Hp = 30) { $all = ConvertFrom-Json (ConvertTo-Json $script:base -Depth 9)
        foreach ($unit in $names) { $l = $all.$unit; $l.n = $script:log.Count; $l.frame = $script:f; $l.seconds = $script:t; $away = $Gone -and $unit -ceq 'riderMount'; $h = $(if ($away) { -200 } elseif ($unit -ceq 'riderMount') { $Hp } else { 30 })
            $l.life = $(if ($away) { 'Dead' } else { 'Conscious' }); $l.conscious = -not $away; $l.controllable = -not $away; $l.awake = -not $away; $l.conditions = @($(if ($away) { 'Unconscious' })); $l.dead = $away; $l.finallyDead = $away; $l.hp = $h; $l.damage = 30 - $h }
        return $all }
    function Add([string]$Id, [string]$Do, $Result) { $script:stepId = $Id; $rows.Add([ordered]@{ id = $Id; do = $Do; f = $script:f; result = $Result; done = [ordered]@{ f = $script:f + 9 } }); $script:f += 10; $script:t += 7 }
    function Night([string]$Id, [bool]$Gone) {
        $script:stepId = $Id; $start = $script:f; $script:f++; $lives = @{}; foreach ($unit in $names) { $lives[$unit] = 'up' }; if ($Gone) { $lives['riderMount'] = 'gone' }
        $r = [ordered]@{ at = 'field'; area = '15204920895b4c54a9ac88c58cff10bf'; gameHoursBefore = 10.0; gameHoursAfter = 18.5; from = $script:log.Count; before = Look $Gone }; $script:f += 100
        Log-Recovery $names $lives 'Camp' $false $null; $r.evening = Look $false $(if ($Gone) { 1 } else { 30 }); $r.healedByParty = @(); $script:f += 100
        $r.phases = @(,@($script:f, 'Rest/Sleep/CampProcess/False')); Log-Night $names $lives 'Sleep' $false; $script:f += 5; Log-End; $r.to = $script:log.Count
        $r.window = [ordered]@{ startsRest = $true }; $r.rations = [ordered]@{ needed = 6; had = 0; before = 6; after = 0 }
        $script:f += 60; $script:t += 30600; $r.after = Look $false; $script:f += 200; $script:t += 6.1; $r.later = Look $false; $r.autosave = [ordered]@{ restored = $true }
        $rows.Add([ordered]@{ id = $Id; do = 'camp'; f = $start; result = $r; done = [ordered]@{ f = $script:f } }); $script:f += 10; $script:t += 7
    }
    function Ride([string]$Up, [string]$Off, [int]$N) { Add $Up 'mount' ([ordered]@{ pair = [ordered]@{ id = "0000000$N-3333-4333-8333-333333333333"; generation = $N; rider = 'id-rider'; mount = $script:base.riderMount.id }; held = $true }); Add $Off 'dismount' ([ordered]@{ dismounted = $true }) }
    function Ranked([string]$Pet, [int]$Level = 3) { return [ordered]@{ owner = 'id-rider'; level = $Level; experience = 5000; rank = $Level; source = 'a' * 32; givers = @([ordered]@{ progression = 'a' * 32; levels = @(1..20) }); grants = @('b' * 32); due = @(0,2,3,3)[$Level]; pet = $Pet; petLevel = 3; petExperience = 5000; petNext = 9000 } }
    Add 'settings' 'policy' ([ordered]@{ policy = [ordered]@{ effective = [ordered]@{ trueDeath = $true; deathDoorCondition = $false } } })
    foreach ($id in 'loaded','still') { Add $id 'observe' ([ordered]@{ life = Look $dead; rank = Ranked 'id-riderMount' }) }
    if ($Anew) {
        # The game takes its actor through a revival, sends the old animal away and grants another; from here on the names are the new one's.
        $script:stepId = 'retrain'; $null = Log 'try' (Pair 'rider' 'up'); $null = Log 'resurrected' (Pair 'rider' 'up'); $dead = $false
        Add 'retrain' 'retrain' ([ordered]@{ rankBefore = Ranked 'id-riderMount'; commits = @(foreach ($level in 1..3) { Ranked 'id-granted' $level }); rankAfter = Ranked 'id-granted'; mount = @('id-riderMount','id-granted'); sheet = [ordered]@{ archetypes = @('GendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b') } })
        $text = (ConvertTo-Json $script:base -Depth 9) -creplace '"id-riderMount"', '"id-granted"'; $script:base = ConvertFrom-Json $text; Add 'retrained' 'observe' ([ordered]@{ life = Look $false; others = @(); rank = Ranked 'id-granted' })
    }
    Add 'away' 'travel' ([ordered]@{}); Night 'camp' $dead; Add 'woke' 'observe' ([ordered]@{ life = Look $false }); Ride 'up' 'off' 1
    if (-not $Anew) {
    Add 'follow' 'walk' ([ordered]@{ goal = @(9.0, 0.0, 0.0); ai = $true; before = @(@(0.0, 0.0, 0.0), @(1.5, 0.0, 0.0), 1.5); selected = @('rider'); orders = @('UnitFollow'); after = @(@(9.0, 0.0, 0.0), @(6.8, 0.0, 0.0), 2.2) })
    $script:stepId = 'dies'; $hurt = Look $false; Log-Death 'riderMount' $true; Add 'dies' 'strike' ([ordered]@{ foe = [ordered]@{ id = 'id-foe'; blueprint = 'x'; hostile = $true }; fight = @($true, $true, $true, $true); deal = [ordered]@{ by = 'id-foe'; to = 'id-riderMount'; asked = 60; share = 1.0; damage = 60; from = 30; left = -30 }; removed = $true; peace = $script:f; hurt = $hurt; killed = (Look $true).riderMount; left = Look $true }); Add 'lying' 'observe' ([ordered]@{ life = Look $true }); Night 'camp-again' $true
    Add 'woke-again' 'observe' ([ordered]@{ life = Look $false }); Ride 'up-again' 'off-again' 2 }
    Add 'end' 'observe' ([ordered]@{ life = Look $false; others = @(); rank = Ranked $(if ($Anew) { 'id-granted' } else { 'id-riderMount' }) })
    $whole = ConvertTo-Json -Depth 20 -Compress -InputObject $script:log.ToArray(); if ($Anew) { $rowsNow = ConvertFrom-Json $whole; foreach ($one in $rowsNow) { if ($one.step -cnotin 'load','loaded','still','retrain') { $new = (ConvertTo-Json $one -Depth 9) -creplace '"id-riderMount"', '"id-granted"'; $script:log[$one.n - 1] = ConvertFrom-Json $new } } }
    $settled = [ordered]@{ nativeLoadFailures = 0; loadInFlight = $false }
    return ConvertTo-Json -Depth 20 -Compress -InputObject ([ordered]@{ bearBoarCold = [ordered]@{ producer = "cav08-plan-$Name-01"; riderId = 'id-rider'; mountId = 'id-riderMount'; profileId = 'recovery'; finished = $true; admitted = $true; loads = 1; writes = 0
        restoration = $settled; restorationAfter = $settled; life = (Lives-Record); recovery = [ordered]@{ policy = [ordered]@{ restored = $true }; released = $true }; steps = $rows.ToArray()
        controls = [ordered]@{ shells = 4; bindings = 4; requests = 4; accepted = 4; rejected = 0; refused = 0 } } })
}
function New-LoadRequest([string]$Name) { return ConvertFrom-Json (ConvertTo-Json -Depth 9 ([ordered]@{ scenario = 'bearboar-cold'; runId = ('cav08-recovery-cold-' + ($Name -creplace '^recovery-', '') + '-01'); cavalierCold = [ordered]@{ producerRunId = "cav08-plan-$Name-01"; mainId = 'id-main'; ownerId = 'id-owner'; petId = 'id-ownerMount'; manual = [ordered]@{ sha256 = 'd' * 64 } }
    bearBoarCold = [ordered]@{ riderId = 'id-rider'; mountId = 'id-riderMount'; profileId = 'recovery'; waitSeconds = 0; expect = 'on-foot'; transfer = 'none'; roof = $false } })) }
$loads = @{}
function Loaded([string]$Name, [scriptblock]$Edit, [switch]$Anew) {
    $cold = ConvertFrom-Json -InputObject $loads[$Name + $(if ($Anew) { 'r' })]; $request = New-LoadRequest $Name; if ($Anew) { $request.runId += 'r' }; if ($Edit) { $null = . $Edit $cold.bearBoarCold $request }
    $fixture = [pscustomobject]@{ plan = [pscustomobject]@{ steps = (ConvertFrom-Json -InputObject $records[$Name]).steps } }
    return (@((Reason { Assert-KmcBearBoarColdRequest $request }), (Reason { Assert-KmcBearBoarColdEvidence $request $cold }), (Reason { Assert-KmcBearBoarCold $request $cold $fixture })) | Where-Object { $_ }) -join ' || '
}
foreach ($name in 'recovery-horse-deadsave','recovery-horse-wellsave') { $loads[$name + 'r'] = New-Load $name -Anew; $why = Loaded $name $null -Anew; Check (-not $why) "${name}: a right loading run that retrains its owner$(if ($why) { " - said: $why" })" }
foreach ($name in 'recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave','recovery-horse-newsave') { $loads[$name] = New-Load $name; $why = Loaded $name $null; Check (-not $why) "${name}: a right loading run$(if ($why) { " - said: $why" })" }
$stays = { param($b) Set-Unmarked $b.life (Row $b 'camp') 'riderMount' }
foreach ($case in @(
    @('recovery-horse-deadsave','the defect itself: the Horse of the save stays dead after the rest','*the first rest: *riderMount back 0 times*still lies dead*',$stays),
    @('recovery-ridingdog-deadsave','the same of the Riding Dog','*the first rest: *riderMount back 0 times*still lies dead*',$stays),
    @('recovery-horse-deadsave','a load that revives','*a load revives nobody: *does not lie finally dead*',{ param($b) $l = (Row $b 'still').result.life.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true }),
    @('recovery-horse-deadsave','another Horse after the first rest','*the first rest: *not its owner''s one companion*',{ param($b) (Row $b 'woke').result.life.riderMount.id = 'id-new' }),
    @('recovery-horse-deadsave','a name lost over the restart','*loaded riderMount changed its customName*',{ param($b) foreach ($s in 'loaded','still') { (Row $b $s).result.life.riderMount.customName = $null } }),
    @('recovery-horse-deadsave','a first rest that also tries the living Horse of the earlier save','*the first rest: camp revived somebody who was alive: ''try'' of ownerMount in camp*',{ param($b) & $extra $b 'camp' 'try' 'ownerMount' }),
    @('recovery-ridingdog-deadsave','a first rest that also revives the main character','*the first rest: camp revived somebody who was alive: ''resurrected'' of main in camp*',{ param($b) & $extra $b 'camp' 'resurrected' 'main' }),
    @('recovery-horse-deadsave','a second rest that also tries the living Horse of the earlier save','*the second rest: camp-again revived somebody who was alive: ''try'' of ownerMount in camp-again*',{ param($b) & $extra $b 'camp-again' 'try' 'ownerMount' }),
    @('recovery-ridingdog-wellsave','a second rest that also revives the main character','*the second rest: camp-again revived somebody who was alive: ''resurrected'' of main in camp-again*',{ param($b) & $extra $b 'camp-again' 'resurrected' 'main' }),
    @('recovery-horse-deadsave','a revival of the living after the last rest','*the second rest: camp-again revived somebody who was alive: ''resurrected'' of ownerMount in end*',{ param($b) Put $b.life $b.steps $b.life.rows[-1].n @{ k = 'resurrected'; step = 'end'; unit = 'ownerMount'; id = 'id-ownerMount' } }),
    @('recovery-horse-deadsave','a second rest that brings nobody back','*the second rest: *riderMount back 0 times*',{ param($b) Mute $b.life 'camp-again' @('try','resurrected') }),
    @('recovery-horse-deadsave','a Horse that lived for a moment while the save loaded','*a load revives nobody: riderMount was brought back in load*',{ param($b) Put $b.life $b.steps 0 @{ k = 'life'; step = 'load'; f = 900; s = 1.0; unit = 'riderMount'; id = 'id-riderMount'; state = 'Dead'; was = 'Conscious' }; Put $b.life $b.steps 0 @{ k = 'life'; step = 'load'; f = 900; s = 1.0; unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Dead' } }),
    @('recovery-horse-deadsave','a Horse that lived for a moment on the way to the field','*a load revives nobody: riderMount was brought back in away*',{ param($b) Put $b.life $b.steps 0 @{ k = 'resurrected'; step = 'away'; f = 1030; s = 1.0; unit = 'riderMount'; id = 'id-riderMount' } }),
    @('recovery-horse-deadsave','a Horse that lived for a moment between its second death and the rest','*the second rest: riderMount was brought back before camp-again*',{ param($b) Put $b.life $b.steps (Logged $b.life 'dies' 'life')[-1].n @{ k = 'life'; step = 'lying'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Dead' } }),
    @('recovery-horse-deadsave','a marked Horse of the save that the game never tried','*the first rest: *never tried*',{ param($b) & $stays $b; foreach ($call in Logged $b.life 'camp' 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq 'riderMount') { $one.resurrectOnRest = 1 } } } }),
    @('recovery-horse-deadsave','a Horse of the save that the attempt left dead','*the first rest: *left it dead*',{ param($b) Set-Refused $b.life (Row $b 'camp') 'riderMount' }),
    @('recovery-horse-deadsave','a rest of the loading run whose calls came after its step','*the first rest: *lies outside its step*',{ param($b) $c = Row $b 'camp'; $c.done.f = $c.f }),
    @('recovery-horse-deadsave','a step of the loading run without its end','*steps are out of order*',{ param($b) (Row $b 'still').done = $null }),
    @('recovery-horse-deadsave','the owner of the saved Horse without it in the game''s choice','*the first rest: *choice in camp*does not know riderMount*',{ param($b) (Asked $b.life 'camp' 'riderMount').other.pet = $null }),
    @('recovery-horse-deadsave','a second rest that looks at the look before it','*the second rest: *no later look at riderMount than lying*',{ param($b) $c = Row $b 'camp-again'; $c.f = (Row $b 'lying').result.life.riderMount.frame; $c.result.before.riderMount.frame = $c.f }),
    @('recovery-horse-deadsave','a run that lost its custody','*lost its custody*',{ param($b) $b | Add-Member custodyLost 'gone' }),
    @('recovery-horse-deadsave','a watch that was not taken back','*was not taken back*',{ param($b) $b.recovery.released = $false }),
    @('recovery-horse-deadsave','a Horse that did not die again','*the second death: *does not lie finally dead*',{ param($b) (Row $b 'dies').result.killed.finallyDead = $false }),
    @('recovery-horse-deadsave','a cancelled rest','*cancelled, cut short*',{ param($b) (Logged $b.life 'camp' 'finished')[0].succeeded = $false }),
    @('recovery-horse-deadsave','a ride that did not last','*ridden after each rest: *did not last*',{ param($b) (Row $b 'up').result.held = $false }),
    @('recovery-horse-deadsave','a second ride of the first pair','*is the pair that died*',{ param($b) (Row $b 'up-again').result.pair.id = (Row $b 'up').result.pair.id }),
    @('recovery-horse-deadsave','a step left out','*declared steps in order*',{ param($b) $b.steps = @($b.steps | Where-Object { $_.id -cne 'lying' }) }),
    @('recovery-horse-deadsave','a run that wrote','*without a write*',{ param($b) $b.writes = 1 }),
    @('recovery-horse-deadsave','settings that were not returned','*were not returned*',{ param($b) $b.recovery.policy.restored = $false }),
    @('recovery-horse-deadsave','another Manual than the writer''s','*not told the pair and Manual*',{ param($b, $q) $q.cavalierCold.manual.sha256 = 'f' * 64 }),
    @('recovery-horse-deadsave','a load that expects a restored pair','*begins on foot*',{ param($b, $q) $q.bearBoarCold.expect = 'restored' }),
    @('recovery-horse-wellsave','a healthy Horse that a rest revives','*revived somebody who was alive*',{ param($b) $row = (Logged $b.life 'camp' 'recover')[0]; Put $b.life $b.steps $row.n @{ k = 'resurrected'; unit = 'riderMount'; id = 'id-riderMount'; recovery = $row.n } }),
    @('recovery-horse-wellsave','a healthy Horse that loads dead','*The companion (loaded) is Dead*',{ param($b) $l = (Row $b 'loaded').result.life.riderMount; $l.life = 'Dead'; $l.dead = $true; $l.finallyDead = $true; $l.conscious = $false }))) {
    $why = Loaded $case[0] $case[3]; Check ($why -clike $case[2]) "refused: $($case[1])$(if ($why -cnotlike $case[2]) { " - said: $why" })"
}
foreach ($case in @(
    @('recovery-horse-deadsave',$false,'a companion that stays behind','*it follows its owner: *the companion 0 m*',{ param($b) $f = (Row $b 'follow').result; $f.after[1] = $f.before[1]; $f.after[2] = 7.5 }),
    @('recovery-horse-deadsave',$false,'a companion that was ordered along','*not the owner''s alone*',{ param($b) (Row $b 'follow').result.selected = @('rider','riderMount') }),
    @('recovery-horse-deadsave',$false,'a companion whose own mind was off','*not the owner''s alone*',{ param($b) (Row $b 'follow').result.ai = $false }),
    @('recovery-horse-deadsave',$false,'a second death out of a fight','*not in a fight with a hostile*',{ param($b) (Row $b 'dies').result.fight[2] = $false }),
    @('recovery-horse-deadsave',$false,'a second death by its owner''s hand','*not the hostile''s own damage*',{ param($b) (Row $b 'dies').result.deal.by = 'id-rider' }),
    @('recovery-horse-deadsave',$false,'a second death by less than its hit points','*not the hostile''s own damage*',{ param($b) $d = (Row $b 'dies').result.deal; $d.damage = 20; $d.left = 10 }),
    @('recovery-horse-deadsave',$false,'a second death whose fight never ended','*was not over*',{ param($b) (Row $b 'dies').result.peace = $null }),
    @('recovery-horse-deadsave',$false,'a loaded Horse of another rank','*The load: owner level 3, rank 5*',{ param($b) (Row $b 'loaded').result.rank.rank = 5 }),
    @('recovery-horse-newsave',$false,'a saved new Horse with 15,000 experience at the end','*The end: *with 15000 of 9000*',{ param($b) (Row $b 'end').result.rank.petExperience = 15000 }),
    @('recovery-horse-deadsave',$true,'a retraining that kept the dead Horse','*kept the companion the rider had*',{ param($b) (Row $b 'retrain').result.mount = @('id-riderMount','id-riderMount') }),
    @('recovery-horse-wellsave',$true,'a retrained Horse of level 5','*The retraining, after it: *companion level 5 with 15000*',{ param($b) $k = (Row $b 'retrain').result.rankAfter; $k.petLevel = 5; $k.petExperience = 15000 }),
    @('recovery-horse-wellsave',$true,'the old Horse still there after the retraining','*is still in the world (retrained)*',{ param($b) (Row $b 'retrained').result.others = @([pscustomobject]@{ id = 'id-riderMount'; leaving = $false }) }),
    @('recovery-horse-deadsave',$true,'a rest that also revives the new Horse','*revived somebody who was alive*',{ param($b) $row = (Logged $b.life 'camp' 'recover')[0]; Put $b.life $b.steps $row.n @{ k = 'resurrected'; unit = 'riderMount'; id = 'id-granted'; recovery = $row.n } }),
    @('recovery-horse-deadsave',$true,'a retraining that revived the old Horse','*riderMount was brought back in retrain*',{ param($b) Put $b.life $b.steps (Logged $b.life 'retrain' 'try')[0].n @{ k = 'resurrected'; step = 'retrain'; unit = 'riderMount'; id = 'id-riderMount' } }))) {
    $why = Loaded $case[0] $case[4] -Anew:$case[1]; Check ($why -clike $case[3]) "refused: $($case[2])$(if ($why -cnotlike $case[3]) { " - said: $why" })"
}
# ---- the whole record of a plan run through the reader of every plan run (Assert-KmcCavalierPlanEvidence): made from the same records
$guids = @{}
function Get-Guid([string]$Name) { if (-not $guids[$Name]) { $guids[$Name] = ('{0:x8}-3333-4333-8333-333333333333' -f ($guids.Count + 1)) }; return $guids[$Name] }
function New-Whole([string]$Name, [string]$RunId) {
    $rec = ConvertFrom-Json -InputObject ([regex]::Replace($records[$Name], '"id-([A-Za-z-]+)"', { param($m) '"' + (Get-Guid $m.Groups[1].Value) + '"' })); $plan = Read-Plan $Name; $pick = Get-KmcCavalierPlanSelection $RunId; $at = 0
    foreach ($row in $rec.steps) {
        $row | Add-Member events $at; $at += @($rec.events | Where-Object { $_.step -ceq $row.id }).Count; $row | Add-Member t 1.0; $row.done = [pscustomobject]@{ events = $at; f = $row.done.f; t = 1.0 }
        if ($row.do -cin $script:KmcPlanInjected) { $row.result | Add-Member injected $true }
    }
    $foundation = $(if (Test-KmcPlanFoundation $RunId 'cav08-minimal-horse-02' '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a') { @('cav08-minimal-horse-02','4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a') } else { @('cav02-foundation-horse-01','eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba') })
    $actors = [ordered]@{}; foreach ($who in @($plan.actors.PSObject.Properties.Name)) { $want = $plan.actors.$who; $actors[$who] = [ordered]@{ levels = @(1..$want.level); sheet = [ordered]@{ level = $want.level; cavalier = $want.level; orders = @($want.order); archetypes = @() } } }
    $control = [ordered]@{ id = $rec.units.main.id; hasPet = $false; cavalierLevel = 0 }; $source = [ordered]@{ fileName = 'Manual_1_KMC_CAV.zks'; internalName = 'KMC_CAV'; gameId = 'game'; gameName = 'x'; area = 'c' * 32; length = 10; sha256 = $foundation[1] }
    $input1 = [ordered]@{ producerRunId = $foundation[0]; manual = $source; mainId = $rec.units.main.id; ownerId = $rec.units.owner.id; petId = $rec.units.ownerMount.id }
    $played = [ordered]@{ identity = [ordered]@{ name = $pick['name']; sha256 = $pick['sha256']; manifestSha256 = $pick['manifestSha256']; version = 1; steps = @($plan.steps).Count }; steps = $rec.steps; events = @($rec.events); forced = @(); errors = @(); units = $rec.units; actors = $actors; life = $rec.life
        publication = [ordered]@{ withdrawnExact = $true; autoLevelRestored = $true }; diceReleased = $true; recovery = [ordered]@{ policy = [ordered]@{ restored = $true }; released = $true }
        finish = [ordered]@{ peace = $true; selection = $true; mounted = 0; marks = 0; drained = @(0,0,0,0); unusedDice = 0; mode = [ordered]@{ modeRestored = $true; autoEndRestored = $true; turnBased = $false }; controls = [ordered]@{ shells = 0; bindings = 0; requests = 0; accepted = 0; rejected = 0 } } }
    $manual = Get-KmcPlanField (Get-KmcPlanField (Get-KmcPlanField $rec.steps[-1] 'result') 'saved') 'manual'
    $fixture = [ordered]@{ runId = $RunId; candidate = 'e' * 40; dll = 'f' * 64; sourceRun = $foundation[0]; sourceSha256 = $foundation[1]; rider = $input1.ownerId; horse = $input1.petId; control = $input1.mainId; stage = 13; levels = @(); controlIdentityBefore = $control; controlIdentityAfter = $control; plan = $played
        cleanup = [ordered]@{ pairAiRestored = $true; pauseRestored = $true; errors = @() } }
    if ($manual) { $fixture.checkpoint = [ordered]@{ manual = $manual; callbacks = 1; loads = 1; writes = 1; inputSha256 = $foundation[1]; inCombat = $false } }
    return ConvertFrom-Json (ConvertTo-Json -Depth 40 -Compress ([ordered]@{ request = [ordered]@{ runId = $RunId; scenario = 'cavalier-plan'; commit = 'e' * 40; dllSha256 = 'f' * 64; transactionToken = '7' * 64; cavalierCold = $input1; cavalierPlan = $pick }
        game = [ordered]@{ runId = $RunId; scenario = 'cavalier-plan'; commit = 'e' * 40; dllSha256 = 'f' * 64; transactionToken = '7' * 64; status = 'PASS'; saveRequestCount = 1; loadRequestCount = 1; registeredRelationshipShellCount = 0; relationshipProcessBindingCount = 0; nativeCastRequestCount = 0; dispatchAcceptedCount = 0; dispatchRejectedCount = 0
            cavalierIsolatedCold = [ordered]@{ combatFixture = $fixture } } }))
}
# The baseline as it is expected: the shared camp brings the stock Dog back, both Horses stay dead, and the run stops where it would mount one. Each animal is
# judged for itself, the run as a whole fails, and what a stopped run never wrote does not stop its reader.
$whole = New-Whole 'recovery-horse' 'cav08-plan-recovery-horse-01'; $p = $whole.game.cavalierIsolatedCold.combatFixture.plan
$stopped = [Array]::IndexOf(@($p.steps | ForEach-Object { $_.id }), 'horse-up'); $p.steps = @($p.steps[0..$stopped]); $p.steps[-1].result = [pscustomobject]@{ error = 'the mount' }; $p.steps[-1].PSObject.Properties.Remove('done')
foreach ($unit in 'riderMount','ownerMount') { & $dead ([pscustomobject]@{ steps = $p.steps; life = $p.life }) $unit; $w = (Row $p 'woke').result.life; $n = $w.$unit.n; $w.$unit = ConvertFrom-Json (ConvertTo-Json (Row $p 'lying').result.life.$unit -Depth 9); $w.$unit.n = $n }
foreach ($field in 'finish','publication') { $p.PSObject.Properties.Remove($field) }
$why = Reason { Assert-KmcCavalierPlanEvidence $whole.request $whole.game.cavalierIsolatedCold }; $said = @([string]$why -split ' \|\| ')
Check ($why -clike 'Native plan evidence failed*' -and @($said | Where-Object { $_ -clike '*steps: * of * steps were executed*' }).Count -eq 1) "a run that stopped is read and fails as a whole$(if ($why -cnotlike 'Native plan evidence failed*') { " - said: $why" })"
foreach ($case in @(@('the chosen Horse comes back as it was','riderMount'), @('the Horse of the earlier save comes back as it was','ownerMount'))) { $one = @($said | Where-Object { $_ -clike "*case $($case[0]): *$($case[1]) back 0 times*still lies dead; the game skipped it, because it carries no mark*" }); Check ($one.Count -eq 1) "the stopped run names what became of $($case[1])$(if (!$one.Count) { " - said: $why" })" }
$one = @($said | Where-Object { $_ -clike '*case the stock Dog comes back*' -or $_ -clike '*case the camp is one full rest*' -or $_ -clike '*case the three companions die*' }); Check ($one.Count -eq 0) "and holds that the same camp was whole and brought the stock Dog back$(if ($one.Count) { " - said: $one" })"

# The watch over the lives in an ordinary plan, and in one that never opened any.
foreach ($case in @(@('stayed, by its own word',{ param($p) $p.life.released = $false },'*was not taken back*'), @('stayed, by the receipt',{ param($p) $p.recovery.released = $false },'*was not taken back*'), @('has no word of its end',{ param($p) $p.life.PSObject.Properties.Remove('released') },'*was not taken back*'), @('is missing',{ param($p) $p.PSObject.Properties.Remove('life') },'*does not belong to the death settings*'))) {
    $x = New-Whole 'recovery-horse' 'cav08-plan-recovery-horse-01'; $null = & $case[1] $x.game.cavalierIsolatedCold.combatFixture.plan; $why = Reason { Assert-KmcCavalierPlanEvidence $x.request $x.game.cavalierIsolatedCold }
    Check ($why -clike $case[2]) "an ordinary recovery plan fails when its watch $($case[0])$(if ($why -cnotlike $case[2]) { " - said: $why" })"
}
$x = New-Whole 'recovery-horse' 'cav08-plan-recovery-horse-01'; $why = Reason { Assert-KmcCavalierPlanEvidence $x.request $x.game.cavalierIsolatedCold }; Check ($why -cnotlike '*watch over the lives*' -and $why -cnotlike '*death settings*') "and says nothing of it when it was taken back (the writer below passes whole)$(if ($why -clike '*watch over*') { " - said: $why" })"

# ---- the writer of a recovery save, admitted on its own evidence by every check of a plan run, whichever build it was
Check ((Test-KmcPlanCampWalk 'UnitApproachCamp' 'camp') -and (Test-KmcPlanCampWalk 'UnitMoveTo' 'camp') -and -not (Test-KmcPlanCampWalk 'UnitApproachCamp' 'wait') -and -not (Test-KmcPlanCampWalk 'UnitMoveTo' 'wait') -and -not (Test-KmcPlanCampWalk 'UnitAttack' 'camp')) 'the party walks to a camp in the step of that camp, and does nothing else there unordered'
$writer = 'cav08-plan-recovery-ridingdog-wellsave-01'; $load = 'cav08-recovery-cold-ridingdog-wellsave-01'; $lab = Join-Path ([IO.Path]::GetTempPath()) ('kmc-recovery-' + [guid]::NewGuid().ToString('N'))
function Put-Json([string]$Path, $Value) { Write-KmcJsonAtomic $Path (ConvertFrom-Json (ConvertTo-Json $Value -Depth 40 -Compress)) }
function New-Entry([string]$Run = $writer, [string]$Status = 'completed') { return [ordered]@{ kind = 'native'; selection = "cavalier-plan/recovery-ridingdog-wellsave/launch/$Run"; launch = $true; status = $Status } }
function Write-Ledger([string]$Name, $Entries, [string]$Id = $Name) { Put-Json (Join-Path $lab "runtime-state/workflow-budgets/$Name.json") ([ordered]@{ schemaVersion = 1; budgetId = $Id; entries = @($Entries) }) }
function Admit([scriptblock]$Edit, [scriptblock]$Ledgers = { Write-Ledger 'one' @(New-Entry) }) {
    if (Test-Path -LiteralPath $lab) { Remove-Item -LiteralPath $lab -Recurse -Force }
    $evidence = Join-Path $lab "runtime-evidence/$writer"; $root = [IO.Path]::GetFullPath((Join-Path $lab "runtime-staging/persistence-$writer")); $saves = Join-Path $root 'Saved Games'
    foreach ($d in $evidence, $saves, (Join-Path $lab 'runtime-state/run-transactions'), (Join-Path $lab 'runtime-state/workflow-budgets')) { [void][IO.Directory]::CreateDirectory($d) }
    $x = New-Whole 'recovery-ridingdog-wellsave' $writer; $x.request | Add-Member evidenceRoot $evidence; $f = $x.game.cavalierIsolatedCold.combatFixture; $saved = (Row $f.plan 'save').result.saved
    if ($Edit) { $null = . $Edit $x }
    $said = [IO.Path]::Combine($saves, 'Manual_1_KMC_CAV.zks'), [IO.Path]::Combine($saves, 'Manual_2_KMC_RECOVERY.zks'); [IO.File]::WriteAllText($said[0], 'foundation'); [IO.File]::WriteAllText($said[1], 'a living Dog'); $sha = Get-KmcSha256 $said[1]
    foreach ($m in $f.checkpoint.manual, $saved.manual) { $m.sha256 = $sha; $m.length = (Get-Item -LiteralPath $said[1]).Length }
    $game = Join-Path $evidence 'runtime-game-result.json'; Put-Json $game $x.game; Put-Json (Join-Path $evidence 'runtime-request.json') $x.request
    Put-Json (Join-Path $evidence 'runtime-result.json') ([ordered]@{ runId = $writer; transactionToken = '7' * 64; scenario = 'cavalier-plan'; commit = 'e' * 40; dllSha256 = 'f' * 64; status = 'PASS'; saveProtectionPassed = $true; modsRestored = $true; errors = @(); gameResultSha256 = (Get-KmcSha256 $game) })
    Put-Json (Join-Path $evidence 'cavalier-profile-settled.json') ([ordered]@{ runId = $writer; profileRestoredAndVerified = $true }); Put-Json (Join-Path $lab "runtime-state/run-transactions/$writer.json") ([ordered]@{ runId = $writer; token = '7' * 64; phase = 'restored'; restorationErrors = @() })
    Put-Json (Join-Path $evidence 'isolated-campaign-root.json') ([ordered]@{ root = $root; runId = $writer; unexpectedLeaves = @(); savedGames = @([ordered]@{ name = 'Manual_1_KMC_CAV.zks'; directory = $false; length = 10; sha256 = $x.request.cavalierCold.manual.sha256 }, [ordered]@{ name = 'Manual_2_KMC_RECOVERY.zks'; directory = $false; length = (Get-Item -LiteralPath $said[1]).Length; sha256 = $sha }) })
    $null = & $Ledgers
    # The foundation's bytes cannot be made up: here its own file answers with the pinned hash, and every other file with its true one.
    $script:foundationFile = $said[0]; $script:foundationSha = [string]$x.request.cavalierCold.manual.sha256
    $script:source = $null; return Reason { $script:source = Get-KmcBearBoarColdSource $lab $null $writer $sha $load }
}
$trueHash = (Get-Command Get-KmcSha256).ScriptBlock
function Get-KmcSha256([string]$Path) { if ($script:foundationFile -and [IO.Path]::GetFullPath($Path) -ceq [IO.Path]::GetFullPath($script:foundationFile)) { return $script:foundationSha }; return & $trueHash $Path }
# A list of plans of another day: this run and plan stand in it as now, another plan does not.
$earlier = { param($x) $c = $x.request.cavalierPlan; $list = ConvertFrom-Json $c.manifest; $list.plans = @($list.plans | Where-Object { $_.name -cne 'recovery-rise' }); $c.manifest = ConvertTo-Json $list -Depth 6 -Compress; $c.manifestSha256 = Get-KmcPlanHash $c.manifest; $x.game.cavalierIsolatedCold.combatFixture.plan.identity.manifestSha256 = $c.manifestSha256 }
$f = $null
try {
    $script:foundationFile = $null
    $why = Admit $null; Check ($null -eq $why -and $script:source.commit -ceq 'e' * 40 -and $script:source.pair.mountId -ceq (Get-Guid 'riderMount')) "the writer of a recovery save is admitted$(if ($why) { " - said: $why" })"
    $why = Admit $earlier; Check ($null -eq $why) "and so is one of an earlier build with its own list of plans$(if ($why) { " - said: $why" })"
    foreach ($case in @(
        @('a list of plans that is not the one it names','*list of plans is not the one it names*',{ param($x) & $earlier $x; $x.request.cavalierPlan.manifest += ' ' }),
        @('an earlier list that gave the run another plan','*gives this run another plan*',{ param($x) $c = $x.request.cavalierPlan; $list = ConvertFrom-Json $c.manifest; @($list.plans | Where-Object { $_.name -ceq 'recovery-ridingdog-wellsave' })[0].sha256 = '9' * 64; $c.manifest = ConvertTo-Json $list -Depth 6 -Compress; $c.manifestSha256 = Get-KmcPlanHash $c.manifest }),
        @('another executed plan','*executed plan sha256*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.identity.sha256 = '9' * 64 }),
        @('another foundation','*identity: Source, candidate or actor differs*',{ param($x) $x.request.cavalierCold.producerRunId = 'cav02-foundation-horse-02'; $x.game.cavalierIsolatedCold.combatFixture.sourceRun = 'cav02-foundation-horse-02' }),
        @('another owner of the earlier Horse','*identity: Source, candidate or actor differs*',{ param($x) $x.request.cavalierCold.ownerId = $x.request.cavalierCold.mainId }),
        @('another earlier Horse','*misnamed*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.units.ownerMount.id = Get-Guid 'stranger' }),
        @('a game of another build','*identity: Source, candidate or actor differs*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.dll = '9' * 64 }),
        @('a run that left out a step','*steps were executed*',{ param($x) $q = $x.game.cavalierIsolatedCold.combatFixture.plan; $q.steps = @($q.steps | Where-Object { $_.id -cne 'quiet' }) }),
        @('a run with a fault in its trace','*empty or faulted*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.errors = @('x') }),
        @('a watch that stayed in the game, by its own word','*watch over the lives was not taken back*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.life.released = $false }),
        @('a watch that stayed in the game, by the receipt','*watch over the lives was not taken back*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.recovery.released = $false }),
        @('a watch without a receipt','*watch over the lives was not taken back*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.recovery.PSObject.Properties.Remove('released') }),
        @('settings that were not returned','*death settings were not returned*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.recovery.policy.restored = $false }),
        @('a companion that did not die in it','*case the companion dies for good*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.life.rows = @() }),
        @('a run without its end','*restored: *',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.PSObject.Properties.Remove('finish') }))) {
        $script:foundationFile = $null; $why = Admit $case[2]; Check ($why -clike $case[1]) "no writer: $($case[0])$(if ($why -cnotlike $case[1]) { " - said: $why" })"
    }
    foreach ($case in @(
        @('no ledger names it','*in 0 ledger entries*',{ Write-Ledger 'one' @() }),
        @('the current ledger and a second one','*in 2 ledger entries*',{ Write-Ledger 'companion-now' @(New-Entry); Write-Ledger 'two' @(New-Entry) }),
        @('one ledger that names it twice','*in 2 ledger entries*',{ Write-Ledger 'one' @((New-Entry), (New-Entry)) }),
        @('a launch that failed','*no completed launch*',{ Write-Ledger 'one' @(New-Entry $writer 'failed') }),
        @('a launch still running','*no completed launch*',{ Write-Ledger 'one' @(New-Entry $writer 'running') }),
        @('an entry that launched nothing','*no completed launch*',{ $e = New-Entry; $e.launch = $false; Write-Ledger 'one' @($e) }),
        @('a ledger under another name','*not the budget it is named for*',{ Write-Ledger 'one' @(New-Entry) 'two' }),
        @('a ledger that cannot be read beside the right one','*cannot be read*',{ Write-Ledger 'one' @(New-Entry); [IO.File]::WriteAllText((Join-Path $lab 'runtime-state/workflow-budgets/zwei.json'), "{ `"entries`": [ `"cavalier-plan/x/launch/$writer`"") }))) {
        $script:foundationFile = $null; $why = Admit $null $case[2]; Check ($why -clike $case[1]) "no launch: $($case[0])$(if ($why -cnotlike $case[1]) { " - said: $why" })"
    }
    # The earlier list is this route's alone: the same reader refuses it to every other caller and every other run.
    $script:foundationFile = $null; $x = New-Whole 'recovery-ridingdog-wellsave' $writer; $null = & $earlier $x
    Check ((Reason { Assert-KmcCavalierPlanEvidence $x.request $x.game.cavalierIsolatedCold }) -clike '*manifestSha256 is not the reviewed one*') 'an ordinary verdict accepts no earlier list of plans'
    $x = New-Whole 'recovery-horse' 'cav08-plan-recovery-horse-01'; $null = & $earlier $x; Check ((Reason { Assert-KmcCavalierPlanEvidence $x.request $x.game.cavalierIsolatedCold -EarlierManifest }) -clike '*Only the writer of a recovery save*') 'and no run that writes no recovery save may have one'
} finally { $script:foundationFile = $null; if (Test-Path -LiteralPath $lab) { [IO.Directory]::Delete($lab, $true) } }

# ---- the launch phase that holds a loading run, and that the launcher can take back
$state = Join-Path ([IO.Path]::GetTempPath()) ('kmc-recovery-phase-' + [guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($state)
try {
    foreach ($wrong in @(@('cavalier-plan', $load), @('cavalier-own-cold', $load), @('bearboar-cold', $writer), @('bearboar-cold', 'cav08-dwarfhorse-cold-04'), @('bearboar-cold', 'cav08-recovery-cold-ridingdog-wellsave-05'))) { Check ((Reason { New-KmcActiveColdPhase $state $wrong[0] $wrong[1] }) -ceq 'Not an admitted active reload.' -and @(Get-ChildItem -LiteralPath $state).Count -eq 0) "no launch phase for $($wrong[1]) as $($wrong[0])" }
    $live = New-KmcActiveColdPhase $state 'bearboar-cold' $load
    try { Check ($live.CanWrite -and (Reason { New-KmcActiveColdPhase $state 'bearboar-cold' $load }) -and -not (Test-Path -LiteralPath (Join-Path $state 'cavalier-publication-authorization.json'))) 'a loading run gets one phase, which nobody else can take and which publishes nothing' } finally { $live.Dispose() }
    $launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))
    Check ($launcher.Contains('$passageColdPhase -or $recoveryColdPhase) -and') -and $launcher.Contains('} elseif ($markColdPhase -or $passageColdPhase -or $recoveryColdPhase) {')) 'the launcher checks for a stale phase before a loading run and opens its own'
} finally { [IO.Directory]::Delete($state, $true) }
# ---- the compiled harness itself, as a part of this test: its own output, build and exit stand in the same record
# (What a child writes to its error stream would end this script under Stop: its exit code and its words are judged below instead.)
function Start-Engine([string]$Script, [string]$Build) { $ErrorActionPreference = 'Continue'; $said = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $Script -Configuration $Build 2>&1 | ForEach-Object { [string]$_ }); return [pscustomobject]@{ code = $LASTEXITCODE; said = $said } }
# The build it is told is the build it runs: in a tree that has only one of the two, the other is refused and never replaced by it.
$tree = Join-Path ([IO.Path]::GetTempPath()) ('kmc-recovery-build-' + [guid]::NewGuid().ToString('N')); $at = Join-Path $tree 'worktrees/one'
try {
    foreach ($d in 'scripts/cavalier','bin/Release') { [void][IO.Directory]::CreateDirectory((Join-Path $at $d)) }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Test-CompanionRecoveryEngine.ps1') -Destination (Join-Path $at 'scripts'); foreach ($name in 'Start-CavalierGate.ps1','Load-CavalierProbe.ps1','CompanionRecoveryProbe.cs') { Copy-Item -LiteralPath (Join-Path $PSScriptRoot "cavalier/$name") -Destination (Join-Path $at 'scripts/cavalier') }
    Copy-Item -LiteralPath ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../environment-intake.json'))) -Destination $tree; [IO.File]::WriteAllText((Join-Path $at 'bin/Release/KingmakerMountedCombat.dll'), 'an older Release build')
    $other = Start-Engine (Join-Path $at 'scripts/Test-CompanionRecoveryEngine.ps1') 'Debug'; $text = ($other.said -join '') -replace '\s', ''
    Check ($other.code -ne 0 -and $text -like '*Builtproductmissing:*\bin\Debug\KingmakerMountedCombat.dll*') "a Debug selection never runs the Release build beside it (exit $($other.code))"
}
finally { if (Test-Path -LiteralPath $tree) { Remove-Item -LiteralPath $tree -Recurse -Force } }
Check ((Get-Command (Join-Path $PSScriptRoot 'Test-CompanionRecovery.ps1')).Parameters.ContainsKey('Configuration')) 'and the tiers hand their selection to this test'
$run = Start-Engine (Join-Path $PSScriptRoot 'Test-CompanionRecoveryEngine.ps1') $Configuration; $engine = $run.said; $code = $run.code; $engine
Check (@($engine | Where-Object { $_ -cmatch "^  Compiled harness: $Configuration, DLL [0-9a-f]{64}$" }).Count -eq 1) "the compiled part ran the $Configuration build"
Check ($code -eq 0 -and @($engine | Where-Object { $_ -cmatch '^  Companion recovery engine probe: PASS=[1-9][0-9]* FAIL=0$' }).Count -eq 1) "the compiled recovery harness passes its own test (exit $code)"
Write-Output "Companion recovery: $($script:pass) passed, $($script:fail) failed"
if ($script:fail) { exit 1 }
