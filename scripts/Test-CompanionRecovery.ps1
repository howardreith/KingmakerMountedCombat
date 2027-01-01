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
# Whose companion the owner has lost: from then on neither has the other, in any look; and how each unit is now (New-Record keeps lists of its own).
$lost = @(); $lives = @{}
function Id([string]$Unit) { return "id-$Unit" + $(if ($script:first -ccontains $Unit) { '-first' }) }
$seated = @{}
# What a unit is: until a retraining an owner's animal is the one that the plan hired. Outside a plan's own record everybody is as in a loaded save.
function Kind-Of([string]$Unit) {
    $known = Get-Variable units -ValueOnly -ErrorAction Ignore; $first = Get-Variable hired -ValueOnly -ErrorAction Ignore; $owner = $Unit -creplace 'Mount$', ''
    if ($script:first -ccontains $Unit -and $first -and $first.ContainsKey($owner)) { return $first[$owner] }; if ($known -is [Collections.IDictionary] -and $known.Contains($Unit)) { return Get-KmcPlanGuid $known[$Unit].blueprint }
    return $(if ($Unit -clike '*Mount') { '4016c7db400ab721ff125aef9e65e202' } elseif ($Unit -ceq 'main') { 'b5625271e8820de42ae05f1e5d05ec9b' } else { 'baaff53a675a84f4983f1e2113b24552' })
}
function Glance([string]$Unit, [string]$State) { $pet = $Unit -clike '*Mount' -and $lost -cnotcontains $Unit; $up = $State -cin 'up','one'
    return [ordered]@{ id = (Id $Unit); blueprint = (Kind-Of $Unit); isPet = $pet; master = $(if ($pet) { 'id-' + ($Unit -creplace 'Mount$', '') } else { $null }); pet = $(if ($Unit -cnotlike '*Mount' -and $Unit -cne 'main' -and $Unit -cnotlike 's-*' -and $lost -cnotcontains "${Unit}Mount") { Id "${Unit}Mount" } else { $null })
        life = $(if ($up) { 'Conscious' } else { 'Dead' }); conscious = $up; dead = -not $up; finallyDead = ($State -ceq 'gone'); hp = $(switch ($State) { 'up' { 30 } 'returned' { 3 } 'one' { 1 } default { -200 } }); damage = $(switch ($State) { 'up' { 0 } 'returned' { 27 } 'one' { 29 } default { 230 } }); party = ($Unit -cnotlike 's-*'); listed = $true
        deathDoor = $false; resurrectOnRest = $(if ($Unit -clike 's-*') { 0 } else { 1 }); forceKill = $false; nonLethal = 0; maxHp = 30; constitution = 14; negativeLevels = 0; conditions = @($(if (-not $up) { 'Unconscious' })); generation = $seated[($Unit -creplace 'Mount$', '')]; inGame = $true; inState = $true; awake = $up; hidden = $false; view = $true; controllable = $up; area = 'c' * 32 } }
function Pair([string]$Unit, [string]$State) { return @{ unit = $Unit; id = (Id $Unit); is = (Glance $Unit $State); other = $(if ($lost -ccontains $Unit -or $lost -ccontains "${Unit}Mount") { $null } elseif ($Unit -clike '*Mount') { Glance ($Unit -creplace 'Mount$', '') 'up' } elseif ($Unit -cne 'main' -and $Unit -cnotlike 's-*') { Glance "${Unit}Mount" $(if ($lives.ContainsKey("${Unit}Mount")) { $lives["${Unit}Mount"] } else { 'up' }) } else { $null }) } }
function Log-Death([string]$Unit, [bool]$Permanent) { if ($Permanent) { $null = Log 'finally' (Pair $Unit 'gone') }; $null = Log 'life' ((Pair $Unit $(if ($Permanent) { 'gone' } else { 'dead' })) + @{ state = 'Dead'; was = 'Conscious' }) }
# One rest of the game: its recovery of the dead, its night, its end. $Lives: the state of each unit, changed as the rest changes it.
function Log-Recovery($Names, $Lives, [string]$Phase, [bool]$Scripted, $Interval) {
    $call = Log 'recover' @{ phase = $Phase; scripted = $Scripted; others = 0; strangers = @(); roster = @(foreach ($unit in $Names) { [pscustomobject]((Pair $unit $Lives[$unit]) + @{ finallyDead = ($Lives[$unit] -ceq 'gone'); resurrectOnRest = 1 }) }) }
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
    # Into a record where nothing happened yet it goes with the frame of its step.
    $first = $(if (@($Record.rows).Count) { @($Record.rows)[0] } else { $at = @($Steps | Where-Object { $_.id -ceq $Row['step'] })[0]; [pscustomobject]@{ f = $at.f; s = 1.0; step = $at.id } })
    $near = @($first) + @($Record.rows | Where-Object { $_.n -le $After }); $near = $near[-1]; $new = [ordered]@{ n = $After + 1; f = $near.f; s = $near.s; step = $near.step }; foreach ($key in $Row.Keys) { $new[$key] = $Row[$key] }
    $Record.rows = @(@($Record.rows) + [pscustomobject]$new | Sort-Object { [int]$_.n })
}
function Mute($Record, [string]$Step, [string[]]$Kinds, [string]$Unit) { foreach ($one in $Record.rows) { if ($one.step -ceq $Step -and $Kinds -ccontains $one.k -and (-not $Unit -or $one.unit -ceq $Unit)) { $one.k = 'muted' } } }
function Logged($Record, [string]$Step, [string]$Kind, [string]$Unit = '') { return @($Record.rows | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind -and (-not $Unit -or $_.unit -ceq $Unit) }) }
function Set-Size($Run, [string]$Step, [string]$Unit, [string]$Size) { @((Row $Run $Step).result.units | Where-Object { $_.unit -ceq $Unit })[0].size = $Size }
# The defect: the game finds no mark on this one and passes over it, in the evening and in the night.
function Set-Unmarked($Record, $Row, [string]$Unit) {
    foreach ($look in 'evening','after','later') { $old = Get-KmcPlanField $Row.result $look; if ($null -ne $old) { $n = $old.$Unit.n; $frame = $old.$Unit.frame; $seconds = $old.$Unit.seconds; $old.$Unit = ConvertFrom-Json (ConvertTo-Json $Row.result.before.$Unit -Depth 9); $old.$Unit.n = $n; $old.$Unit.frame = $frame; $old.$Unit.seconds = $seconds } }
    Mute $Record $Row.id @('try','resurrected','rest') $Unit
    foreach ($call in Logged $Record $Row.id 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq $Unit) { $one.finallyDead = $true; $one.resurrectOnRest = 0; Set-Gone $one.is } }; foreach ($one in $call.ended) { if ($one.unit -ceq $Unit) { $one.finallyDead = $true; Set-Gone $one.is } } }
}
function Set-Gone($Look) { $Look.life = 'Dead'; $Look.conscious = $false; $Look.dead = $true; $Look.finallyDead = $true; $Look.hp = -200; $Look.damage = 230 }
# Due for its revival, tried by the game in the evening, and left dead by the attempt.
function Set-Refused($Record, $Row, [string]$Unit) {
    $try = (Logged $Record $Row.id 'try' $Unit)[0]; Set-Unmarked $Record $Row $Unit; $try.k = 'try'; $try.left = ConvertFrom-Json (ConvertTo-Json $try.is); $try.done = $try.n
    foreach ($call in Logged $Record $Row.id 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq $Unit) { $one.resurrectOnRest = 1 } } }
}
# The game's choice of one unit, in the evening's call.
function Asked($Record, [string]$Step, [string]$Unit) { return @((Logged $Record $Step 'recover')[0].roster | Where-Object { $_.unit -ceq $Unit })[0] }
# A curse, fatigue and a carried disease: only the last outlives a death, only the curse a night of the living.
$curse = 'caae9592917719a41b601b678a8e6ddf'; $tired = 'e6f2fc5d73d88064583cb828801212f4'; $carries = 'd97e60ae53bb37742beb787678cb9552'
# Another state of the companion in both snapshots of a save.
$shown = { param($r, $up, $hp) $s = (Row $r 'save').result; foreach ($m in $s.atSave.mount, $s.committed.mount) { $m.conscious = $up; $m.dead = -not $up; $m.hp = $hp } }
# The pair as BearBoarPair writes it down, on foot, of the same moment as a look at everybody.
# The one feature that gives a companion, as PlanCompanionRow writes it.
function Feature-Of([string]$Blueprint) { foreach ($one in $script:KmcPlanMounts.Values) { if ($one[1] -ceq $Blueprint) { return $one[0] } } }
function Granted([string]$Owner, [string]$Pet, [string]$Blueprint, [int]$Rank, [int]$Level, [string]$Feature = (Feature-Of $Blueprint)) {
    $grows = $(if ($Blueprint -cin '4016c7db400ab721ff125aef9e65e202','b7a14f25d3c94e0d8e6f1a2c5d90e431','54cf380dee486ff42b803174d1b9da1b') { 4 } else { 7 })
    return [ordered]@{ ownerLevel = $Level; feature = $Feature; rank = $Rank; upgradeAt = $grows; id = $Pet; blueprint = $Blueprint; level = $script:RecoveryDue[$Rank][0]; size = 'Large'; upgraded = ($Rank -ge $grows)
        ownership = [ordered]@{ owner = $Owner; petId = $Pet; spawnedId = $Pet; masterId = $Owner; master = $Owner; sources = 1; active = $true; ofOwner = @($Pet); ofKind = @($Pet) } }
}
function Snapshot($Lives) {
    $two = @(foreach ($unit in 'rider','riderMount') { $l = $(if ($Lives -is [pscustomobject]) { $Lives.$unit } else { $Lives[$unit] }); $big = $(if ($unit -ceq 'riderMount' -and [string]$l.blueprint -cne 'b7a14f25d3c94e0d8e6f1a2c5d90e431') { 'Large' } else { 'Medium' })
        [ordered]@{ id = $l.id; name = $l.name; customName = $l.customName; blueprint = $l.blueprint; size = $big; originalSize = $big; level = $l.level; hp = $l.hp; conscious = $l.conscious; dead = $l.dead; inGame = $l.inGame; inState = $l.inState } })
    return [ordered]@{ frame = $script:f; rider = $two[0]; mount = $two[1]; mounted = $false; activePair = $false; pairState = $null; pairId = $null; pairGeneration = $null; pairRider = $null; pairMount = $null; profile = 'some-seat-v1'; petOfRider = $two[1].id; masterOfMount = $two[0].id; granted = (Granted ([string]$two[0].id) ([string]$two[1].id) ([string]$two[1].blueprint) ([int]$two[0].level) ([int]$two[0].level)); inCombat = $false; paused = $false; mode = 'Default'; gameSeconds = $script:t
        residue = [ordered]@{ views = $true; poses = 0; carried = $false; points = 0; owned = 0; held = $null } }
}
# A record of the plan as a world without fault would write it.
function New-Record([string]$Name) {
    $plan = Read-Plan $Name; $frame = 100; $n = 0; $time = 1000.0
    $person = 'CustomCompanion:baaff53a675a84f4983f1e2113b24552'; $units = [ordered]@{ owner = [ordered]@{ id = 'id-owner'; blueprint = $person }; ownerMount = [ordered]@{ id = 'id-ownerMount'; blueprint = 'AnimalCompanionUnitHorse:4016c7db400ab721ff125aef9e65e202' }; main = [ordered]@{ id = 'id-main'; blueprint = 'PregenFighterLevel1:b5625271e8820de42ae05f1e5d05ec9b' } }
    foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $units[$actor] = [ordered]@{ id = "id-$actor"; blueprint = $person }; $units[$actor + 'Mount'] = [ordered]@{ id = "id-${actor}Mount"; blueprint = "AnimalCompanionUnit$($plan.actors.$actor.mount):" + $script:KmcPlanMounts[[string]$plan.actors.$actor.mount][1]; size = $(switch ([string]$plan.actors.$actor.mount) { 'Horse' { 'Large' } 'Leopard' { 'Small' } default { 'Medium' } }) } }
    # The size an animal is bound with is of its owner's first level; what a look finds later has the lasting growth of the level the plan gives.
    $sizes = @{}; foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $kind = [string]$plan.actors.$actor.mount; $sizes[$actor + 'Mount'] = $(if ($kind -ceq 'Leopard') { if ($plan.actors.$actor.level -ge 4) { 'Medium' } else { 'Small' } } elseif ($kind -ceq 'Horse' -or ($kind -cne 'RidingDog' -and $plan.actors.$actor.level -ge 7)) { 'Large' } else { 'Medium' }) }; $sizes['ownerMount'] = 'Large'
    $script:first = @($plan.steps | Where-Object { [string]$_.do -ceq 'retrain' } | ForEach-Object { [string]$_.actor + 'Mount' })
    $actors = [ordered]@{}; foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $kind = Get-KmcPlanField $plan.actors.$actor 'archetype'; $actors[$actor] = [ordered]@{ sheet = [ordered]@{ archetypes = @($(if ($kind) { 'GendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b' })) } } }
    # The companion a plan gives a retrained Fighter by the game's own companion feature.
    foreach ($step in $plan.steps) { $gift = @{ 'e992949eba096644784592dc7f51a5c7' = 'ef4e6551044872b4cb99dff10f707971'; 'f9ef7717531f5914a9b6ecacfad63f46' = 'f9df16ffd0c8cec4d99a0ae6f025a3f8' }[[string](Get-KmcPlanField $step 'fact')]; if ($gift) { $units[[string]$step.unit + 'Mount'].blueprint = "AnimalCompanionUnit:$gift"; $sizes[[string]$step.unit + 'Mount'] = 'Medium' } }
    $names = @($units.Keys); $names_ = @{}; $lives = @{}; $events = New-Object 'System.Collections.Generic.List[object]'; $steps = @(); $permanent = $true; $ridden = @{}; $services = @{}; $counts = @{}
    $seated = @{}; $lost = @(); $turnBased = $false; $script:round = 0; $script:ring = @(); $script:at = -1; $script:one = $false; $door = $false; $doored = @(); $levels = @{}; $ails = @{}; $hurt = @{}; foreach ($unit in $names) { $lives[$unit] = 'up'; $ails[$unit] = @(); $levels[$unit] = 3 }; $script:log = New-Object 'System.Collections.Generic.List[object]'
    # The people of the earlier save are of level 1, the plan's own of the level it gives them; an animal's level and experience are what the owner's rank makes.
    $classes = @{}; $worth = @(0,0,2000,5000,9000,15000,23000,35000); $levels['owner'] = 1; $levels['ownerMount'] = 2; $levels['main'] = 1; foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $levels[$actor] = [int]$plan.actors.$actor.level; $levels["${actor}Mount"] = $script:RecoveryDue[[int]$plan.actors.$actor.level][0]; $classes[$actor] = 'Cavalier' }
    function Rank-Of([string]$Owner) { return $(if ($classes[$Owner] -ceq 'Ranger') { $levels[$Owner] - 3 } else { $levels[$Owner] }) }
    function Life([string]$Unit, [string]$State, [int]$Hp = 30) {
        $up = $State -ceq 'up'; if ($hurt.ContainsKey($Unit)) { $Hp = $hurt[$Unit] }; $pet = $Unit -clike '*Mount'; $master = $(if ($pet) { 'id-' + ($Unit -creplace 'Mount$', '') } else { $null })
        return [ordered]@{ n = $script:log.Count; isPet = $pet; party = ($Unit -cnotlike 's-*'); listed = $true; awake = $up; nonLethal = 0; constitution = 14; negativeLevels = 0; conditions = @($(if (-not $up) { 'Unconscious' }; if ($doored -ccontains $Unit) { 'DeathDoor' })); generation = $seated[($Unit -creplace 'Mount$', '')]
            frame = $script:f; seconds = $script:t; id = (Id $Unit); ai = $true; blueprint = (Kind-Of $Unit); name = $(if ($names_[$Unit]) { $names_[$Unit] } else { $Unit }); customName = $names_[$Unit]; portrait = $null
            life = $(if ($up) { 'Conscious' } else { 'Dead' }); conscious = $up; dead = -not $up; finallyDead = ($State -ceq 'gone'); deathDoor = ($doored -ccontains $Unit); resurrectOnRest = $(if ($Unit -clike 's-*') { 0 } else { 1 }); forceKill = $false
            hp = $(if ($up) { $Hp } else { -200 }); damage = $(if ($up) { 30 - $Hp } else { 230 }); maxHp = 30; attributeDamage = 0; attributeDrain = 0; controllable = $up; inGame = $true; inState = $true; hidden = $false; view = $true
            at = @(0.0, 0.0, 0.0); level = $levels[$Unit]; experience = $worth[$levels[$Unit]]; master = $master; pet = $(if (-not $pet -and $Unit -cne 'main' -and $Unit -cnotlike 's-*' -and $lost -cnotcontains "${Unit}Mount") { Id "${Unit}Mount" } else { $null }); petsOfMaster = $(if ($pet) { ,@(Id $Unit) } else { $null }); area = 'c' * 32
            features = @('one:1','two:2') + @($(if (-not $pet -and $Unit -cne 'main') { "1670990255e4fe948a863bafd5dbda5d:$(Rank-Of $Unit)" })) + @($(if (-not $pet -and $Unit -cne 'main' -and $Unit -cnotlike 's-*' -and $lost -cnotcontains "${Unit}Mount") { Bound-By $Unit })) + @($(if ($pet -and $levels[$Unit] -eq 4) { $(if ((Get-KmcPlanGuid $units[$Unit].blueprint) -ceq '4016c7db400ab721ff125aef9e65e202') { '98e651899e6278d938de77af1d69bd32:1' } else { 'e31d6f08a95c47b2b8c4f27a6d10e5c7:1' }) })); buffs = @($ails[$Unit]); equipment = @() }
    }
    # What gives an owner the animal: a Cavalier has his mount's progression with it.
    function Bound-By([string]$Owner) {
        $kind = Get-KmcPlanGuid $units["${Owner}Mount"].blueprint; $class = $(if ($classes.ContainsKey($Owner)) { $classes[$Owner] } else { 'Cavalier' })
        switch ($class) { 'Ranger' { '7db7c50677e39f09feef56f3831fc723:1' } 'Druid' { '5c8e2b9a417f4d63a1d07e3bf26c9184:1' } 'Fighter' { foreach ($gift in $script:RecoveryGifts.Keys) { if ($script:RecoveryGifts[$gift] -ceq $kind) { "${gift}:1" } } } default { "$($script:RecoveryBond.progression):1"; "$(Feature-Of $(if ($hired -and $hired.ContainsKey($Owner)) { $hired[$Owner] } else { $kind })):1" } }
    }
    function All([int]$Hp = 30) { $rows = [ordered]@{}; foreach ($unit in $names) { if ($lost -cnotcontains $unit) { $rows[$unit] = Life $unit $lives[$unit] $Hp } }; return $rows }   # whom an owner has lost is no unit of the plan any more
    function Strangers { return ,@(foreach ($unit in $lost) { $all = Life $unit $lives[$unit] $(if ($script:one) { 1 } else { 30 }); $one = Glance $unit 'up'; foreach ($field in @($one.Keys)) { $one[$field] = $all[$field] }; $one.blueprint = $all.blueprint; $one.isPet = $false; $one.master = $null; $one.masterId = $null; $one.summoner = $null; $one.leaving = $false; $one.level = $all.level; $one }) }   # PlanStrangers: the log's look and these five
    # The turns of a fight: everybody in the order of the rolls, round after round; a ridden animal begins with its rider, and who is down is passed over.
    function Until-Turn([string]$Who) {
        for ($i = 0; $i -lt 40; $i++) {
            if ($script:at -ge 0) { Event 'turn' @{ unit = $script:ring[$script:at]; phase = 'end'; turn = @($script:round, $script:ring[$script:at], [double]$script:round) } }
            do { $script:at++; if ($script:at -ge $script:ring.Count) { $script:at = 0; $script:round++ }; $unit = $script:ring[$script:at] } while (($unit -clike '*Mount' -and $seated.ContainsKey(($unit -creplace 'Mount$', ''))) -or ($lives.ContainsKey($unit) -and $lives[$unit] -cne 'up') -or ($script:round -eq 0 -and ($unit -ceq 'main' -or $unit -clike 't-*')))
            $script:f++; Event 'turn' @{ unit = $unit; phase = 'start'; turn = @($script:round, $unit, [double]$script:round) }; if ($seated.ContainsKey($unit)) { Event 'turn' @{ unit = "${unit}Mount"; phase = 'start'; turn = @($script:round, $unit, [double]$script:round) } }
            if ($unit -ceq $Who) { return }
        }
        throw "$Who never had a turn"
    }
    function Event([string]$Kind, [hashtable]$With) { $script:n++; $row = [ordered]@{ n = $script:n; f = $script:f; k = $Kind; step = [string]$step.id }; foreach ($key in $With.Keys) { $row[$key] = $With[$key] }; $events.Add($row) }
    $worn = @{}; $script:left = $null; $script:his = 0.0; $unranked = @(foreach ($step in $plan.steps) { if ([string](Get-KmcPlanField $step 'fact') -cin 'e992949eba096644784592dc7f51a5c7','f9ef7717531f5914a9b6ecacfad63f46') { $levels[[string]$step.unit + 'Mount'] = 0; [string]$step.unit + 'Mount' } })
    $script:f = $frame; $script:n = $n; $script:t = $time
    $fresh = $null
    # The kind an owner was hired with; what a plan gives him later is the unit's.
    $hired = @{}; foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $hired[$actor] = $script:KmcPlanMounts[[string]$plan.actors.$actor.mount][1] }
    # The companion rank as the driver reads it, of a level 3 owner unless another level of a retraining is named.
    function Ranked([string]$Owner, [string]$Pet, [int]$Level = 3) { $gives = Feature-Of $(if ($hired.ContainsKey($Owner)) { $hired[$Owner] } else { Get-KmcPlanGuid $units["${Owner}Mount"].blueprint }); return [ordered]@{ frame = $script:f; owner = "id-$Owner"; level = $Level; experience = 5000; rank = $Level; source = $(if ($Level -gt 1) { $script:RecoveryBond.progression } else { $null }); givers = @([ordered]@{ progression = $script:RecoveryBond.progression; levels = @(2..20) }); grants = @($(if ($gives) { $gives } else { 'b' * 32 })); due = @(0,2,3,3,4,5,6,6)[$Level]; pet = $Pet; petLevel = @(0,2,3,3,4,5,6,6)[$Level]; petExperience = @(0,2000,5000,5000,9000,15000,23000,23000)[$Level]; petNext = @(0,5000,9000,9000,15000,23000,35000,35000)[$Level] } }
    # Each level an owner gained from the first on; one whom the loaded save already held gained none here, and may have come with a dead companion.
    foreach ($actor in @($actors.Keys)) {
        $kept = (Get-KmcPlanField $plan.actors.$actor 'saved') -eq $true; if ($kept) { $actors[$actor].saved = $true; $actors[$actor].levels = @() }
        $actors[$actor].ranks = @(foreach ($level in $(if ($kept) { 3 } else { 1..[int]$plan.actors.$actor.level })) { Ranked $actor (Id "${actor}Mount") $level })
        $actors[$actor].granted = Granted "id-$actor" (Id "${actor}Mount") $hired[$actor] ([int]$plan.actors.$actor.level) ([int]$plan.actors.$actor.level)
    }
    if ($Name -clike '*-redeadsave') { $lives['riderMount'] = 'gone' }; if (Get-KmcRecoveryInput "cav08-plan-$Name-01") { $names_['riderMount'] = 'Bramble' }
    # One unit's row in a step inside a fight: where it is, and what it has spent of its standard, move and swift action.
    function Spent([string]$Unit, [double]$At, $Actions) { return [ordered]@{ unit = $Unit; at = @($At, 0.0, 0.0); combat = $true; life = 'Conscious'; actions = @($Actions) } }
    # What a step writes down of a unit beside the looks: whether it lives and with what, as the step begins, as it ends, and as an observation asks.
    function State([string]$Unit, [int]$Frame) { $foe = $Unit -clike 't-*'; $l = $(if (-not $foe) { Life $Unit $lives[$Unit] }); return [ordered]@{ unit = $Unit; f = $Frame; life = $(if ($foe) { 'Conscious' } else { $l.life }); hp = $(if ($foe) { 3000 } else { $l.hp }) } }
    function Stated($Rows, $States, $About) { foreach ($state in $States) { if ($About -cnotcontains $state.unit -and @($Rows | ForEach-Object { $_.unit }) -cnotcontains $state.unit) { continue }; $its = @($Rows | Where-Object { $_.unit -ceq $state.unit }); if ($its.Count) { foreach ($field in 'f','life','hp') { $its[0][$field] = $state[$field] } } else { $Rows += $state } }; return ,@($Rows) }
    foreach ($step in $plan.steps) {
        if ([string]$step.do -cne 'observe') { $fresh = $null }
        $script:stepId = [string]$step.id; $script:f += 10; $script:t += 1; $from = $script:f; $result = [ordered]@{}; $before = @(); $after = @()
        $about = @(foreach ($field in 'actor','target','unit') { $who = [string](Get-KmcPlanField $step $field); if ($who -clike 't-*' -or ($who -and $lives.ContainsKey($who) -and $lost -cnotcontains $who)) { $who } } ) | Select-Object -Unique; $first_ = @(@($lives.Keys) + 't-foe' | ForEach-Object { State $_ $from })
        $dies = $(if (Get-KmcPlanField $step 'kills') { [string]$(if ($step.do -ceq 'inject') { $step.unit } else { $step.target }) })
        switch ([string]$step.do) {
            'policy' { $permanent = [string]$step.death -ceq 'permanent'; $door = [string]$step.death -ceq 'door'; $result.policy = [ordered]@{ effective = [ordered]@{ trueDeath = ($permanent -or $door); deathDoorCondition = $door } } }
            'travel' { $result.before = All; foreach ($grown in $unranked) { $levels[$grown] = 3; $null = Log 'rest' (Pair $grown 'up') }; $unranked = @(); $result.after = All }
            'levelUp' { $result.ranks = @(foreach ($level in [int]$levels[[string]$step.actor]..[int]$step.to) { Ranked ([string]$step.actor) (Id ([string]$step.actor + 'Mount')) $level }); $result.granted = Granted "id-$($step.actor)" (Id ([string]$step.actor + 'Mount')) (Get-KmcPlanGuid $units[[string]$step.actor + 'Mount'].blueprint) ([int]$step.to) ([int]$step.to); foreach ($unit in [string]$step.actor, ([string]$step.actor + 'Mount')) { $levels[$unit] = [int]$step.to }; $grown = [string]$step.actor + 'Mount'; $null = Log 'rest' (Pair $grown $lives[$grown]) }
            'rename' { $names_[[string]$step.unit] = [string]$step.name }
            'observe' { if (Get-KmcPlanField $step 'ability') { $result.targets = @(foreach ($unit in $step.units) { ,@([string]$unit, $false, ([string]$unit -ceq 'second')) }) } else { $everybody = All; $result.life = [ordered]@{}; foreach ($unit in $step.units) { if ($everybody.Contains([string]$unit)) { $result.life[[string]$unit] = $everybody[[string]$unit] } }; if ($fresh -and $result.life.Contains($fresh)) { $result.life[$fresh].awake = $false }; if (Get-KmcPlanField $step 'others') { $result.others = Strangers } }; $result.units = @(foreach ($unit in $step.units) { [ordered]@{ unit = [string]$unit; f = $from; life = $(if ($lives.ContainsKey([string]$unit)) { (State $unit $from).life } else { 'Conscious' }); hp = $(if ($lives.ContainsKey([string]$unit)) { (State $unit $from).hp } else { 3000 }); size = $(if ($sizes.ContainsKey([string]$unit)) { $sizes[[string]$unit] } else { 'Medium' }) } }) }
            'save' {
                $result.lives = All; $result.minds = [ordered]@{}; $result.mindsAfter = [ordered]@{}; foreach ($unit in 'rider','riderMount') { $result.minds[$unit] = [ordered]@{ own = $true; found = $false; now = $true }; $result.mindsAfter[$unit] = [ordered]@{ own = $true; found = $true; now = $false } } $away = $lives['riderMount'] -cne 'up'; $big = $(if ($Name -clike '*-ridingdog-*') { 'Medium' } else { 'Large' })
                $result.atSave = Snapshot $result.lives; $result.committed = Snapshot $result.lives; $big = $result.atSave.mount.size
                $result.saved = [ordered]@{ riderId = 'id-rider'; mountId = 'id-riderMount'; profile = 'recovery'; pairId = $null; riderSize = 'Medium'; mountSize = $big; mounted = $false; gameSeconds = $script:t; manual = [ordered]@{ fileName = (Get-KmcPlanSaveLeaf "cav08-plan-$Name-01"); internalName = (Get-KmcPlanSaveName "cav08-plan-$Name-01"); gameId = 'game'; gameName = 'x'; area = 'c' * 32; sha256 = 'd' * 64; length = 1000 } }
            }
            'mount' {
                if (Get-KmcPlanField $step 'refuse') { $idle = [ordered]@{ rider = @(0.0, 0.0, 0.0); mount = @(0.0, 0.0, 0.0) }; $result.clicked = $false; $result.ordered = $false; $result.mounted = $false; $result.had = $idle; $result.has = $idle; $result.reason = 'Rider and Horse must both be alive and conscious.'; $own = $units[[string]$step.actor + 'Mount']; $result.target = [ordered]@{ offered = $true; id = $own.id; blueprint = (Get-KmcPlanGuid $own.blueprint); name = 'Animal'; master = $units[[string]$step.actor].id; riderOriginalSize = 'Medium'; ownPet = $own.id; supported = 'Horse'; polymorphed = $false; ownReady = $false }; $result.counted = [ordered]@{ shells = 0; bindings = 0; requests = 0; accepted = 0; rejected = 0; refused = 1 }; break }
                # Each relationship service of the product counts its own pairs, and a second pair at the same time is of another service: both may have number 1.
                $k = 0; while (@($services.Keys | Where-Object { $services[$_] -eq $k -and $seated.ContainsKey($_) }).Count) { $k++ }; $services[[string]$step.actor] = $k; $counts[$k] = 1 + $counts[$k]; $number = $counts[$k]
                $seated[[string]$step.actor] = $number; $result.pair = [ordered]@{ id = [guid]::NewGuid().ToString(); generation = $number; rider = 'id-' + $step.actor; mount = 'id-' + $step.actor + 'Mount' } }
            'dismount' { $result.dismounted = $true; $seated.Remove([string]$step.actor) }
            'mode' { $turnBased = [bool]$step.turnBased }
            'spawn' { if ($turnBased) { $script:round = 0; $script:at = -1; $script:ring = @($names) + [string]$step.as; $roll = 30; foreach ($unit in $script:ring) { $roll--; Event 'die' @{ rule = $script:n + 2; roll = 'initiative'; by = $unit; rolls = 1; die = 20; value = $roll - 10 }; Event 'init' @{ id = $script:n + 1; by = $unit; d20 = $roll - 10; modifier = 10; result = $roll } } } }
            'cast' { $called = [string]$step.as; $names = @($names) + $called; $lives[$called] = 'up'; $ails[$called] = @(); $levels[$called] = 1; $units[$called] = [ordered]@{ id = "id-$called"; blueprint = 'Creature:' + 'e' * 32 }; $result.summoned = Life $called 'up'; $result.summoned.controllable = $false; $result.summoned.conditions = @('CantMove','CantAct','Unlootable'); $result.summoned.buffs = @('6179bbe7a7b4b674c813dedbca121799'); $result.summoner = "id-$($step.actor)" }
            # The game's retraining calls its own Resurrect once on the owner, awake and unhurt: the recorded runs all have these two rows, in its first frame.
            'retrain' { $null = Log 'try' (Pair ([string]$step.actor) 'up'); $null = Log 'resurrected' (Pair ([string]$step.actor) 'up'); $now = [int]$levels[[string]$step.actor]; $result.rankBefore = Ranked ([string]$step.actor) (Id ([string]$step.actor + 'Mount')) $now; $hired.Remove([string]$step.actor)
                 $new = [string]$step.actor + 'Mount'; $classes[[string]$step.actor] = [string]$step.class; if ([string]$step.class -cne 'Fighter') { $levels[$new] = $script:RecoveryDue[(Rank-Of ([string]$step.actor))][0] }; $lives[$new] = 'up'; $result.before = [ordered]@{ archetypes = @() }; $was = Id $new; $script:first = @($script:first | Where-Object { $_ -cne $new }); $names_.Remove($new); $result.publication = [ordered]@{ withdrawnExact = $true; autoLevelRestored = $true }; Event 'speed' @{ unit = [string]$step.actor; v = 30 }; $result.mount = @($was, (Id $new)); $result.commits = @(foreach ($level in 1..$now) { Ranked ([string]$step.actor) (Id $new) $level }); $result.rankAfter = Ranked ([string]$step.actor) (Id $new) $now
                 if ([string]$step.class -ceq 'Cavalier') { $result.ranks = @(,(Ranked ([string]$step.actor) (Id $new) $now)) }
                 elseif ([string]$step.class -ceq 'Fighter') { foreach ($one in @($result.commits) + $result.rankAfter) { $one.rank = 0; $one.due = 0; $one.source = $null; $one.givers = @(); $one.grants = @(); foreach ($field in 'pet','petLevel','petExperience','petNext') { $one[$field] = $null } }; $result.mount = @($was, $null) }
                 else { $of = Rank-Of ([string]$step.actor); $made = Ranked ([string]$step.actor) (Id $new) $of; foreach ($field in 'rank','due','petLevel','petExperience','petNext') { $result.rankAfter[$field] = $made[$field] }; $result.rankAfter.grants = @($(if ([string]$step.class -ceq 'Ranger') { '7db7c50677e39f09feef56f3831fc723' } else { '5c8e2b9a417f4d63a1d07e3bf26c9184' })); $result.rankAfter.source = 'e' * 32; $result.rankAfter.givers = @([ordered]@{ progression = 'e' * 32; levels = @(1..20) }); $result.companionLevels = @(,(Granted "id-$($step.actor)" (Id $new) (Get-KmcPlanGuid $units[$new].blueprint) $of $now $(if ([string]$step.class -ceq 'Ranger') { '7db7c50677e39f09feef56f3831fc723' } else { '5c8e2b9a417f4d63a1d07e3bf26c9184' }))) }
                 $fresh = $new   # not yet on the game's list of the awake
                $result.sheet = [ordered]@{ archetypes = @($(if (Get-KmcPlanField $step 'archetype') { 'GendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b' })) } }
            'move' { if ($turnBased -and $script:at -ge 0) {
                    # One ground order inside the pair's turn: the animal's own move action, and nothing of its rider's.
                    $pet = [string]$step.actor + 'Mount'; $before = @((Spent ([string]$step.actor) 0 @(0.0, 0.0, 0.0)), (Spent $pet 0 @(0.0, 0.0, 0.0))); $after = @((Spent ([string]$step.actor) 4 @(0.0, 0.0, 0.0)), (Spent $pet 4 @(0.0, 0.974, 0.0)))
                    foreach ($phase in 'start','act','end') { $paid = @{}; if ($phase -ceq 'act') { $paid.paid = @(0.0, 0.974, 0.0) }; Event 'command' ($paid + @{ unit = $pet; phase = $phase; command = 70; type = 'UnitMoveTo'; result = 'Success'; turn = @($script:round, [string]$step.actor, [double]$script:round) }) }; $result.goal = @(4.1, 0.0, 0.0); $result.gap = 0.1; $result.orders = 1; $result.walks = @(,@(,@(4.372, 0, 50, 31, 30))); $result.allowed = [ordered]@{ ([string]$step.actor) = @(0.0, 0.0, 0); $pet = @(0.9741, 4.948, 31) }; $script:left = @(0.0, 0.974, 0.0); break }
                $result.goal = @(7.05, 0.0, 0.0); $result.gap = 0.05
                foreach ($unit in [string]$step.actor, ([string]$step.actor + 'Mount')) { $side = $(if ($unit -clike '*Mount') { 0.0 } else { 0.47 }); $before += [ordered]@{ unit = $unit; at = @(0.0, 0.0, $side) }; $after += [ordered]@{ unit = $unit; at = @(7.0, 0.0, $side) } } }
            'remove' { $script:at = -1; if (-not $permanent) { foreach ($unit in $names) { if ($lives[$unit] -ceq 'dead') { $lives[$unit] = 'up'; Event 'life' @{ unit = $unit; state = 'Conscious'; hp = 30 }; $null = Log 'life' ((Pair $unit 'up') + @{ state = 'Conscious'; was = 'Dead' }) } } } }
            'wait' {
                if ([string]$step.for -ceq 'turn') { Until-Turn ([string]$step.unit)
                    # The driver shows both of the pair whose turn it waited for: all spent at the last end, or never yet, and ready with nothing spent.
                    if ($seated.ContainsKey([string]$step.unit)) { $who = [string]$step.unit; $was = $(if ($worn.ContainsKey($who)) { @(6.0, 3.0, 6.0) } else { @(0.0, 0.0, 0.0) }); $before = @((Spent $who 4 $was), (Spent "${who}Mount" 4 $was)); $after = @((Spent $who 4 @(0.0, 0.0, 0.0)), (Spent "${who}Mount" 4 @(0.0, 0.0, 0.0))) } }
                elseif ([string]$step.for -ceq 'event' -and [string]$step.event -ceq 'attack' -and [string]$step.unit -clike '*Mount') {
                    # The animal's own part of its rider's held click, as native runs in turns record it: the rider's command ends, the animal's begins, its first
                    # swing falls with nothing spent, and the act shows the price. The Horse makes a full attack, the Riding Dog has its one bite.
                    $pet = [string]$step.unit; $who = $pet -creplace 'Mount$', ''; $since = @($steps | Where-Object { $_.id -ceq [string]$step.since })[0]; $prey = [string]@($plan.steps | Where-Object { [string]$_.id -ceq [string]$step.since })[0].target; $now = @($script:round, $who, [double]$script:round); $all = $pet -ceq 'riderMount'; $cost = @(6.0, $(if ($all) { 3.0 } else { 0.0 }), 0.0); $script:left = $cost; $script:his = 6.0
                    $mine = 700 + $script:n; $script:bite = @{ unit = $pet; to = $prey; command = $mine; type = 'MountedPairAttackCommand'; free = $false; action = 'Standard'; turn = $now; t = 1.0 }; $before = @((Spent $pet 4 @(0.0, 0.0, 0.0)), (Spent $who 4 @(6.0, 0.0, 0.0))); $after = @((Spent $pet 4 $cost), (Spent $who 4 @(6.0, 0.0, 0.0)))
                    Event 'command' @{ unit = $who; to = $prey; command = $since.result.order; type = 'MountedPairAttackCommand'; free = $false; action = 'Standard'; turn = $now; t = 1.0; phase = 'end'; result = 'Success' }; Event 'command' ($script:bite + @{ phase = 'start'; owed = 0.0; waiting = $false })
                    Event 'attack' @{ by = $pet; to = $prey; id = $mine + 1; order = $mine; number = 0; full = $all; charge = $false; opportunity = $false; turn = $now; t = 1.0; standing = [ordered]@{ $who = @(1, 1, 6.0, 0.0, 0.0, 0); $pet = @(1, 1, 0.0, 0.0, 0.0, 0) } }; 
                    # The bite of the Riding Dog tries to trip, for nothing, between its swing and the act.
                    if (-not $all) { $places = [ordered]@{ $who = @(1, 1, 6.0, 0.0, 0.0, 0); $pet = @(1, 1, 0.0, 0.0, 0.0, 0) }; Event 'maneuver' @{ by = $pet; to = $prey; id = $mine + 2; parent = $mine + 1; type = 'Trip'; d20 = 5; cmb = 7; cmd = 18; success = $false; autoFail = $false; sources = @(); source = 'RuleAttackWithWeapon'; turn = $now; t = 1.0; before = $places; standing = [ordered]@{ $who = @(1, 1, 6.0, 0.0, 0.0, 0); $pet = @(1, 1, 0.0, 0.0, 0.0, 0) } } }
                    Event 'command' ($script:bite + @{ phase = 'act'; paid = $cost }) } }
            # Stop ends the animal's command and changes nothing; the end of the turn uses up the rest of both.
            'stop' { $pet = [string]$step.actor + 'Mount'; $cost = $script:left; Event 'command' ($script:bite + @{ phase = 'end'; result = 'Interrupt' }); $before = @((Spent ([string]$step.actor) 4 @(6.0, 0.0, 0.0)), (Spent $pet 4 $cost)); $after = @((Spent ([string]$step.actor) 4 @(6.0, 0.0, 0.0)), (Spent $pet 4 $cost)) }
            'end' { $pet = [string]$step.actor + 'Mount'; if ($turnBased -and $seated.ContainsKey([string]$step.actor)) { $was = @(0.0, 0.0, 0.0); if ($script:left) { $was = $script:left }; $his = @($script:his, 0.0, 0.0); $before = @((Spent ([string]$step.actor) 4 $his), (Spent $pet 4 $was)); $after = @((Spent ([string]$step.actor) 4 @(6.0, 3.0, 6.0)), (Spent $pet 4 @(6.0, 3.0, 6.0))) }; $script:left = $null; $script:his = 0.0; $worn[[string]$step.actor] = $true }
            'inject' { if (Get-KmcPlanField $step 'unseats') { $seated.Remove(([string]$step.unit -creplace 'Mount$', '')) }; if (Get-KmcPlanField $step 'remove') { $gone = [string]$step.unit + 'Mount'; if ($lives[$gone] -ceq 'gone') { $lost += $gone; $result.released = "id-$gone"; $result.stays = $true } }
                if (@('fact','condition' | Where-Object { Get-KmcPlanField $step $_ }).Count) { $result.injected = $true }; $gift = [string](Get-KmcPlanField $step 'fact'); if ($gift -cin $curse, $tired, $carries) { $ails[[string]$step.unit] += $gift }; if ([string]$step.id -ceq 'collapse') { Event 'life' @{ unit = 'riderMount'; state = 'Unconscious'; hp = -5 }; $out = Pair 'riderMount' 'up'; $out.is.life = 'Unconscious'; $out.is.conscious = $false; $out.is.hp = -5; $out.is.damage = 35; $null = Log 'life' ($out + @{ state = 'Unconscious'; was = 'Conscious' }); Event 'life' @{ unit = 'riderMount'; state = 'Conscious'; hp = 30 }; $null = Log 'life' ((Pair 'riderMount' 'up') + @{ state = 'Conscious'; was = 'Unconscious' }) } }
            'attack' {
                if ($turnBased -and $script:at -ge 0 -and [string]$step.actor -cnotlike 't-*') {
                    # One standard action from the saddle, inside the pair's turn: one order, one swing, one act.
                    $who = [string]$step.actor; $pet = "${who}Mount"; $now = @($script:round, $who, [double]$script:round); $mine = 700 + $script:n; $same = @{ unit = $who; to = [string]$step.target; command = $mine; type = 'MountedPairAttackCommand'; free = $false; action = 'Standard'; turn = $now; t = 1.0 }
                    $before = @((Spent $who 4 @(0.0, 0.0, 0.0)), (Spent $pet 4 @(0.0, 0.0, 0.0))); $after = @((Spent $who 4 @(6.0, 0.0, 0.0)), (Spent $pet 4 @(0.0, 0.0, 0.0))); $result.acted = $true; $result.order = $mine
                    Event 'command' ($same + @{ phase = 'start'; owed = 0.0; waiting = $false }); Event 'attack' @{ by = $who; to = [string]$step.target; id = $mine + 1; order = $mine; number = 0; full = $false; charge = $false; opportunity = $false; turn = $now; t = 1.0; standing = [ordered]@{ $who = @(1, 1, 0.0, 0.0, 0.0, 0); $pet = @(1, 1, 0.0, 0.0, 0.0, 0) } }; Event 'command' ($same + @{ phase = 'act'; paid = @(6.0, 0.0, 0.0) }); break }
                # One ordered attack of a hostile: its order, the roll with whoever sits on the target, the damage, the attack and the act, all in one frame.
                $foe = [string]$step.actor; $prey = [string]$step.target; $order = 500 + 10 * $script:n; $man = $prey -creplace 'Mount$', ''; $same = @{ unit = $foe; to = $prey; command = $order; type = 'UnitAttack'; free = $false; action = 'Standard' }
                $before = @((Spent $foe 5 @(0.0, 0.0, 0.0)), (Spent $prey 0 @(0.0, 0.0, 0.0))); if ($man -cne $prey) { $before += Spent $man 0 @(0.0, 0.0, 0.0) }
                Event 'command' ($same + @{ phase = 'start' }); Event 'roll' @{ by = $foe; to = $prey; id = $order + 1; attack = $order + 2; hit = $true; around = $(if ($man -cne $prey -and $seated.ContainsKey($man)) { [ordered]@{ rider = $man; mount = (Id $prey) } } else { $null }) }
                Event 'deal' @{ by = $foe; to = $prey; id = $order + 3; roll = $order + 1; attack = $order + 2; damage = 230; hp = -200; fake = $false }; Event 'attack' @{ by = $foe; to = $prey; id = $order + 2; order = $order; number = 0; full = $false; charge = $false; opportunity = $false }; Event 'command' ($same + @{ phase = 'act' })
            }
            'camp' {
                $result.at = [string]$step.at; $result.area = $(if ($step.at -ceq 'field') { '15204920895b4c54a9ac88c58cff10bf' } else { 'ead426a6c23d39548a670ee515d77df4' })
                $script:f++; $result.gameHoursBefore = 10.0; $result.gameHoursAfter = 18.5; $result.from = $script:log.Count; $result.before = All; $others = $lost.Count -or @($names | Where-Object { $_ -clike 's-*' }).Count; if ($others) { $result.others = [ordered]@{ before = (Strangers) } }; $script:f += 100
                if (Get-KmcPlanField $step 'cancel') {
                    $result.phases = @(@(($script:f - 50), 'Rest/None/CampPreparing/False'), @($script:f, 'Default/None/None/False')); $result.window = [ordered]@{ startsRest = $true }; $result.closed = 1; $result.cancelled = $true; $result.rations = [ordered]@{ needed = 6; had = 0; before = 6; after = 6 }
                    $end = Log 'finished' @{ result = 'Unknown'; succeeded = $false; applied = $false; skipped = $false; nightEncounter = $false; huntingEncounter = $false; special = $null }; $result.to = $script:log.Count; $result.gameHoursAfter = 10.1
                    $script:f += 60; $result.after = All; $script:f += 200; $script:t += 6.1; $result.later = All; $result.autosave = [ordered]@{ before = $true; during = $false; restored = $true }; break }
                if ($step.at -ceq 'field') {
                    foreach ($unit in $names) { if ($unit -cnotlike '*Mount') { $walk = 900 + $script:n; foreach ($phase in 'start','act','end') { $paid = @{}; if ($phase -ceq 'act') { $paid.paid = @(0.0, 0.0, 0.0) }; Event 'command' ($paid + @{ unit = $unit; phase = $phase; command = $walk; type = 'UnitApproachCamp'; action = 'Move'; free = $false; result = $(if ($phase -ceq 'start') { 'None' } else { 'Success' }) }) } } }
                    Log-Recovery @($names | Where-Object { $_ -cnotlike 's-*' }) $lives 'Camp' $false $null
                    $result.evening = All 1; if ($others) { $script:one = $true; $result.others.evening = Strangers; $script:one = $false }; $result.healedByParty = @($names); foreach ($unit in $names) { if ($unit -cnotlike '*Mount' -and $unit -cnotlike 's-*') { $result.evening[$unit] = Life $unit 'up' } }
                    $doored = @(); foreach ($unit in $names) { $ails[$unit] = @($ails[$unit] | Where-Object { $_ -cne $tired -and ($_ -cne $curse -or $unit -cnotlike '*Mount') }) }
                    $script:f += 100; $result.phases = @(@(($script:f - 150), 'Rest/None/CampPreparing/False'), @($script:f, 'Rest/Sleep/CampProcess/False')); Log-Night @($names | Where-Object { $_ -cnotlike 's-*' }) $lives 'Sleep' $false; $script:f += 5; Log-End
                    $result.window = [ordered]@{ startsRest = $true }; $result.rations = [ordered]@{ needed = 6; had = 0; before = 6; after = 0 }
                } else {
                    # As a real run recorded it: the scene starts the rest and is over, the night comes a frame later, and the rest ends itself.
                    $scene = Log 'scene' @{ phase = 'Manage'; scripted = $false; immediate = $false }; $scene.done = $script:log.Count; $script:f++; Log-Night $names $lives 'Sleep' $true; $script:f += 2; Log-End; $result.phases = @(); $result.scene = $true
                }
                $result.to = $script:log.Count
                foreach ($unit in @($hurt.Keys)) { $hurt[$unit] += $levels[$unit] }; $script:f += 60; $script:t += 30600; $result.after = All; if ($others) { $result.others.after = Strangers; $result.others.later = Strangers }; $script:f += 200; $script:t += 6.1; $result.later = All; foreach ($unit in @($names | Where-Object { $_ -clike 's-*' })) { $result.after[$unit] = [ordered]@{ missing = $true; n = 1; frame = $script:f; id = "id-$unit"; last = (Glance $unit 'gone') }; $result.later[$unit] = $result.after[$unit] }; $result.autosave = [ordered]@{ before = $true; during = $false; restored = $true }
            }
        }
        if ([string]$step.do -ceq 'inject' -and -not $dies -and [string]$step.unit -cnotlike '*Mount' -and (Get-KmcPlanField $step 'damage')) {
            # Out of a fight the game puts them up in the same moment, with a hit point for each level.
            $down = [string]$step.unit; $low = Glance $down 'up'; $low.life = 'Unconscious'; $low.conscious = $false; $low.hp = -3; $low.damage = 33; $hurt[$down] = $levels[$down]; $up = Glance $down 'up'; $up.hp = $levels[$down]; $up.damage = 30 - $levels[$down]
            $beside = (Pair $down 'up').other; Event 'life' @{ unit = $down; state = 'Unconscious'; hp = -3 }; Event 'life' @{ unit = $down; state = 'Conscious'; hp = $levels[$down] }; $null = Log 'life' @{ unit = $down; id = (Id $down); is = $low; other = $beside; state = 'Unconscious'; was = 'Conscious' }; $null = Log 'life' @{ unit = $down; id = (Id $down); is = $up; other = $beside; state = 'Conscious'; was = 'Unconscious' }
        }
        if ($dies) { if ($step.do -ceq 'inject' -and (Get-KmcPlanField $step 'damage')) { $result.after = -200 }
            $both = @(@(($dies -creplace 'Mount$', ''), $dies) | Select-Object -Unique); $seated.Remove($both[0]); $result.hurt = [ordered]@{}
            $ails[$dies] = @($ails[$dies] | Where-Object { $_ -ceq $carries })  # The game ends every other buff with a death.
            $final = $permanent -or $dies -clike 's-*' -or ($door -and $doored -ccontains $dies); if ($door -and -not $final) { $doored += $dies }
            $lives[$dies] = $(if ($final) { 'gone' } else { 'dead' }); Log-Death $dies $final; foreach ($unit in $both) { $result.hurt[$unit] = Life $unit $lives[$unit] }; Event 'life' @{ unit = $dies; state = 'Dead'; hp = -200 }; $result.killed = Life $dies $lives[$dies]
            $result.left = [ordered]@{}; foreach ($unit in $both) { $result.left[$unit] = Life $unit $lives[$unit] }
        }
        if (Get-KmcPlanField $step 'unseats') {
            $rider = ([string]$(if ($step.do -ceq 'inject') { $step.unit } else { $step.target })) -creplace 'Mount$', ''; $die = @($step.dice | Where-Object { $_.roll -ceq 'skill' })[0].values[0]
            Event 'skill' @{ by = $rider; stat = 'SkillMobility'; dc = 15; passed = ($die -ge 15) }
            if ($die -lt 15) { Event 'deal' @{ by = $rider; to = $rider; id = 800 + $script:n; roll = 0; damage = 3; fake = $false } }
            $result.unseated = $true
        }
        $script:f += 5; $before = Stated $before $first_ $about; $after = Stated $after @(@($lives.Keys) + 't-foe' | ForEach-Object { State $_ $script:f }) @($about | Where-Object { $lost -cnotcontains $_ })
        $steps += [ordered]@{ id = [string]$step.id; do = [string]$step.do; f = $from; before = $before; result = $result; after = $after; done = [ordered]@{ f = $script:f } }
    }
    return ConvertTo-Json -Depth 20 -Compress -InputObject ([ordered]@{ units = $units; actors = $actors; steps = $steps; events = $events.ToArray(); party = @($names | Where-Object { $_ -cnotlike 's-*' }); life = (Lives-Record) })
}
# The plan's own assertions on one record: the reasons of the cases that fail.
function Judge([string]$Name, [string]$Record, [scriptblock]$Edit) {
    $run = ConvertFrom-Json -InputObject $Record; $run | Add-Member plan (Read-Plan $Name); if ($Edit) { $null = . $Edit $run }
    $script:said = @(); $script:ran = @()
    function Case([string]$Case, [scriptblock]$Body) { $script:ran += $Case; try { $null = & $Body } catch { $script:said += $_.Exception.Message } }
    try { . (Join-Path $plans "$Name.assert.ps1") $run } catch { $script:said += $_.Exception.Message }
    return ,$script:said
}
function Row($Run, [string]$Id) { return @($Run.steps | Where-Object { $_.id -ceq $Id })[0] }
$records = @{}
foreach ($name in 'recovery-mammoth-ridden','recovery-bear-ridden','recovery-elk-ridden','recovery-leopard-ridden','recovery-dog-ridden','recovery-olegs-fight','recovery-druid-fight','recovery-door-fight','recovery-next-fight','recovery-former-summon','recovery-wolf-fight','recovery-conditions-fight','recovery-rider-fight','recovery-horse-newsave','recovery-horse-redeadsave','recovery-horse-rewellsave','recovery-horse','recovery-ridingdog','recovery-olegs','recovery-rise','recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave','recovery-mammoth-wolf','recovery-bear-boar','recovery-elk-smilodon','recovery-leopard-monitorlizard','recovery-druid-ranger','recovery-wolf-centipede','recovery-conditions','recovery-gendarme','recovery-gendarme-dead','recovery-turns','recovery-spells','recovery-door','recovery-rider') {
    Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument (Read-Plan $name) })) "${name}: the plan is accepted$(' ' + (Reason { Assert-KmcCavalierPlanDocument (Read-Plan $name) }))"
    $records[$name] = New-Record $name; $why = Judge $name $records[$name] $null
    Check ($why.Count -eq 0 -and ($script:ran -join '|') -ceq (@((Read-Plan $name).cases) -join '|')) "${name}: a right record passes every declared case$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
}
# Between two levels of a retraining: the old companion as it was, then none, then the new one. That is as right as the new one from the first level on.
$older = { param($r) $g = (Row $r 'gendarme').result; $c = $g.commits; $c[0].pet = $g.mount[0]; foreach ($field in 'petLevel','petExperience','petNext') { $c[0].$field = $g.rankBefore.$field }; foreach ($field in 'pet','petLevel','petExperience','petNext') { $c[1].$field = $null }; $c[1].grants = @() }
foreach ($name in 'recovery-horse-newsave','recovery-horse-redeadsave','recovery-gendarme') { $why = Judge $name $records[$name] $older; Check ($why.Count -eq 0) "${name}: the old companion, none and the new one, level by level, are right as well$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })" }
# The game's roster holds neither of the two former animals: nothing is asked, tried or healed.
$unlisted = { param($r) foreach ($one in $r.life.rows) { if ($one.step -ceq 'camp' -and (Get-KmcPlanField $one 'unit') -cin 'riderMount','secondMount') { $one.k = 'none'; $one.is = $null; $one.other = $null; if ($one.PSObject.Properties['left']) { $one.left = $null } } }
    foreach ($call in Logged $r.life 'camp' 'recover') { foreach ($list in 'roster','ended') { $call.$list = @($call.$list | Where-Object { $_.unit -cnotin 'riderMount','secondMount' }) } }
    $o = (Row $r 'camp').result.others; foreach ($look in 'evening','after','later') { $o.$look = ConvertFrom-Json (ConvertTo-Json @($o.before) -Depth 9) }; $w = Row $r 'woke'; $w.result.others = ConvertFrom-Json (ConvertTo-Json @($o.before) -Depth 9) }
# Everybody with a roll between this one's and the rider's, and this one: the same number as the rider.
$tie = { param($r, $who) $init = @($r.events | Where-Object { $_.k -ceq 'init' -and $_.step -ceq 'horse-foe' }); $his = @($init | Where-Object { $_.by -ceq 'rider' })[0].result; $its = @($init | Where-Object { $_.by -ceq $who })[0].result
    foreach ($one in $init) { if (($one.result -ge $its -and $one.result -le $his) -or ($one.result -le $its -and $one.result -ge $his)) { $one.result = $his; $one.modifier = $his - $one.d20 } } }
# Somebody's initiative in the fight of a hostile, rewritten; a field that is not given stays.
$rolls_ = { param($r, [string]$foe, [string]$who, [hashtable]$with) foreach ($one in @($r.events | Where-Object { $_.k -ceq 'init' -and $_.step -ceq $foe -and ($who -ceq '*' -or $_.by -ceq $who) })) {
        foreach ($field in $with.Keys) { $one | Add-Member -Force $field $with[$field] }; if ($with.ContainsKey('d20') -and $null -ne $with.d20) { @($r.events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $one.id })[0].value = $with.d20 } } }
# A turn of somebody's moved right behind or before another row, everything numbered anew.
$shift = { param($r, $who, $round, $behind, $of) $all = New-Object 'System.Collections.Generic.List[object]'; $until = (Row $r 'horse-clear').f; $its = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq $who -and $_.turn[0] -eq $round -and $_.f -lt $until })[0]; $at = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq $of -and $_.turn[0] -eq $round -and $_.f -lt $until })[0]
    foreach ($one in $r.events) { if ([object]::ReferenceEquals($one, $its)) { continue }; if (-not $behind -and [object]::ReferenceEquals($one, $at)) { $all.Add($its) }; $all.Add($one); if ($behind -and [object]::ReferenceEquals($one, $at)) { $all.Add($its) } }
    $n = 0; foreach ($one in $all) { $n++; $one.n = $n }; $r.events = $all.ToArray() }
# A summoned creature that the game takes away as it lay, and one that a recovery call passes over.
$why = Judge 'recovery-former-summon' $records['recovery-former-summon'] { param($r) $c = (Logged $r.life 'camp' 'recover')[0]; foreach ($list in 'roster','ended') { $x = ConvertFrom-Json (ConvertTo-Json $c.$list[0] -Depth 9); $x.unit = 's-called'; $x.id = 'id-s-called'; $x.resurrectOnRest = 0; $x.finallyDead = $true; $x.other = $null; $x.is.id = 'id-s-called'; $x.is.blueprint = 'e' * 32; $x.is.master = $null; $x.is.pet = $null; $x.is.resurrectOnRest = 0; Set-Gone $x.is; $c.$list = @($c.$list) + $x } }
Check ($why.Count -eq 0) "a summoned creature that every call passes over and that goes as it lay is right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
# Two former animals of 49 and 23 hit points, up with one each. $Horse and $Dog: the hit points of each in the night's call, as its night begins, and after its rest.
function Set-Healed($Run, $Horse, $Dog) {
    foreach ($pair in @('riderMount', 49, $Horse), @('secondMount', 23, $Dog)) { $unit = $pair[0]; $most = $pair[1]; $has = $pair[2]; $set = { param($l, $hp) $l.maxHp = $most; $l.hp = $hp; $l.damage = $most - $hp }
        $calls = @(Logged $Run.life 'camp' 'recover'); foreach ($p in @($calls[0].ended, 1), @($calls[1].roster, 1), @($calls[1].ended, $has[0])) { & $set @($p[0] | Where-Object { $_.unit -ceq $unit })[0].is $p[1] }
        & $set (Logged $Run.life 'camp' 'night' $unit)[0].is $has[1]; & $set (Logged $Run.life 'camp' 'rest' $unit)[0].is $has[2]
        $o = (Row $Run 'camp').result.others; & $set @($o.evening | Where-Object { $_.id -ceq "id-$unit" })[0] 1; foreach ($all in $o.after, $o.later, (Row $Run 'woke').result.others) { & $set @($all | Where-Object { $_.id -ceq "id-$unit" })[0] $has[2] } }
}
foreach ($good in @(
    @('healed by the same amounts', { param($r) Set-Healed $r @(1, 1, 13) @(1, 1, 13) }),
    @('healed alike in two parts of the night', { param($r) Set-Healed $r @(7, 7, 13) @(7, 7, 13) }),
    @('healed by 24 and by 22, where 22 was all that was missing', { param($r) Set-Healed $r @(1, 1, 25) @(1, 1, 23) }),
    @('whole at two different sizes', { param($r) Set-Healed $r @(1, 1, 49) @(1, 1, 23) }),
    @('that no recovery of the rest asks for, and that lie as they lay', { param($r) & $unlisted $r }),
    @('that no recovery of the rest asks for, and that are gone in the morning', { param($r) & $unlisted $r; $c = (Row $r 'camp').result.others; $c.after = @(); $c.later = @(); (Row $r 'woke').result.others = @() }))) {
    $why = Judge 'recovery-former-summon' $records['recovery-former-summon'] $good[1]; Check ($why.Count -eq 0) "two former animals $($good[0]) are right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
}
# Two combatants with one roll: whichever of them the game lets begin, it is the same one in every round.
foreach ($good in @(@('the numeric initiative of zero', { param($r) & $rolls_ $r 'horse-foe' 't-horse' @{ d20 = 1; modifier = -1; result = 0 } }), @('an initiative that the game set itself', { param($r) & $rolls_ $r 'horse-foe' 't-horse' @{ d20 = 19; result = 3; overridden = $true } }))) { $why = Judge 'recovery-next-fight' $records['recovery-next-fight'] $good[1]; Check ($why.Count -eq 0) "$($good[0]) is an initiative$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })" }
foreach ($good in @(@('before', { param($r) & $tie $r 'owner' }), @('after', { param($r) & $tie $r 't-horse' }))) { $why = Judge 'recovery-next-fight' $records['recovery-next-fight'] $good[1]; Check ($why.Count -eq 0) "somebody who rolled as the rider did and always comes $($good[0]) them is right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })" }

# Every ordered blow that has to kill a companion in one hit does so with the lowest die: the hostile Mammoth of 160 Strength hit for 1d8+82 in the recorded runs, of
# which the party takes four fifths, rounded down. What must be crossed is the companion's hit points and constitution as the recorded runs found them, the
# highest of each level a plan gives (a level 3 Horse with a growth of its own, the Druid's Riding Dog, the Bear).
$tough = @{ 3 = @(49, 17); 5 = @(53, 21); 7 = @(69, 23) }; $few = 0
foreach ($file in Get-ChildItem -LiteralPath $plans -Filter 'recovery-*.json') {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($file.FullName))
    foreach ($blow in @($plan.steps | Where-Object { [string]$_.do -ceq 'attack' -and (Get-KmcPlanField $_ 'kills') -eq $true -and [string]$_.target -clike '*Mount' })) {
        $foe = $plan.targets.([string](@($plan.steps | Where-Object { [string]$_.do -ceq 'spawn' -and [string]$_.as -ceq [string]$blow.actor })[0].target)); $who = [string]$blow.target -creplace 'Mount$', ''
        $level = $(if ($who -ceq 'owner') { 3 } else { [int]$plan.actors.$who.level }); $need = $tough[$level]; $least = [Math]::Floor((1 + ([int]$foe.stats.Strength - 10) / 2 + 7) * 0.8); $few++
        if ([string]$foe.blueprint -cne 'e7aa96d15a45238438ae4cfb476f6bb9' -or $least -lt $need[0] + $need[1]) { Check $false "$($file.BaseName): $($blow.id) hits for $least at least, and a companion of level $level may need $($need[0] + $need[1])" }
    }
}
Check ($few -ge 30 -and [Math]::Floor((8 + 82) * 0.8) -lt 53 + 21) "every one of $few ordered blows kills with its lowest die, which the Druid's Riding Dog would have outlived under a Strength of 160"
# One fault each. The field is 'recovery-horse' unless named.
$dead = { param($r, $u) Set-Unmarked $r.life (Row $r 'camp') $u }
# What the Horse is charged for its ride, as the order's own act and as the step's end show it.
$charged = { param($r, $much) $act = @($r.events | Where-Object { $_.step -ceq 'horse-ride' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0]; $act.paid = @(0.0, $much, 0.0); @((Row $r 'horse-ride').after | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[1] = $much }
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
    @('an evening without the game''s recovery','*its evening has not*',{ param($r) $k = (Logged $r.life 'camp' 'recover')[0]; $k.k = 'muted' }),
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
    @('another Horse in its place','*shows another animal than the dead riderMount*',{ param($r) $c = (Row $r 'camp').result; foreach ($look in $c.after, $c.later) { $look.riderMount.id = 'id-new'; $look.riderMount.petsOfMaster = @('id-new'); $look.rider.pet = 'id-new' }; $r.units.riderMount.id = 'id-new' }),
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
    @('a ride that went nowhere','*went 0 m*',{ param($r) foreach ($row in (Row $r 'horse-ride').after) { $row.at = @(0.0, 0.0, $row.at[2]) } }),
    @('no attack in the next fight','*did not attack*',{ param($r) $r.events = @($r.events | Where-Object { $_.step -cne 'hit' }) }))) {
    $why = Judge 'recovery-horse' $records['recovery-horse'] $case[2]; $hit = @($why | Where-Object { $_ -clike $case[1] })
    Check ($hit.Count -ge 1) "refused: $($case[0])$(if (!$hit.Count) { ' - said: ' + ($why -join ' || ') })"
}
# Whom a rest may touch, on every route that judges one: the runs that save after it, and both rests of a run that loads.
# One more night or rest of somebody in the camp, as the log writes it: -1 right before the party's night, 0 as its last row, 1 right after it.
$again = { param($r, [string]$kind, [string]$unit, [int]$where) $step = [string]@($r.steps | Where-Object { $_.do -ceq 'camp' })[0].id; $night = (Logged $r.life $step 'interval')[0]; $had = ConvertFrom-Json (ConvertTo-Json (Logged $r.life $step $kind $unit)[0] -Depth 9)
    $new = @{ k = $kind; unit = $unit; id = [string]$r.units.$unit.id; is = $had.is; other = $had.other; interval = $(if ($where -eq 0) { $night.n }) }; Put $r.life $r.steps $(switch ($where) { -1 { $night.n - 1 } 0 { $night.done - 1 } 1 { $night.done } }) $new }
# From the way home on, every look and the save itself have the animal under other names.
$renamed = { param($r, [string]$unit, $name, $custom) $from = (Row $r 'home').f; foreach ($s in @($r.steps | Where-Object { $_.f -ge $from })) { foreach ($q in @($s.result.PSObject.Properties)) { if ($q.Name -ceq 'before' -or $q.Value -isnot [pscustomobject]) { continue }
        $one = $(if ($q.Name -cin 'atSave','committed') { if ($unit -ceq 'riderMount') { $q.Value.mount } } else { Get-KmcPlanField $q.Value $unit }); if ($one -is [pscustomobject] -and $one.PSObject.Properties['customName']) { $one.name = $name; $one.customName = $custom } } } }
# The summoned creature in the list with which a recovery began, lying dead and without a mark.
$called = { param($Call) $x = ConvertFrom-Json (ConvertTo-Json @($Call.roster)[0] -Depth 9); $x.unit = 's-called'; $x.id = 'id-s-called'; $x.finallyDead = $true; $x.resurrectOnRest = 0; $x.other = $null
    $x.is.id = 'id-s-called'; $x.is.hp = -200; $x.is.damage = 230; $x.is.life = 'Dead'; $x.is.conscious = $false; $x.is.dead = $true; $x.is.finallyDead = $true; $x.is.resurrectOnRest = 0; $x.is.controllable = $false; $x.is.awake = $false; $x.is.master = $null; $x.is.pet = $null; $x.is.isPet = $false; $Call.roster = @($Call.roster) + $x }
$extra = { param($r, [string]$Camp, [string]$Kind, [string]$Unit) $row = (Logged $r.life $Camp 'recover')[0]; $look = ConvertFrom-Json (ConvertTo-Json (Pair $Unit 'up') -Depth 9); Put $r.life $r.steps $row.n @{ k = $Kind; unit = $Unit; id = $look.id; is = $look.is; other = $look.other; recovery = $row.n } }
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
    @('recovery-gendarme-dead','a new Horse of 15,000 experience','*(end) is *level 3 with 15000 experience*',{ param($r) (Row $r 'end').result.life.riderMount.experience = 15000 }),
    @('recovery-gendarme','a retrained Horse of level 5','*rank 5, companion level 5 with 15000 experience*',{ param($r) $l = (Row $r 'retrained').result.life; $l.riderMount.level = 5; $l.riderMount.experience = 15000; $l.rider.features = @($l.rider.features | ForEach-Object { $_ -creplace ':3$', ':5' }) }),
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
    @('recovery-bear-ridden','a second rest of the Bear right after the night','*gave riderMount a rest of its own beside the party''s night*',{ param($r) & $again $r 'rest' 'riderMount' 1 }),
    @('recovery-bear-ridden','a rest of the Bear before the night','*gave riderMount a rest of its own beside the party''s night*',{ param($r) & $again $r 'rest' 'riderMount' -1 }),
    @('recovery-bear-ridden','a second night of the Bear after the night','*gave riderMount a night of its own beside the party''s night*',{ param($r) & $again $r 'night' 'riderMount' 1 }),
    @('recovery-bear-ridden','a second rest of somebody who lived','*gave main a rest of its own beside the party''s night*',{ param($r) & $again $r 'rest' 'main' 1 }),
    @('recovery-bear-ridden','a second rest of the Bear inside the night','*riderMount did not sleep after it was brought back*',{ param($r) & $again $r 'rest' 'riderMount' 0 }),
    @('recovery-olegs-fight','a second rest of the Riding Dog after the night at Oleg''s','*gave riderMount a rest of its own beside the party''s night*',{ param($r) & $again $r 'rest' 'riderMount' 1 }),
    @('recovery-bear-ridden','a camp that does not say when it began','*camp does not say what time it was (gameHoursBefore)*',{ param($r) (Row $r 'camp').result.gameHoursBefore = $null }),
    @('recovery-bear-ridden','a camp that does not say when it ended by the clock','*camp does not say what time it was (gameHoursAfter)*',{ param($r) (Row $r 'camp').result.PSObject.Properties.Remove('gameHoursAfter') }),
    @('recovery-bear-ridden','a clock that is a text','*camp does not say what time it was (gameHoursBefore)*',{ param($r) (Row $r 'camp').result.gameHoursBefore = '10' }),
    @('recovery-bear-ridden','rations that nobody counted afterwards','*camp does not say how many rations there were (after)*',{ param($r) (Row $r 'camp').result.rations.after = $null }),
    @('recovery-bear-ridden','rations that nobody counted before','*camp does not say how many rations there were (before)*',{ param($r) (Row $r 'camp').result.rations.before = $null }),
    @('recovery-bear-ridden','rations of which nobody says how many were needed','*camp does not say how many rations there were (needed)*',{ param($r) (Row $r 'camp').result.rations.needed = $null }),
    @('recovery-bear-ridden','rations below nothing','*camp does not say how many rations there were (after)*',{ param($r) $q = (Row $r 'camp').result.rations; $q.before = 5; $q.after = -1 }),
    @('recovery-bear-ridden','a morning without its time','*The end of camp has no ''seconds'' of riderMount*',{ param($r) (Row $r 'camp').result.after.riderMount.seconds = $null }),
    @('recovery-bear-ridden','a look six seconds later without its time','*has no ''seconds'' of riderMount*',{ param($r) (Row $r 'camp').result.later.riderMount.seconds = $null }),
    @('recovery-olegs-fight','a rest at Olegs without its clock','*does not say what time it was (gameHoursBefore)*',{ param($r) @($r.steps | Where-Object { $_.do -ceq 'camp' })[0].result.gameHoursBefore = $null }),
    @('recovery-next-fight','a closed camp without its clock','*closed does not say what time it was (gameHoursBefore)*',{ param($r) (Row $r 'closed').result.gameHoursBefore = $null }),
    @('recovery-next-fight','a closed camp whose end has no clock','*closed does not say what time it was (gameHoursAfter)*',{ param($r) (Row $r 'closed').result.gameHoursAfter = $null }),
    @('recovery-next-fight','a closed camp whose rations nobody counted','*closed does not say how many rations there were (before)*',{ param($r) $q = (Row $r 'closed').result.rations; $q.before = $null; $q.after = $null }),
    @('recovery-next-fight','a closed camp that ends before it began','*closed cost rations or a night*',{ param($r) (Row $r 'closed').result.gameHoursAfter = 9.9 }),
    @('recovery-bear-ridden','a rider left behind by the Bear','*After first-ride rider and the animal stand 4.9* m apart*',{ param($r) @((Row $r 'first-ride').after | Where-Object { $_.unit -ceq 'rider' })[0].at = @(2.1, 0.0, 0.47) }),
    @('recovery-bear-ridden','a rider whose place after the ride is not known','*first-ride does not say where rider was*',{ param($r) @((Row $r 'first-ride').after | Where-Object { $_.unit -ceq 'rider' })[0].at = @(7.0, 0.0, $null) }),
    @('recovery-bear-ridden','a Bear whose place before the ride is not known','*first-ride does not say where riderMount was*',{ param($r) @((Row $r 'first-ride').before | Where-Object { $_.unit -ceq 'riderMount' })[0].at = $null }),
    @('recovery-bear-ridden','a ride without a place to go to','*first-ride does not say where it was to go, or how near it came*',{ param($r) (Row $r 'first-ride').result.goal = $null }),
    @('recovery-bear-ridden','a ride that does not say how near it came','*first-ride does not say where it was to go, or how near it came*',{ param($r) (Row $r 'first-ride').result.gap = $null }),
    @('recovery-bear-ridden','a ride past its place','*animal ended 3 m from the place of first-ride, which has 0.05 m*',{ param($r) (Row $r 'first-ride').result.goal = @(10.0, 0.0, 0.0) }),
    @('recovery-next-fight','a turn of an unknown round','*began a turn that was not the one of*',{ param($r) $q = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.step -clike 'horse-*' })[-1]; $q.turn[0] = $null }),
    @('recovery-bear-ridden','a step that does not say when it began','*does not lie after the step before it*',{ param($r) (Row $r 'quiet').f = $null }),
    @('recovery-horse-deadsave','a Horse that loses its name on the way home, and the save agrees','*riderMount at home changed its name*',{ param($r) & $renamed $r 'riderMount' 'Horse' $null }),
    @('recovery-horse-deadsave','a Horse that loses its name on the way home, by every look together','*riderMount*has the name Bramble in*and Horse in*',{ param($r) & $renamed $r 'riderMount' 'Horse' $null }),
    @('recovery-horse-deadsave','a Horse of another portrait at home, and the save agrees','*riderMount at home changed its portrait*',{ param($r) (Row $r 'arrived').result.life.riderMount.portrait = 'x'; (Row $r 'save').result.lives.riderMount.portrait = 'x' }),
    @('recovery-horse-deadsave','another animal renamed beside the Horse','*ownerMount*has the name * in*and Other in*',{ param($r) & $renamed $r 'ownerMount' 'Other' 'Other' }),
    @('recovery-ridingdog-deadsave','a Riding Dog that loses its name on the way home, and the save agrees','*riderMount at home changed its name*',{ param($r) & $renamed $r 'riderMount' 'Horse' $null }),
    @('recovery-ridingdog-deadsave','a Riding Dog that loses its name on the way home, by every look together','*riderMount*has the name Bramble in*and Horse in*',{ param($r) & $renamed $r 'riderMount' 'Horse' $null }),
    @('recovery-ridingdog-deadsave','a Riding Dog of another portrait at home, and the save agrees','*riderMount at home changed its portrait*',{ param($r) (Row $r 'arrived').result.life.riderMount.portrait = 'x'; (Row $r 'save').result.lives.riderMount.portrait = 'x' }),
    @('recovery-ridingdog-deadsave','another animal renamed beside the Riding Dog','*ownerMount*has the name * in*and Other in*',{ param($r) & $renamed $r 'ownerMount' 'Other' 'Other' }),
    @('recovery-bear-ridden','a recovery that does not say whether somebody in it was awake','*in the ended of row * has no value for awake*',{ param($r) foreach ($one in (Logged $r.life 'camp' 'recover')[0].ended) { $one.is.awake = $null } }),
    @('recovery-bear-ridden','a recovery that does not say how hurt one of it was','*in the roster of row * has no value for damage*',{ param($r) @((Logged $r.life 'camp' 'recover')[0].roster | Where-Object { $_.unit -ceq 'main' })[0].is.damage = $null }),
    @('recovery-bear-ridden','a revival that does not say whether the animal stands in the world','*row * has no value for inState, view*',{ param($r) $l = (Logged $r.life 'camp' 'try' 'riderMount')[0].left; $l.inState = $null; $l.view = $null }),
    @('recovery-bear-ridden','a look with a text for a number','*has no value for constitution*',{ param($r) (Logged $r.life 'camp' 'rest' 'main')[0].is.constitution = '16' }),
    @('recovery-bear-ridden','an event without its number','*is not in order*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'deal' })[0].n = $null }),
    @('recovery-bear-ridden','two events of one number','*is not in order*',{ param($r) $q = @($r.events); $q[-1].n = $q[-2].n }),
    @('recovery-bear-ridden','a damage that does not say whether it was dealt','*does not say whether it was dealt*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'deal' })[0].fake = $null }),
    @('recovery-bear-ridden','a Bear that died with nobody on it, by its plan','*blow is no death of a ridden animal: nobody was on riderMount*',{ param($r) @($r.plan.steps | Where-Object { $_.id -ceq 'blow' })[0].PSObject.Properties.Remove('unseats') }),
    @('recovery-bear-ridden','a Bear whose rider got off before the blow','*rider did not stay on riderMount*',{ param($r) $s = @($r.plan.steps | Where-Object { $_.id -ceq 'saddled' })[0]; $s.do = 'dismount'; $s | Add-Member actor 'rider' }),
    @('recovery-bear-ridden','a Boar that no look finds under its rider','*No look finds second in the saddle of secondMount*',{ param($r) (Row $r 'saddled').result.life.secondMount.generation = $null }),
    @('recovery-elk-ridden','an Elk seen under its rider in another pair','*No look finds rider in the saddle of riderMount*',{ param($r) (Row $r 'saddled').result.life.rider.generation = 77 }),
    @('recovery-mammoth-ridden','a pair that did not end with the Mammoth''s death','*did not end the mounted pair*',{ param($r) (Row $r 'blow').result.unseated = $false }),
    @('recovery-mammoth-ridden','a pair that still stands beside the dead Mammoth','*The pair of riderMount still stands in lying*',{ param($r) (Row $r 'lying').result.life.riderMount.generation = 1 }),
    @('recovery-mammoth-ridden','a dead Wolf that wounds killed, not the hostile','*blow-second holds no blow of t-foe*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'deal' -and $_.step -ceq 'blow-second') }) }),
    @('recovery-mammoth-ridden','two landings of the Wolf''s rider','*blow-second is not one landing check of second*',{ param($r) $x = @($r.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'blow-second' })[0]; $r.events = @($r.events) + $x }),
    @('recovery-leopard-ridden','a ride of the Leopard''s first pair','*first-up is no new pair*',{ param($r) (Row $r 'first-up').result.pair.id = (Row $r 'mount').result.pair.id }),
    @('recovery-leopard-ridden','a remount that is the ended pair again','*first-up is no new pair*',{ param($r) (Row $r 'first-up').result.pair.id = (Row $r 'mount').result.pair.id }),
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
    @('recovery-next-fight','two turns of the rider in one round','*Somebody had two turns in round 1*',{ param($r) foreach ($e in $r.events) { if ($e.k -ceq 'turn' -and $e.step -ceq 'horse-third') { $e.turn = @(1, @($e.turn)[1], 1.0) } } }),
    @('recovery-next-fight','a rider without a turn in a round','*rider had no turn in round 2 of the fight*',{ param($r) foreach ($e in $r.events) { if ($e.k -ceq 'turn' -and @($e.turn)[0] -ge 2) { $e.turn = @((@($e.turn)[0] + 1), @($e.turn)[1], @($e.turn)[2]) } } }),
    @('recovery-next-fight','a round against its initiative','*against their initiative*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'init' -and $_.step -ceq 'dog-foe' -and $_.by -ceq 'second' }) | ForEach-Object { $_.result = 99; $_.modifier = 99 - $_.d20 } }),
    @('recovery-next-fight','a rider whose initiative has no result','*The initiative of rider in the fight of horse-foe is not known*',{ param($r) & $rolls_ $r 'horse-foe' 'rider' @{ result = $null } }),
    @('recovery-next-fight','a Horse of whose initiative nothing is known','*The initiative of riderMount in the fight of horse-foe is not known*',{ param($r) & $rolls_ $r 'horse-foe' 'riderMount' @{ d20 = $null; modifier = $null; result = $null } }),
    @('recovery-next-fight','a hostile whose initiative has no result','*The initiative of t-horse in the fight of horse-foe is not known*',{ param($r) & $rolls_ $r 'horse-foe' 't-horse' @{ result = $null } }),
    @('recovery-next-fight','a fight of which no initiative is known','*in the fight of horse-foe is not known*',{ param($r) & $rolls_ $r 'horse-foe' '*' @{ result = $null } }),
    @('recovery-next-fight','an initiative without its die','*The initiative of rider in the fight of dog-foe is not known*',{ param($r) & $rolls_ $r 'dog-foe' 'rider' @{ d20 = $null } }),
    @('recovery-next-fight','an initiative that is a text','*The initiative of rider in the fight of dog-foe is not known*',{ param($r) & $rolls_ $r 'dog-foe' 'rider' @{ result = '28' } }),
    @('recovery-next-fight','an initiative other than its die and modifier make','*The initiative of t-horse in the fight of horse-foe is 3, and its die and modifier make *',{ param($r) & $rolls_ $r 'horse-foe' 't-horse' @{ result = 3 } }),
    @('recovery-next-fight','an initiative rolled twice','*rider rolled initiative twice*',{ param($r) $r.events = @($r.events) + @($r.events | Where-Object { $_.k -ceq 'init' -and $_.step -ceq 'horse-foe' -and $_.by -ceq 'rider' })[0] }),
    @('recovery-next-fight','a Horse that rolled no initiative','*riderMount rolled no initiative*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'init' -and $_.step -ceq 'horse-foe' -and $_.by -ceq 'riderMount') }) }),
    @('recovery-next-fight','a mounted attack that cost nothing','*horse-hit*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'command' -and $_.step -ceq 'horse-hit' -and $_.phase -ceq 'act' })[0].paid = @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','a mounted attack of the Riding Dog''s rider paid twice','*dog-hit left its rider with 12*',{ param($r) @((Row $r 'dog-hit').after | Where-Object { $_.unit -ceq 'second' })[0].actions[0] = 12.0 }),
    @('recovery-next-fight','a ride that cost twice what the game let the Horse walk','*horse-ride cost rider''s animal 0.974 of its move action for 0.6 s that the game let it walk*',{ param($r) $x = (Row $r 'horse-ride').result; $x.allowed.riderMount = @(0.6, 4.948, 31) }),
    @('recovery-next-fight','a ride that cost nearly nothing, in both readings of the balance','*horse-ride cost rider''s animal 0.001 of its move action for 0.9741 s*',{ param($r) & $charged $r 0.001 }),
    @('recovery-next-fight','a ride that cost twice as much, in both readings of the balance','*horse-ride cost rider''s animal 1.948 of its move action for 0.9741 s*',{ param($r) & $charged $r 1.948 }),
    @('recovery-next-fight','a ride that was free, and that the game is said to have allowed no time','*let rider''s animal walk 0.001 s in horse-ride, worth 0.005 m, and it went 4.37 m*',{ param($r) & $charged $r 0.001; (Row $r 'horse-ride').result.allowed.riderMount = @(0.001, 0.005, 1) }),
    @('recovery-next-fight','a ride of which nobody counted the time','*horse-ride does not say how long the game let rider''s pair walk*',{ param($r) (Row $r 'horse-ride').result.PSObject.Properties.Remove('allowed') }),
    @('recovery-next-fight','a ride in which the rider walked as well','*horse-ride let rider walk too*',{ param($r) (Row $r 'horse-ride').result.allowed.rider = @(0.5, 1.5, 15) }),
    @('recovery-next-fight','a combatant of the same roll now before and now after the rider','*rolled the same, and second came before rider in one round*',{ param($r) & $tie $r 'second'; & $shift $r 'second' 1 $false 'rider' }),
    @('recovery-next-fight','an owner of the same roll now before and now after the rider','*rolled the same, and owner came before rider in one round*',{ param($r) & $tie $r 'owner'; & $shift $r 'owner' 2 $true 'riderMount' }),
    @('recovery-next-fight','a hostile with two turns between two of the rider''s','*t-horse had 2 turns between two of rider''s*',{ param($r) $e = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 't-horse' -and $_.turn[0] -eq 1 })[0]; $two = ConvertFrom-Json (ConvertTo-Json $e -Depth 5); $two.turn = @(9, 't-horse', 9.0); $all = New-Object 'System.Collections.Generic.List[object]'; foreach ($one in $r.events) { $all.Add($one); if ([object]::ReferenceEquals($one, $e)) { $all.Add($two) } }; $n = 0; foreach ($one in $all) { $n++; $one.n = $n }; $r.events = $all.ToArray() }),
    @('recovery-next-fight','a ride that cost the rider an action','*horse-ride cost the rider a move action*',{ param($r) @((Row $r 'horse-ride').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[1] = 3.0 }),
    # Whom a rest is not about.
    @('recovery-former-summon','a former Horse that the rest passes over where it raises the former Dog','*did not treat both alike*',{ param($r) foreach ($call in Logged $r.life 'camp' 'recover') { foreach ($one in @($call.roster) + @($call.ended)) { if ($one.unit -ceq 'riderMount') { $one.resurrectOnRest = 0; $one.finallyDead = $true; Set-Gone $one.is; $one.is.damage = 230 } } }; foreach ($one in $r.life.rows) { if ($one.step -ceq 'camp' -and $one.k -cin 'try','resurrected','rest','night' -and $one.unit -ceq 'riderMount') { $one.k = 'noted' } }; $c = (Row $r 'camp').result.others; foreach ($all in $c.evening, $c.after, $c.later, (Row $r 'woke').result.others) { $o = @($all | Where-Object { $_.id -ceq 'id-riderMount' })[0]; Set-Gone $o; $o.damage = 230 } }),
    @('recovery-former-summon','a former Horse raised without being due','*riderMount was not due in camp by the game''s own rule, and the game tried 1*',{ param($r) foreach ($call in Logged $r.life 'camp' 'recover') { foreach ($one in $call.roster) { if ($one.unit -ceq 'riderMount') { $one.resurrectOnRest = 0 } } } }),
    @('recovery-horse','a blow that left the Horse alive beside a death of another cause','*to 5 hit points: it did not kill it*',{ param($r) $d = @($r.events | Where-Object { $_.k -ceq 'deal' -and $_.step -ceq 'blow' -and $_.to -ceq 'riderMount' })[-1]; $d.damage = 25; $d.hp = 5 }),
    @('recovery-horse','a Horse dead already when the blow fell','*it did not kill it*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'deal' -and $_.step -ceq 'blow' -and $_.to -ceq 'riderMount' })[-1].damage = 60 }),
    @('recovery-horse','a Horse that lies with other hit points than the blow left','*the blow left -200*',{ param($r) (Row $r 'blow').result.killed.hp = -150 }),
    @('recovery-horse','a death some frames after the blow','*did not fall dead under the blow of blow: Dead 3 frame(s) after it*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'life' -and $_.step -ceq 'blow' })[-1].f += 3 }),
    @('recovery-horse','later damage of somebody else','*blow holds no blow of t-foe*',{ param($r) $d = @($r.events | Where-Object { $_.k -ceq 'deal' -and $_.step -ceq 'blow' -and $_.to -ceq 'riderMount' })[-1]; $x = ConvertFrom-Json (ConvertTo-Json $d); $x.by = 'second'; $x.n = 99999; $r.events = @($r.events) + $x }),
    @('recovery-horse','a hit that no order of the hostile made','*no attack it was ordered to make*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'command' -and $_.step -ceq 'blow') }) }),
    @('recovery-horse','an attack of opportunity in the place of the ordered one','*no attack it was ordered to make*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'blow' })[-1].opportunity = $true }),
    @('recovery-horse','a roll that missed','*belongs to no hit*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'roll' -and $_.step -ceq 'blow' })[-1].hit = $false }),
    @('recovery-horse','a rider who had got off before the blow met the Horse','*nobody sat on it*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'roll' -and $_.step -ceq 'blow' })[-1].around = $null }),
    @('recovery-horse','a blow that met another Horse under the rider','*rider sat on id-other*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'roll' -and $_.step -ceq 'blow' })[-1].around.mount = 'id-other' }),
    @('recovery-horse','a Horse that was in no fight','*alive in combat with t-foe*',{ param($r) @((Row $r 'blow').before | Where-Object { $_.unit -ceq 'riderMount' })[0].combat = $false }),
    @('recovery-dog-ridden','a Horse said to be alone that carried its rider','*secondMount carried second*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'roll' -and $_.step -ceq 'blow-second' })[-1].around = [pscustomobject]@{ rider = 'second'; mount = 'id-secondMount' } }),
    @('recovery-mammoth-ridden','a saddle on another animal','*No look finds rider in the saddle of riderMount*',{ param($r) (Row $r 'saddled').result.life.riderMount.id = 'id-other' }),
    @('recovery-former-summon','a summoned creature that died with other hit points than its wounds left','*to -50, and it died with -200*',{ param($r) (Row $r 'dies-called').result.after = -50 }),
    @('recovery-next-fight','a member of the party without a turn in a whole round','*main had no turn in round 2 of the fight of horse-foe*',{ param($r) $e = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 'main' -and $_.step -ceq 'horse-third' })[0]; $r.events = @($r.events | Where-Object { $_ -ne $e }) }),
    @('recovery-next-fight','the hostile without a turn in the last whole round of the Riding Dog','*t-dog had no turn in round 1 of the fight of dog-foe*',{ param($r) $e = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 't-dog' -and $_.step -ceq 'dog-third' })[0]; $r.events = @($r.events | Where-Object { $_ -ne $e }) }),
    @('recovery-next-fight','an attack in the turn of somebody else','*horse-hit lies after the end of the turn of rider*',{ param($r) $h = @($r.events | Where-Object { $_.step -ceq 'horse-hit' }); $s = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'end' -and $_.unit -ceq 'rider' -and $_.n -gt $h[0].n })[0]; $s.n = $h[0].n - 0.5 }),
    @('recovery-next-fight','an attack that names another turn than the open one','*horse-hit holds an act of the pair in another turn*',{ param($r) foreach ($e in $r.events) { if ($e.step -ceq 'horse-hit' -and $e.k -cin 'command','attack') { $e.turn = @(0, 'rider', 0.0) } } }),
    @('recovery-next-fight','a ride that cost the Horse its standard action too','*horse-ride cost *standard action*',{ param($r) @((Row $r 'horse-ride').after | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[0] = 6.0 }),
    @('recovery-next-fight','a ride that gave the rider something back','*horse-ride cost rider -*',{ param($r) @((Row $r 'horse-ride').before | Where-Object { $_.unit -ceq 'rider' })[0].actions[2] = 6.0 }),
    @('recovery-next-fight','an attack for which the Horse paid without one of its own','*horse-hit cost riderMount 6 of its standard action, not 0*',{ param($r) @((Row $r 'horse-hit').after | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[0] = 6.0 }),
    @('recovery-next-fight','an attack of the Horse that it did not pay for','*horse-hit holds an act of rider''s animal inside its rider''s own attack*',{ param($r) $c = @($r.events | Where-Object { $_.step -ceq 'horse-hit' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0]; $x = ConvertFrom-Json (ConvertTo-Json $c -Depth 9); $x.unit = 'riderMount'; $x.type = 'UnitAttack'; $x.command = 72; $a = ConvertFrom-Json (ConvertTo-Json @($r.events | Where-Object { $_.step -ceq 'horse-hit' -and $_.k -ceq 'attack' })[0] -Depth 9); $a.by = 'riderMount'; $a.order = 72; $r.events = @($r.events) + $x + $a }),
    @('recovery-former-summon','a former Horse up for a moment in the evening alone','*did not treat both alike*',{ param($r) $o = @((Row $r 'camp').result.others.evening | Where-Object { $_.id -ceq 'id-riderMount' })[0]; $o.hp = 30; $o.damage = 0 }),
    @('recovery-former-summon','a former Dog that is gone at the end, and the Horse is not','*did not treat both alike*',{ param($r) $c = (Row $r 'camp').result.others; $c.later = @($c.later | Where-Object { $_.id -cne 'id-secondMount' }) }),
    @('recovery-former-summon','a former Horse that got up before the camp','*riderMount was brought back before camp*',{ param($r) $n = (Logged $r.life 'blow-second' 'life' 'secondMount')[-1].n; Put $r.life $r.steps $n @{ k = 'life'; step = 'quiet'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Dead' } }),
    @('recovery-former-summon','a former Horse with its owner again in the night','*riderMount has an owner again (after)*',{ param($r) @((Row $r 'camp').result.others.after | Where-Object { $_.id -ceq 'id-riderMount' })[0].master = 'id-rider' }),
    @('recovery-former-summon','a camp that does not say who was there without an owner','*does not say who was there without an owner (evening)*',{ param($r) (Row $r 'camp').result.others.evening = $null }),
    @('recovery-former-summon','a summoned creature up in the evening and gone in the morning','*s-called is up after its death*(evening of camp)*',{ param($r) $l = (Row $r 'camp').result.evening.'s-called'; $l.finallyDead = $false; $l.conscious = $true; $l.life = 'Conscious'; $l.hp = 1 }),
    @('recovery-former-summon','a summoned creature that had a night''s rest','*tried to bring s-called back (rest*',{ param($r) $row = (Logged $r.life 'camp' 'night')[0]; Put $r.life $r.steps $row.n @{ k = 'rest'; unit = 's-called'; id = 'id-s-called' } }),
    @('recovery-former-summon','a summoned creature that is back in the world','*s-called is back in the world*',{ param($r) $c = (Row $r 'camp').result; $c.later.'s-called' = ConvertFrom-Json (ConvertTo-Json $c.before.'s-called' -Depth 9) }),
    @('recovery-former-summon','another unit gone in the place of the summoned creature','*does not say what became of s-called*',{ param($r) (Row $r 'camp').result.after.'s-called'.id = 'id-other' }),
    @('recovery-horse-newsave','15,000 experience in the midst of the retraining','*at its level 2: companion level 3 with 15000 of 9000*',{ param($r) $c = (Row $r 'gendarme').result.commits[1]; $c.petLevel = 3; $c.petExperience = 15000 }),
    @('recovery-former-summon','an owner who still has the Horse','*rider still has a companion in without*',{ param($r) (Row $r 'without').result.life.rider.pet = 'id-riderMount' }),
    @('recovery-former-summon','a Horse that the driver sent away','*lose did not leave the dead animal in the world*',{ param($r) (Row $r 'lose').result.stays = $false }),
    @('recovery-former-summon','a summoned creature that nobody controls though it has long appeared','*summoned of call is up and nobody controls it*',{ param($r) (Row $r 'call').result.summoned.buffs = @() }),
    @('recovery-former-summon','an appearing creature that could act, and nobody controls it','*summoned of call is up and nobody controls it*',{ param($r) (Row $r 'call').result.summoned.conditions = @('Unlootable') }),
    @('recovery-former-summon','an appearing creature of which nothing says whether it is in the party','*summoned of call has no value for party*',{ param($r) (Row $r 'call').result.summoned.party = $null }),
    @('recovery-former-summon','a recovery that began with the summoned creature and does not say how it ended','*shows s-called 1 time(s) as it began and 0 as it ended*',{ param($r) & $called (Logged $r.life 'camp' 'recover')[0] }),
    @('recovery-former-summon','a recovery that ended with a summoned creature it did not begin with','*shows s-called 0 time(s) as it began and 1 as it ended*',{ param($r) $c = (Logged $r.life 'camp' 'recover')[0]; & $called $c; $c.ended = @($c.ended) + @($c.roster)[-1]; $c.roster = @($c.roster | Where-Object { $_.unit -cne 's-called' }) }),
    @('recovery-former-summon','a recovery that lists the summoned creature twice','*shows s-called 2 time(s) as it began and 2 as it ended*',{ param($r) $c = (Logged $r.life 'camp' 'recover')[0]; & $called $c; $one = @($c.roster)[-1]; $c.roster = @($c.roster) + $one; $c.ended = @($c.ended) + $one + $one }),
    @('recovery-former-summon','a summoned creature with a mark','*called up no creature of owner that a rest passes over*',{ param($r) (Row $r 'call').result.summoned.resurrectOnRest = 1 }),
    @('recovery-former-summon','a summoned creature that the rest tries','*tried to bring s-called back*',{ param($r) $row = (Logged $r.life 'camp' 'recover')[0]; Put $r.life $r.steps $row.n @{ k = 'try'; unit = 's-called'; id = 'id-s-called'; recovery = $row.n } }),
    @('recovery-former-summon','a summoned creature up after the rest','*s-called is back in the world (later of camp)*',{ param($r) $l = (Row $r 'camp').result.later.'s-called'; $l.missing = $false; $l | Add-Member finallyDead $false }),
    @('recovery-horse-newsave','a retraining that gave a rank of five','*The retraining, after it: owner level 3, rank 5*',{ param($r) (Row $r 'gendarme').result.rankAfter.rank = 5 }),
    @('recovery-horse-newsave','a new Horse of 15,000 experience','*with 15000 of 9000*',{ param($r) (Row $r 'gendarme').result.rankAfter.petExperience = 15000 }),
    @('recovery-horse-newsave','a rank that ran ahead during the retraining','*at its level 2: owner level 2, rank 4*',{ param($r) (Row $r 'gendarme').result.commits[1].rank = 4 }),
    @('recovery-horse-redeadsave','a dead Horse of the save that woke before the retraining','*became Conscious in later*',{ param($r) Put $r.life $r.steps 0 @{ k = 'life'; step = 'later'; unit = 'riderMount'; id = 'id-riderMount-first'; state = 'Conscious'; was = 'Dead' } }),
    @('recovery-horse-redeadsave','a dead Horse of the save that is seen alive','*(later) does not lie finally dead*',{ param($r) $l = (Row $r 'later').result.life.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true }),
    @('recovery-horse-redeadsave','an attempt to revive without a rest','*brought back in a run without a rest*',{ param($r) Put $r.life $r.steps 0 @{ k = 'try'; step = 'still'; unit = 'ownerMount'; id = 'id-ownerMount' } }),
    @('recovery-horse-redeadsave','the dead Horse kept over the retraining','*kept the companion the rider had*',{ param($r) $m = (Row $r 'gendarme').result; $m.mount[0] = $m.mount[1] }),
    @('recovery-horse-rewellsave','a saved Horse that lies dead','*The Horse of the save (loaded) is Dead*',{ param($r) Set-Gone (Row $r 'loaded').result.life.riderMount }),
    @('recovery-horse-rewellsave','a new Horse of 15,000 experience over the saved one','*with 15000 of 9000*',{ param($r) (Row $r 'gendarme').result.rankAfter.petExperience = 15000 }),
    @('recovery-gendarme','a Gendarme of the first level whose Horse has 15,000 experience','*second at level 3, rank 3, due level 3, companion level 3 with 15000 of 9000*',{ param($r) $r.actors.second.ranks[2].petExperience = 15000 }),
    @('recovery-gendarme','a Gendarme of the first level without the levels before','*second has the rank of 1 levels*',{ param($r) $r.actors.second.ranks = @($r.actors.second.ranks[2]) }),
    @('recovery-gendarme-dead','a rider whose rank ran ahead before the retraining','*rider at level 2, rank 3*',{ param($r) $r.actors.rider.ranks[1].rank = 3 }),
    @('recovery-gendarme-dead','a retraining that gave a rank of five','*rank 5*',{ param($r) (Row $r 'gendarme').result.rankAfter.rank = 5 }),
    @('recovery-horse-newsave','a second companion feature','*more than one companion feature*',{ param($r) (Row $r 'gendarme').result.rankAfter.grants = @('a','b') }),
    # What the native retraining leaves of the owner, and nobody else's revival beside it.
    @('recovery-horse-redeadsave','a revival of the old Horse in the very retraining','*without a rest: try of riderMount in gendarme*',{ param($r) Put $r.life $r.steps 2 @{ k = 'try'; step = 'gendarme'; unit = 'riderMount'; id = 'id-riderMount-first' } }),
    @('recovery-horse-redeadsave','a revival of the owner before the retraining','*without a rest: try of rider in later*',{ param($r) (Logged $r.life 'gendarme' 'try')[0].step = 'later' }),
    @('recovery-horse-redeadsave','a revival of the owner without the attempt','*gendarme is not the one retraining of rider*',{ param($r) Mute $r.life 'gendarme' @('try') }),
    @('recovery-horse-redeadsave','a second revival of the owner','*gendarme is not the one retraining of rider*',{ param($r) $x = (Logged $r.life 'gendarme' 'resurrected')[0]; Put $r.life $r.steps $x.n @{ k = 'resurrected'; step = 'gendarme'; unit = 'rider'; id = 'id-rider'; is = $x.is } }),
    @('recovery-horse-redeadsave','a revival of the owner some frames later','*gendarme is not the one retraining of rider*',{ param($r) (Logged $r.life 'gendarme' 'resurrected')[0].f += 3 }),
    @('recovery-horse-redeadsave','an owner who had been down','*brought rider back from something*',{ param($r) foreach ($k in 'try','resurrected') { $i = (Logged $r.life 'gendarme' $k)[0].is; $i.conscious = $false; $i.life = 'Unconscious' } }),
    @('recovery-horse-rewellsave','a revival inside a rest''s call','*without a rest: resurrected of rider in gendarme*',{ param($r) (Logged $r.life 'gendarme' 'resurrected')[0] | Add-Member recovery 1 }),
    # Progression on the way and after it.
    @('recovery-horse-newsave','the old Horse of 15,000 experience in the midst of the retraining','*at its level 1: the old companion changed*with 15000 of 9000*',{ param($r) & $older $r; (Row $r 'gendarme').result.commits[0].petExperience = 15000 }),
    @('recovery-horse-newsave','the old Horse again after the new one','*at its level 3: the old companion after the new one*',{ param($r) $g = (Row $r 'gendarme').result; $g.commits[2].pet = $g.mount[0] }),
    @('recovery-horse-newsave','no Horse, and yet its experience','*at its level 2: no companion, and companion level  with 15000*',{ param($r) & $older $r; (Row $r 'gendarme').result.commits[1].petExperience = 15000 }),
    @('recovery-horse-newsave','a new level 3 Horse without experience','*at its level 3: companion level 3 with 0 of 9000 experience*',{ param($r) (Row $r 'gendarme').result.commits[2].petExperience = 0 }),
    @('recovery-horse-newsave','a new Horse whose threshold nobody recorded','*at its level 2 does not say what companion there was*',{ param($r) (Row $r 'gendarme').result.commits[1].petNext = $null }),
    @('recovery-horse-newsave','a rank of another source','*at its level 2 does not say where the rank comes from*',{ param($r) (Row $r 'gendarme').result.commits[1].source = 'c' * 32 }),
    @('recovery-horse-newsave','a rank without a source at the end','*after it does not say where the rank comes from*',{ param($r) (Row $r 'gendarme').result.rankAfter.source = $null }),
    @('recovery-horse-newsave','a Horse of another companion feature','*after it has another companion feature*',{ param($r) (Row $r 'gendarme').result.rankAfter.grants = @('c' * 32) }),
    @('recovery-horse-newsave','a rank given at level 20 alone','*its givers are not the Cavalier''s mount alone*',{ param($r) (Row $r 'gendarme').result.rankAfter.givers[0].levels = @(20) }),
    @('recovery-horse-newsave','a rank that a second class gives too','*its givers are not the Cavalier''s mount alone*',{ param($r) $a = (Row $r 'gendarme').result.rankAfter; $a.givers = @($a.givers) + [pscustomobject]@{ progression = 'c' * 32; levels = @(1) } }),
    @('recovery-horse-redeadsave','a new Horse of 15,000 experience in the settled look and the save alone','*The rider and the new companion (settled): *with 15000 experience*',{ param($r) (Row $r 'settled').result.life.riderMount.experience = 15000; (Row $r 'save').result.lives.riderMount.experience = 15000 }),
    @('recovery-gendarme','a retrained Gendarme''s Horse of 15,000 experience at the end','*The new Horse (end) is *with 15000 experience*',{ param($r) (Row $r 'end').result.life.riderMount.experience = 15000 }),
    @('recovery-horse-newsave','a rider of rank 5 in the settled look alone','*The rider and the new companion (settled): owner level 3, rank 5*',{ param($r) $l = (Row $r 'settled').result.life.rider; $l.features = @($l.features | ForEach-Object { $_ -creplace '^(1670990255e4fe948a863bafd5dbda5d):3$', '$1:5' }) }),
    @('recovery-horse-rewellsave','a rider of rank 5 in the settled look of the saved input','*The rider and the new companion (settled): owner level 3, rank 5*',{ param($r) $l = (Row $r 'settled').result.life.rider; $l.features = @($l.features | ForEach-Object { $_ -creplace '^(1670990255e4fe948a863bafd5dbda5d):3$', '$1:5' }) }),
    @('recovery-horse-redeadsave','15,000 experience in the look at once after the retraining alone','*The rider and the new companion (retrained): *with 15000 experience*',{ param($r) (Row $r 'retrained').result.life.riderMount.experience = 15000 }),
    @('recovery-horse-rewellsave','15,000 experience in the save alone','*companion in the save: *with 15000 experience*',{ param($r) (Row $r 'save').result.lives.riderMount.experience = 15000 }),
    @('recovery-horse-newsave','a Horse named by another animal''s asset','*has another companion feature*',{ param($r) $r.units.riderMount.blueprint = 'AnimalCompanionUnitHorse:b7a14f25d3c94e0d8e6f1a2c5d90e431' }),
    # The next fight: one turn of the two, everybody in it, and nothing charged on the way.
    @('recovery-next-fight','a turn of the Horse of its own, in the frame of its rider''s','*riderMount did not begin its turn with rider*',{ param($r) $e = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.step -ceq 'horse-again' -and $_.unit -ceq 'riderMount' })[-1]; $e.turn = @(@($e.turn)[0], 'rider', 99.0) }),
    @('recovery-next-fight','both beginnings in the turn of the Horse','*began a turn that was not the one of rider*',{ param($r) foreach ($e in @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.step -ceq 'horse-again' -and $_.unit -clike 'rider*' })) { $e.turn[1] = 'riderMount' } }),
    @('recovery-next-fight','both beginnings in the turn of the hostile, in the round of the attack','*began a turn that was not the one of rider*',{ param($r) $w = @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'horse-hit' })[0].turn[0]; foreach ($e in @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -clike 'rider*' -and $_.turn[0] -eq $w -and $_.step -clike 'horse-*' })) { $e.turn[1] = 't-horse' } }),
    @('recovery-next-fight','the owner, who rolled higher, without a turn in round 1','*owner had no turn in round 1 of the fight of horse-foe*',{ param($r) $to = (Row $r 'horse-clear').f; $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'turn' -and $_.unit -ceq 'owner' -and $_.turn[0] -eq 1 -and $_.f -lt $to) }) }),
    @('recovery-next-fight','the hostile, who rolled lower, without a turn in round 1','*t-horse had no turn in round 1 of the fight of horse-foe*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'turn' -and $_.unit -ceq 't-horse' -and $_.turn[0] -eq 1) }) }),
    @('recovery-next-fight','a hostile who neither rolled nor had a turn','*initiative was rolled by * and *t-horse were there to fight*',{ param($r) $r.events = @($r.events | Where-Object { -not (($_.k -ceq 'init' -and $_.by -ceq 't-horse') -or ($_.k -ceq 'turn' -and $_.unit -ceq 't-horse')) }) }),
    @('recovery-next-fight','a companion of the earlier save left out of the fight','*initiative was rolled by * and *ownerMount* were there to fight*',{ param($r) $r.events = @($r.events | Where-Object { -not (($_.k -ceq 'init' -and $_.by -ceq 'ownerMount' -and $_.step -ceq 'dog-foe') -or ($_.k -ceq 'turn' -and $_.unit -ceq 'ownerMount' -and $_.step -clike 'dog-*')) }) }),
    @('recovery-next-fight','a ride that charged the Horse a standard action and gave it back','*horse-ride had riderMount at 6/0.974/0 on the way*and 0/0.974/0 was spent*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'command' -and $_.step -ceq 'horse-ride' -and $_.phase -ceq 'act' })[0].paid[0] = 6.0 }),
    @('recovery-next-fight','an attack that charged the Horse a swift action and gave it back','*horse-hit had riderMount at 0/0/6 on the way*and 0/0/0 was spent*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'horse-hit' })[0].standing.riderMount = @(1, 1, 0.0, 0.0, 6.0, 0) }),
    # A closed camp heals nobody, also not a little and not for a moment.
    @('recovery-next-fight','a closed camp that healed the dead Horse a little','*closed healed the dead riderMount: -200 hit points and 230 damage became -190 and 220 (later)*',{ param($r) $l = (Row $r 'closed').result.later.riderMount; $l.hp = -190; $l.damage = 220 }),
    @('recovery-next-fight','a dead Horse of one hit point after the closed camp','*dead riderMount went from -200 hit points and 230 damage to 1 hit points and 29 damage before camp (still, life)*',{ param($r) $l = (Row $r 'still').result.life.riderMount; $l.hp = 1; $l.damage = 29 }),
    @('recovery-next-fight','a dead Horse of one hit point as the rest begins','*dead riderMount went from *before camp (camp, before)*',{ param($r) $l = (Row $r 'camp').result.before.riderMount; $l.hp = 1; $l.damage = 29 }),
    @('recovery-next-fight','a full rest offered as a closed camp','*closed is no closed camp*',{ param($r) (Row $r 'closed').result.cancelled = $false }),
    # What the game's own recovery call left, which no event tells.
    @('recovery-former-summon','a former Horse still down as the recovery ended','*recovery of camp ended with riderMount still down*',{ param($r) $e = @((Logged $r.life 'camp' 'recover')[0].ended | Where-Object { $_.unit -ceq 'riderMount' })[0]; $e.finallyDead = $true; Set-Gone $e.is }),
    @('recovery-former-summon','a former Horse the recovery''s end says nothing of','*does not show riderMount at its end*',{ param($r) $c = (Logged $r.life 'camp' 'recover')[0]; $c.ended = @($c.ended | Where-Object { $_.unit -cne 'riderMount' }) }),
    @('recovery-former-summon','a former Horse revived outside the recovery','*revival of riderMount does not belong to the recovery of camp*',{ param($r) (Logged $r.life 'camp' 'resurrected' 'riderMount')[0].recovery = $null }),
    @('recovery-former-summon','two former animals healed by different amounts','*did not treat both alike: 19 and 4 hit points healed (after)*',{ param($r) $o = (Row $r 'camp').result.others; foreach ($all in $o.after, $o.later, (Row $r 'woke').result.others) { foreach ($p in @('id-riderMount', 20), @('id-secondMount', 5)) { $l = @($all | Where-Object { $_.id -ceq $p[0] })[0]; $l.hp = $p[1]; $l.damage = 30 - $p[1] } } }),
    @('recovery-former-summon','a former Horse that the night''s call alone does not hold','*did not treat both alike in the recovery of row *not in it*',{ param($r) $c = (Logged $r.life 'camp' 'recover')[1]; foreach ($list in 'roster','ended') { $c.$list = @($c.$list | Where-Object { $_.unit -cne 'riderMount' }) } }),
    @('recovery-former-summon','a former Horse dead again as the night''s call begins','*found riderMount Dead with -200 hit points, where it had been Conscious*',{ param($r) $e = @((Logged $r.life 'camp' 'recover')[1].roster | Where-Object { $_.unit -ceq 'riderMount' })[0]; $e.finallyDead = $true; Set-Gone $e.is }),
    @('recovery-former-summon','two former animals that the night''s call leaves with different hit points','*did not treat both alike in the recovery of row *30 to 20 and 30 to 5 hit points*',{ param($r) $c = (Logged $r.life 'camp' 'recover')[1]; foreach ($p in @('riderMount', 20), @('secondMount', 5)) { $e = @($c.ended | Where-Object { $_.unit -ceq $p[0] })[0]; $e.is.hp = $p[1]; $e.is.damage = 30 - $p[1] } }),
    @('recovery-former-summon','a former Horse with its owner again as the evening''s call finds it','*riderMount belongs to somebody again (recover of camp*',{ param($r) @((Logged $r.life 'camp' 'recover')[0].roster | Where-Object { $_.unit -ceq 'riderMount' })[0].is.master = 'id-rider' }),
    @('recovery-former-summon','a former Horse with its owner again as the night''s call leaves it','*riderMount belongs to somebody again (recover of camp*',{ param($r) @((Logged $r.life 'camp' 'recover')[1].ended | Where-Object { $_.unit -ceq 'riderMount' })[0].is.master = 'id-rider' }),
    @('recovery-former-summon','an owner who has the Horse again for the night','*Somebody has riderMount as companion again (night of camp*',{ param($r) (Logged $r.life 'camp' 'night' 'rider')[0].is.pet = 'id-riderMount' }),
    @('recovery-former-summon','a stranger who has the Horse in the night','*Somebody has riderMount as companion again (rest of camp*',{ param($r) (Logged $r.life 'camp' 'rest' 'main')[0].is.pet = 'id-riderMount' }),
    @('recovery-former-summon','an owner with another companion in the night''s call','*last owner of riderMount has a companion again (recover of camp*',{ param($r) @((Logged $r.life 'camp' 'recover')[1].roster | Where-Object { $_.unit -ceq 'rider' })[0].is.pet = 'id-new' }),
    @('recovery-former-summon','a former Horse with its owner beside it as it comes back','*riderMount has somebody at its side again (resurrected of camp*',{ param($r) (Logged $r.life 'camp' 'resurrected' 'riderMount')[0].other = ConvertFrom-Json (ConvertTo-Json (Logged $r.life 'camp' 'night' 'main')[0].is -Depth 9) }),
    @('recovery-former-summon','a look of the night that does not say whose the Horse is','*does not say whose companion it is*',{ param($r) (Logged $r.life 'camp' 'rest' 'riderMount')[0].is.PSObject.Properties.Remove('master') }),
    @('recovery-former-summon','an owner who has the Horse in the evening alone','*rider still has a companion in camp (evening)*',{ param($r) (Row $r 'camp').result.evening.rider.pet = 'id-riderMount' }),
    @('recovery-former-summon','two former animals healed unequally in the night and equal in the morning','*did not treat both alike: 19 and 12 hit points healed (rest, row *',{ param($r) Set-Healed $r @(1, 1, 13) @(1, 1, 13); $l = (Logged $r.life 'camp' 'rest' 'riderMount')[0].is; $l.hp = 20; $l.damage = 29 }),
    @('recovery-former-summon','two former animals that begin their night with unequal hit points','*did not treat both alike: 4 and 0 hit points healed (night, row *',{ param($r) Set-Healed $r @(1, 1, 13) @(1, 1, 13); $l = (Logged $r.life 'camp' 'night' 'riderMount')[0].is; $l.hp = 5; $l.damage = 44 }),
    @('recovery-former-summon','a lesser amount for one that is not whole with it','*did not treat both alike: 24 and 21 hit points healed*',{ param($r) Set-Healed $r @(1, 1, 25) @(1, 1, 22) }),
    @('recovery-former-summon','a former animal whose level nobody recorded','*does not say what level riderMount has*',{ param($r) @((Row $r 'camp').result.others.after | Where-Object { $_.id -ceq 'id-riderMount' })[0].PSObject.Properties.Remove('level') }),
    @('recovery-former-summon','a former Horse without the mark in the night''s call','*did not treat both alike in the recovery of row *',{ param($r) $e = @((Logged $r.life 'camp' 'recover')[1].roster | Where-Object { $_.unit -ceq 'riderMount' })[0]; $e.resurrectOnRest = 0 }),
    @('recovery-former-summon','a summoned creature up as the recovery ended','*s-called is up after its death: in the recovery*',{ param($r) $c = (Logged $r.life 'camp' 'recover')[0]; & $called $c; $x = ConvertFrom-Json (ConvertTo-Json $c.ended[0] -Depth 9); $x.unit = 's-called'; $x.id = 'id-s-called'; $x.resurrectOnRest = 0; $x.is.hp = 1; $x.is.conscious = $true; $c.ended = @($c.ended) + $x }),
    @('recovery-former-summon','a summoned creature that got up just before the game took it away','*s-called is up after its death: Conscious with 1 hit points as it went (after of camp)*',{ param($r) $l = (Row $r 'camp').result.after.'s-called'.last; $l.life = 'Conscious'; $l.conscious = $true; $l.finallyDead = $false; $l.hp = 1 }),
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
    @('a refused ride of a living Horse','*is refused to a rider on foot, and for nothing else*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'horse-up' })[0] | Add-Member refuse $true }), @('a creature called up under a companion''s name','*calls up no new creature*',{ param($p) $s = @($p.steps | Where-Object { $_.id -ceq 'quiet' })[0]; $s.do = 'cast'; foreach ($k in 'for','count') { $s.PSObject.Properties.Remove($k) }; $s | Add-Member actor 'owner'; $s | Add-Member ability ('a' * 32); $s | Add-Member as 'riderMount' }), @('a summoned creature that is simply switched off','*declares no death*',{ param($p) $at = [Array]::IndexOf(@($p.steps | ForEach-Object { $_.id }), 'quiet'); $p.steps = @($p.steps[0..$at]) + @([pscustomobject]@{ id = 'calls'; do = 'cast'; actor = 'owner'; ability = ('a' * 32); as = 's-called' }, [pscustomobject]@{ id = 'off'; do = 'inject'; unit = 's-called'; kill = $true; kills = $true }) + @($p.steps[($at + 1)..($p.steps.Count - 1)]) }),
    @('a rider of an earlier save where the run begins from the foundation','*is no rider of an earlier save*',{ param($p) $p.actors.rider | Add-Member saved $true }),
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

foreach ($case in @(@('a rider who is hired','*is not the rider of the save it begins from*',{ param($p) $p.actors.rider.PSObject.Properties.Remove('saved') }), @('a saved rider who is not saved','*is not the rider of the save it begins from*',{ param($p) $p.actors.rider.saved = $false }),
    @('a second rider','*is not the rider of the save it begins from*',{ param($p) $p.actors | Add-Member second ([pscustomobject]@{ level = 3; order = 'Sword'; mount = 'Dog'; race = 'halfling'; saved = $true }) }), @('a rider of another level','*is not the rider of the save it begins from*',{ param($p) $p.actors.rider.level = 4 }))) {
    $plan = Read-Plan 'recovery-horse-redeadsave'; $null = & $case[2] $plan; $why = Reason { Assert-KmcCavalierPlanDocument $plan }
    Check ($null -ne $why -and $why -clike $case[1]) "no plan over a save: $($case[0])$(if ($why -cnotlike $case[1]) { ' - said: ' + $why })"
}
# ---- over a restart: the names
foreach ($animal in 'horse','ridingdog') { foreach ($state in 'dead','well') { foreach ($n in 1..4) {
    $writer = "cav08-plan-recovery-$animal-${state}save-0$n"; $right = (Test-KmcBearBoarWriter $writer) -and (Get-KmcPlanSaveLeaf $writer) -ceq 'Manual_2_KMC_RECOVERY.zks'
    foreach ($letter in @('','b','c','d')) { $load = "cav08-recovery-cold-$animal-${state}save-0$n$letter"; $right = $right -and (Get-KmcBearBoarProducer $load) -ceq $writer -and (Get-KmcPlanSaveLeaf $load) -ceq 'Manual_2_KMC_RECOVERY.zks' }
    if ($n -eq 1 -or -not $right) { Check $right "the route of $writer" } } } }
Check (@('cav07-plan-recovery-horse-deadsave-01','cav08-plan-recovery-horse-deadsave-05','cav08-plan-recovery-dog-deadsave-01','cav08-plan-recovery-horse-01','cav08-plan-recovery-horse-save-01' | Where-Object { Test-KmcBearBoarWriter $_ }).Count -eq 0 -and
    @('cav08-recovery-cold-horse-deadsave-05','cav08-recovery-cold-horse-deadsave-01e','cav08-recovery-cold-horse-deadsave-01r','cav08-recovery-cold-horse-wellsave-01r','cav08-recovery-cold-ridingdog-deadsave-01r','cav08-recovery-cold-ridingdog-newsave-01','cav08-recovery-cold-horse-01','cav08-recovery-cold-bear-deadsave-01','cav07-recovery-cold-horse-deadsave-01' | Where-Object { Get-KmcBearBoarProducer $_ }).Count -eq 0) 'no other name takes the route'
Check ((Get-KmcPlanSaveLeaf 'cav08-plan-dwarf-horse-save-01') -ceq 'Manual_2_KMC_DWARFHORSE.zks' -and (Get-KmcPlanSaveLeaf 'cav08-bearboar-cold-bear-save-04b') -ceq 'Manual_2_KMC_BEARBOAR.zks') 'the other two saves keep their Manuals'
$protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeProtocol.cs'))
Check (@('^cav08-(plan-recovery-((horse|ridingdog)-(dead|well)|horse-(new|redead|rewell))save-0[1-4]|recovery-cold-((horse|ridingdog)-(dead|well)|horse-(new|redead|rewell))save-0[1-4][b-d]?)$','^cav08-plan-recovery-horse-re((dead|well)save-0[1-4])$','AgainName = "KMC_RECOVERY_NEW"','AgainLeaf = "Manual_3_KMC_RECOVERY_NEW.zks"','RecoveryName = "KMC_RECOVERY"','RecoveryLeaf = "Manual_2_KMC_RECOVERY.zks"','RecoveryProfile = "recovery"' | Where-Object { -not $protocol.Contains($_) }).Count -eq 0) 'the game side keeps the same names'

# The two plans that begin from another's save, and the runs that load what they write.
$right = $true; foreach ($state in 'dead','well') { foreach ($n in 1..4) {
    $from = "cav08-plan-recovery-horse-${state}save-0$n"; $again = "cav08-plan-recovery-horse-re${state}save-0$n"
    $right = $right -and (Test-KmcBearBoarWriter $again) -and (Get-KmcRecoveryInput $again) -ceq $from -and -not (Get-KmcRecoveryInput $from) -and (Get-KmcPlanInputLeaf $again) -ceq 'Manual_2_KMC_RECOVERY.zks' -and (Get-KmcPlanInputLeaf $from) -ceq 'Manual_1_KMC_CAV.zks' -and (Get-KmcPlanSaveLeaf $again) -ceq 'Manual_3_KMC_RECOVERY_NEW.zks'
    foreach ($letter in @('','b','c','d')) { $load = "cav08-recovery-cold-horse-re${state}save-0$n$letter"; $right = $right -and (Get-KmcBearBoarProducer $load) -ceq $again -and (Get-KmcPlanSaveLeaf $load) -ceq 'Manual_3_KMC_RECOVERY_NEW.zks' -and -not (Get-KmcRecoveryInput $load) }
    $right = $right -and (Test-KmcPlanFoundation $again $from ('a' * 64)) -and -not (Test-KmcPlanFoundation $again 'cav08-minimal-horse-02' '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a') -and -not (Test-KmcPlanFoundation $again ($from -creplace '-0\d$', '-05') ('a' * 64)) -and -not (Test-KmcPlanFoundation $from $from ('a' * 64)) } }
Check $right 'a plan over a save begins from the save of its own number, writes a third Manual, and has its own loads'
Check (@('cav08-plan-recovery-ridingdog-redeadsave-01','cav08-plan-recovery-horse-renewsave-01','cav08-plan-recovery-horse-redeadsave-05','cav08-recovery-cold-ridingdog-rewellsave-01','cav08-recovery-cold-horse-redeadsave-05' | Where-Object { (Test-KmcBearBoarWriter $_) -or (Get-KmcRecoveryInput $_) -or (Get-KmcBearBoarProducer $_) }).Count -eq 0) 'and no other name does'

# ---- the save step
function New-SaveRequest([string]$Name) { return ConvertFrom-Json (ConvertTo-Json -Depth 9 ([ordered]@{ runId = "cav08-plan-$Name-01"; cavalierCold = [ordered]@{ manual = [ordered]@{ gameId = 'game'; area = 'c' * 32; sha256 = 'e' * 64 } } })) }
function Saved([string]$Name, [scriptblock]$Edit) {
    $run = ConvertFrom-Json -InputObject $records[$Name]; $run | Add-Member plan (Read-Plan $Name)
    if ($Edit) { $null = . $Edit $run }
    $manual = (Row $run 'save').result.saved.manual; $fixture = [pscustomobject]@{ checkpoint = [pscustomobject]@{ manual = $manual; callbacks = 1; loads = 1; writes = 1; inputSha256 = 'e' * 64; inCombat = $false } }
    return Reason { Assert-KmcBearBoarSaveStep (New-SaveRequest $Name) $fixture $run }
}
foreach ($name in 'recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave','recovery-horse-newsave','recovery-horse-redeadsave','recovery-horse-rewellsave') { $why = Saved $name $null; Check ($null -eq $why) "${name}: the save step$(if ($why) { " - said: $why" })" }
foreach ($case in @(
    @('recovery-horse-deadsave','a dead save of a living companion','*saved companion does not lie finally dead*',{ param($r) $l = (Row $r 'save').result.lives.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true; & $shown $r $true $l.hp }),
    @('recovery-horse-deadsave','a dead save that shows its Horse alive','*The save (atSave) has the mount with*',{ param($r) & $shown $r $true 30 }),
    @('recovery-ridingdog-deadsave','a dead save that shows its Riding Dog alive','*The save (atSave) has the mount with*',{ param($r) & $shown $r $true 30 }),
    @('recovery-ridingdog-deadsave','a dead save with other hit points','*The save (atSave) has the mount with hp -150*',{ param($r) & $shown $r $false (-150) }),
    @('recovery-horse-wellsave','a well save that shows its Horse dead','*The save (atSave) has the mount with*',{ param($r) & $shown $r $false (-200) }),
    @('recovery-horse-deadsave','a save that holds the Horse as still as the plan did','*written with a mind of riderMount that is not its own*',{ param($r) $s = (Row $r 'save').result; $s.minds.riderMount.now = $false; $s.lives.riderMount.ai = $false }),
    @('recovery-horse-deadsave','a save whose look and whose switch disagree','*written with a mind of riderMount that is not its own*',{ param($r) (Row $r 'save').result.lives.riderMount.ai = $false }),
    @('recovery-horse-wellsave','a plan that let the Horse go after the save','*did not take the mind of riderMount again*',{ param($r) (Row $r 'save').result.mindsAfter.riderMount.now = $true }),
    @('recovery-horse-deadsave','a save that says nothing of the minds','*does not say whose mind it holds*',{ param($r) (Row $r 'save').result.PSObject.Properties.Remove('minds') }),
    @('recovery-horse-deadsave','a Horse that lived for a moment between the fight and the save','*riderMount was brought back before the save*',{ param($r) $n = (Logged $r.life 'blow' 'life' 'riderMount')[-1].n; Put $r.life $r.steps $n @{ k = 'life'; step = 'home'; unit = 'riderMount'; id = 'id-riderMount'; state = 'Conscious'; was = 'Dead' } }),
    @('recovery-ridingdog-deadsave','a Riding Dog that a revival reached on the way home','*riderMount was brought back before the save*',{ param($r) Put $r.life $r.steps $r.life.rows[-1].n @{ k = 'resurrected'; step = 'home'; unit = 'riderMount'; id = 'id-riderMount' } }),
    @('recovery-horse-deadsave','a Horse seen alive on the way home','*riderMount in home (before) does not lie finally dead*',{ param($r) $l = (Row $r 'home').result.before.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true }),
    @('recovery-horse-deadsave','a dead save of an animal that will get up by itself','*saved companion does not lie finally dead*',{ param($r) (Row $r 'save').result.lives.riderMount.finallyDead = $false }),
    @('recovery-horse-wellsave','a well save of a dead companion','*saved companion is Dead*',{ param($r) $l = (Row $r 'save').result.lives.riderMount; $l.life = 'Dead'; $l.dead = $true; $l.finallyDead = $true; $l.conscious = $false; & $shown $r $false $l.hp }),
    @('recovery-horse-wellsave','a well save of a Horse no rest brought back','*No rest of the plan*',{ param($r) Mute $r.life 'camp' @('resurrected') }),
    @('recovery-ridingdog-deadsave','another animal under the run''s name','*not the animal this run is named for*',{ param($r) (Row $r 'save').result.lives.riderMount.blueprint = '4016c7db400ab721ff125aef9e65e202' }),
    @('recovery-horse-deadsave','a save with somebody in the saddle','*Somebody rode*',{ param($r) $s = (Row $r 'save').result; $s.atSave.mounted = $true; $s.committed.mounted = $true; foreach ($x in $s.atSave, $s.committed) { $x.pairRider = 'id-rider'; $x.pairMount = 'id-riderMount'; $x.pairId = '33333333-3333-4333-8333-333333333333' } }))) {
    $why = Saved $case[0] $case[3]; Check ($null -ne $why -and $why -clike $case[2]) "refused: $($case[1])$(if ($why -cnotlike $case[2]) { " - said: $why" })"
}

# ---- the loading run: the save's own living beings, then a rest, a ride, a death, a rest and a ride
function New-Load([string]$Name) {
    $from = ConvertFrom-Json -InputObject $records[$Name]; $script:base = (Row $from 'save').result.lives; $seated = @{}; $script:f = 1000; $script:t = 5000.0; $dead = $Name -clike '*-deadsave'; $script:log = New-Object 'System.Collections.Generic.List[object]'; $script:stepId = 'load'
    $names = @($script:base.PSObject.Properties.Name); $units = @{}; foreach ($unit in $names) { $units[$unit] = @{ blueprint = "Saved:$($script:base.$unit.blueprint)" } }; $rows = New-Object 'System.Collections.Generic.List[object]'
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
    function Ride([string]$Up, [string]$Off, [int]$N) { Add $Up 'mount' ([ordered]@{ pair = [ordered]@{ id = "0000000$N-3333-4333-8333-333333333333"; generation = $N; rider = 'id-rider'; mount = $script:base.riderMount.id }; held = $true }); Add $Off 'dismount' ([ordered]@{ dismounted = $true; letGo = [ordered]@{ state = $(if ($N -gt 1) { 'Detached' } else { 'Retired' }); owes = $false; prepared = $false; off = $script:f + 5; owned = $N - 1; free = $script:f + 4 + $N; frames = $N - 1; seconds = 0.016 * ($N - 1); settled = $script:f + 6 } }) }
    function Ranked([string]$Pet, [int]$Level = 3) { return [ordered]@{ owner = 'id-rider'; level = $Level; experience = 5000; rank = $Level; source = $(if ($Level -gt 1) { $script:RecoveryBond.progression } else { $null }); givers = @([ordered]@{ progression = $script:RecoveryBond.progression; levels = @(2..20) }); grants = @($script:RecoveryBond[[string]$script:base.riderMount.blueprint]); due = @(0,2,3,3)[$Level]; pet = $Pet; petLevel = 3; petExperience = 5000; petNext = 9000 } }
    Add 'settings' 'policy' ([ordered]@{ policy = [ordered]@{ effective = [ordered]@{ trueDeath = $true; deathDoorCondition = $false } } })
    Add 'loaded' 'observe' ([ordered]@{ life = Look $dead; rank = Ranked 'id-riderMount' }); Add 'still' 'observe' ([ordered]@{ life = Look $dead })   # RecoveryColdSteps reads the rank at the load and at the end
    Add 'away' 'travel' ([ordered]@{ before = Look $dead; after = Look $dead }); Night 'camp' $dead; Add 'woke' 'observe' ([ordered]@{ life = Look $false }); Ride 'up' 'off' 1
    Add 'follow' 'walk' ([ordered]@{ goal = @(9.0, 0.0, 0.0); ai = $true; before = @(@(0.0, 0.0, 0.0), @(1.5, 0.0, 0.0), 1.5); selected = @('rider'); orders = @(); reselected = $true; after = @(@(9.0, 0.0, 0.0), @(1.5, 0.0, 0.0), 7.5)
        together = [ordered]@{ goal = @(0.5, 0.0, 1.5); before = @(@(9.0, 0.0, 0.0), @(1.5, 0.0, 0.0), 7.5); selected = @('rider','riderMount'); orders = @('UnitMoveTo'); after = @(@(0.5, 0.0, 0.7), @(-1.2, 0.0, 2.4), 2.4) } })
    $script:stepId = 'dies'; $ready = Look $false | Select-Object rider, riderMount; Log-Death 'riderMount' $true; $hurt = Look $true | Select-Object rider, riderMount; Add 'dies' 'strike' ([ordered]@{ foe = [ordered]@{ id = 'id-foe'; blueprint = 'x'; hostile = $true }; fight = @($true, $true, $true, $true); deal = [ordered]@{ by = 'id-foe'; to = 'id-riderMount'; asked = 230; share = 1.0; damage = 230; from = 30; left = -200 }; removed = $true; ready = $ready; mindsReturned = $true; peace = $script:f; hurt = $hurt; killed = (Look $true).riderMount; left = (Look $true | Select-Object rider, riderMount) }); Add 'lying' 'observe' ([ordered]@{ life = Look $true }); Night 'camp-again' $true
    Add 'woke-again' 'observe' ([ordered]@{ life = Look $false }); Ride 'up-again' 'off-again' 2
    Add 'end' 'observe' ([ordered]@{ life = Look $false; others = @(); rank = Ranked 'id-riderMount' })
    $settled = [ordered]@{ nativeLoadFailures = 0; loadInFlight = $false }
    return ConvertTo-Json -Depth 20 -Compress -InputObject ([ordered]@{ bearBoarCold = [ordered]@{ producer = "cav08-plan-$Name-01"; riderId = 'id-rider'; mountId = 'id-riderMount'; profileId = 'recovery'; finished = $true; admitted = $true; loads = 1; writes = 0
        final = [ordered]@{ state = (Snapshot $rows[$rows.Count - 1].result.life) }; restoration = $settled; restorationAfter = $settled; life = (Lives-Record); recovery = [ordered]@{ policy = [ordered]@{ restored = $true }; released = $true }; steps = $rows.ToArray()
        controls = [ordered]@{ shells = 4; bindings = 4; requests = 4; accepted = 4; rejected = 0; refused = 0 } } })
}
function New-LoadRequest([string]$Name) { return ConvertFrom-Json (ConvertTo-Json -Depth 9 ([ordered]@{ scenario = 'bearboar-cold'; runId = ('cav08-recovery-cold-' + ($Name -creplace '^recovery-', '') + '-01'); cavalierCold = [ordered]@{ producerRunId = "cav08-plan-$Name-01"; mainId = 'id-main'; ownerId = 'id-owner'; petId = 'id-ownerMount'; manual = [ordered]@{ sha256 = 'd' * 64 } }
    bearBoarCold = [ordered]@{ riderId = 'id-rider'; mountId = 'id-riderMount'; profileId = 'recovery'; waitSeconds = 0; expect = 'on-foot'; transfer = 'none'; roof = $false } })) }
$loads = @{}
function Loaded([string]$Name, [scriptblock]$Edit, [switch]$Older) {
    $cold = ConvertFrom-Json -InputObject $loads[$Name]; $request = New-LoadRequest $Name; if ($Edit) { $null = . $Edit $cold.bearBoarCold $request }
    $fixture = [pscustomobject]@{ plan = [pscustomobject]@{ steps = (ConvertFrom-Json -InputObject $records[$Name]).steps; actors = $(if ($Older) { $null } else { (ConvertFrom-Json -InputObject $records[$Name]).actors }) } }
    return (@((Reason { Assert-KmcBearBoarColdRequest $request }), (Reason { Assert-KmcBearBoarColdEvidence $request $cold }), (Reason { Assert-KmcBearBoarCold $request $cold $fixture })) | Where-Object { $_ }) -join ' || '
}
foreach ($name in 'recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave','recovery-horse-newsave','recovery-horse-redeadsave','recovery-horse-rewellsave') { $loads[$name] = New-Load $name; $why = Loaded $name $null; Check (-not $why) "${name}: a right loading run$(if ($why) { " - said: $why" })" }
$why = Loaded 'recovery-horse-deadsave' $null -Older; Check (-not $why) "a save of an older build, which recorded no rank, loads as well$(if ($why) { " - said: $why" })"
# One wrong value in one single look of a right record is refused by the rule for the whole run, wherever that look stands and whether or not a case of its plan
# reads it. Every look has its turn, each with the next kind of fault. Left out is what may be so: another number of hit points of somebody who is alive.
function Test-EveryState([string]$Of, $Run) {
    $missed = @(); $tried = 0; $known = @($Run.units.PSObject.Properties.Name | Where-Object { $_ -cnotlike 's-*' })
    foreach ($row in $Run.steps) { foreach ($one in @(@($row.before) + @($row.after) + @(Get-KmcPlanField $row.result 'units') | Where-Object { $null -ne $_ -and $known -ccontains [string]$_.unit })) { foreach ($kind in 'life','hp') { if ($kind -ceq 'hp' -and $one.life -cne 'Dead') { continue }; $was = $one.$kind; $tried++
        $one.$kind = $(if ($kind -ceq 'hp') { $was + 5 } elseif ($was -ceq 'Dead') { 'Conscious' } else { 'Dead' }); if ($null -eq (Reason { Assert-RecoveryWhole $Run })) { $missed += "$kind of $($one.unit) in $($row.id)" }; $one.$kind = $was } } }
    Check ($tried -ge 20 -and -not $missed.Count -and $null -eq (Reason { Assert-RecoveryWhole $Run })) "${Of}: each of $tried written states with another life is refused$(if ($missed.Count) { ' - missed ' + $missed.Count + ': ' + (@($missed | Select-Object -First 8) -join ', ') })"
}
function Find-Looks($Value, [string]$Where, $Into, [int]$Deep = 0) {
    if ($Deep -gt 8) { return }; if ($Value -is [array]) { $k = 0; foreach ($one in $Value) { Find-Looks $one "$Where[$k]" $Into ($Deep + 1); $k++ }; return }; if ($Value -isnot [pscustomobject]) { return }
    if ((Test-RecoveryLook $Value) -and $Value.id -clike 'id-*') { $Into.Add([pscustomobject]@{ look = $Value; where = $Where }) }; foreach ($one in $Value.PSObject.Properties) { Find-Looks $one.Value "$Where.$($one.Name)" $Into ($Deep + 1) }
}
function Test-EveryLook([string]$Of, $Run) {
    $sites = New-Object 'System.Collections.Generic.List[object]'; foreach ($row in $Run.steps) { Find-Looks $row.result $row.id $sites }; foreach ($row in $Run.life.rows) { Find-Looks $row "row $($row.n) $($row.k)" $sites }
    $known = @($Run.units.PSObject.Properties | Where-Object { $_.Name -cnotlike 's-*' } | ForEach-Object { [string]$_.Value.id }); $missed = @(); $turn = 0; $tried = 0
    foreach ($site in $sites) { $l = $site.look; if ($known -cnotcontains [string]$l.id) { continue }; $was = @{}; foreach ($field in 'id','life','conscious','dead','finallyDead','hp','damage','master','pet','level','experience','features','generation','resurrectOnRest','negativeLevels','forceKill') { if ($l.PSObject.Properties[$field]) { $was[$field] = $l.$field } }
        # Who stands in the list of those without an owner is anybody of the world: whether the right one is there is the plan's own case.
        $kinds = @($(if ($site.where -clike '*others*') { 'another life' } else { 'another unit' }), 'another life','another partner','a sum of hit points','another pair','another mark','a killing by force') + @(if ($l.PSObject.Properties['experience']) { 'a level','experience' }) + @(if ($l.finallyDead) { 'other hit points in death' }); $kind = $kinds[$turn++ % $kinds.Count]; $tried++
        switch ($kind) { 'another unit' { $l.id = 'id-else' } 'another life' { $up = -not $l.conscious; $l.life = $(if ($up) { 'Conscious' } else { 'Dead' }); $l.conscious = $up; $l.dead = -not $up; $l.finallyDead = -not $up } 'another partner' { if ($null -ne $l.master) { $l.master = $null } elseif ($null -ne $l.pet) { $l.pet = $null } else { $l.pet = 'id-else' } } 'a sum of hit points' { $l.hp = $l.hp - 1 } 'another pair' { $l.generation = 99 } 'another mark' { if ($l.isPet) { $l.resurrectOnRest = 7 } else { $l.negativeLevels = 1 } } 'a killing by force' { $l.forceKill = $true } 'a level' { $l.level = 5 } 'experience' { $l.experience = 15000 } 'other hit points in death' { $l.hp = $l.hp - 7; $l.damage = $l.damage + 7 } }
        if ($null -eq (Reason { Assert-RecoveryWhole $Run })) { $missed += "$kind at $($site.where)" }; foreach ($field in $was.Keys) { $l.$field = $was[$field] } }
    Check ($tried -ge 20 -and -not $missed.Count -and $null -eq (Reason { Assert-RecoveryWhole $Run })) "${Of}: each of $tried looks with one wrong value is refused$(if ($missed.Count) { ' - missed ' + $missed.Count + ': ' + (@($missed | Select-Object -First 8) -join ', ') })"
}
# In every look at several, one of them left out: a different one in each, and in some their animal too.
function Test-EveryName([string]$Of, $Run) {
    $missed = @(); $turn = 0; $tried = 0
    foreach ($row in $Run.steps) { foreach ($field in @($row.result.PSObject.Properties)) { if ($field.Value -isnot [pscustomobject]) { continue }; $names = @($field.Value.PSObject.Properties | Where-Object { Test-RecoveryLook $_.Value } | ForEach-Object { $_.Name }); if (-not $names.Count) { continue }
        $out = @($names[$turn++ % $names.Count]); if ($turn % 2 -and $names -ccontains "$($out[0])Mount") { $out += "$($out[0])Mount" }; $kept = $field.Value; $less = [ordered]@{}; foreach ($one in $kept.PSObject.Properties) { if ($out -cnotcontains $one.Name) { $less[$one.Name] = $one.Value } }
        $row.result.($field.Name) = [pscustomobject]$less; $tried++; if ($null -eq (Reason { Assert-RecoveryWhole $Run })) { $missed += "$($out -join '+') in $($field.Name) of $($row.id)" }; $row.result.($field.Name) = $kept } }
    Check ($tried -ge 8 -and -not $missed.Count -and $null -eq (Reason { Assert-RecoveryWhole $Run })) "${Of}: each of $tried looks at several without one of them is refused$(if ($missed.Count) { ' - missed ' + ($missed -join ', ') })"
}
Test-EveryName 'the load of recovery-horse-deadsave' (Get-KmcRecoveryColdRun (New-LoadRequest 'recovery-horse-deadsave') (ConvertFrom-Json $loads['recovery-horse-deadsave']))
foreach ($name in 'recovery-former-summon','recovery-next-fight','recovery-horse-deadsave') { $run = ConvertFrom-Json $records[$name]; $run | Add-Member plan (Read-Plan $name); Test-EveryName $name $run }
foreach ($name in 'recovery-former-summon','recovery-turns','recovery-horse-redeadsave') { $run = ConvertFrom-Json $records[$name]; $run | Add-Member plan (Read-Plan $name); Test-EveryLook $name $run; Test-EveryState $name $run }
Test-EveryLook 'the load of recovery-horse-redeadsave' (Get-KmcRecoveryColdRun (New-LoadRequest 'recovery-horse-redeadsave') (ConvertFrom-Json $loads['recovery-horse-redeadsave']))
$sooner = { param($r, $id) $row = Row $r $id; $row.f = $row.f - 2; foreach ($one in $row.before) { $one.f = $one.f - 2 } }   # a step entered two frames earlier
foreach ($case in @(@('recovery-turns','a level that nobody gave','*no step gave it a level*',{ param($r) (Row $r 'end').result.life.rider.level = 4; (Row $r 'end').result.life.rider.experience = 1 }),
    @('recovery-next-fight','a blow told twice','*is in the record twice*',{ param($r) $e = @($r.events | Where-Object { $_.k -ceq 'deal' })[0]; $two = ConvertFrom-Json (ConvertTo-Json $e -Depth 9); $r.events = @($r.events) + $two }),
    @('recovery-next-fight','an act told twice for one swing','*The act of order * for its swing * is in the record twice*',{ param($r) $e = @($r.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.step -ceq 'dog-hit' })[0]; $two = ConvertFrom-Json (ConvertTo-Json $e -Depth 9); $two.n = $two.n + 0.1; $r.events = @($r.events) + $two }),
    @('recovery-next-fight','a turn that is not over as the next one begins','*before the one of rider was over*',{ param($r) $e = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'end' -and $_.unit -ceq 'rider' })[0]; $r.events = @($r.events | Where-Object { $_ -ne $e }) }))) {
    $why = Judge $case[0] $records[$case[0]] $case[3]; Check (@($why | Where-Object { $_ -clike $case[2] }).Count) "refused: $($case[0]): $($case[1])$(if (-not @($why | Where-Object { $_ -clike $case[2] }).Count) { ' - said: ' + ($why -join ' || ') })" }
# The same wrong thing told in many looks at once: a record that agrees with itself and is still no right one.
function Looks-Of($Run, [string]$Id, [scriptblock]$When) { $sites = New-Object 'System.Collections.Generic.List[object]'; foreach ($row in $Run.steps) { Find-Looks $row.result $row.id $sites }; foreach ($row in $Run.life.rows) { Find-Looks $row "row $($row.n) $($row.step) $($row.k)" $sites }; return @($sites | Where-Object { [string]$_.look.id -ceq $Id -and (& $When $_.where) } | ForEach-Object { $_.look }) }
$old = { param($r, $names, $when) $was = (Row $r 'mount').result.pair.generation; $n = 0; foreach ($name in $names) { foreach ($l in Looks-Of $r "id-$name" $when) { $l.generation = $was; $n++ } }; if (-not $n) { throw 'no look was changed' } }
# Somebody left out of a look, and of every fight after it.
$without = { param($r, [string]$Look, [string]$Who) (Row $r $Look).result.life.PSObject.Properties.Remove($Who); $n = @($r.events | Where-Object { $_.k -ceq 'init' })[0].n - 1; $r.events = @($r.events | Where-Object { $_.n -lt $n -or -not (($_.k -ceq 'init' -and $_.by -ceq $Who) -or ($_.k -ceq 'turn' -and $_.unit -ceq $Who)) }) }
# The Horse's own rows in its part of the attack: its command's (of one phase), its swing's, and the act with another price.
$horseRow = { param($r, $Phase) @($r.events | Where-Object { $_.step -ceq 'horse-own' -and $_.k -ceq 'command' -and $_.unit -ceq 'riderMount' -and $_.phase -ceq $Phase })[0] }
$horseSwing = { param($r) @($r.events | Where-Object { $_.step -ceq 'horse-own' -and $_.k -ceq 'attack' })[0] }
# What a step shows of one of the two's actions.
$riderRow = { param($r, $Step, $Who) @($r.events | Where-Object { $_.k -ceq 'command' -and $_.step -ceq $Step -and $_.unit -ceq $Who -and $_.phase -ceq 'start' })[0] }
# A strike of opportunity of the rider just before a step ends: free, and seen with what he has spent.
$strike = { param($r, $Step, $Paid) $f = (Row $r $Step).done.f; $n = @($r.events | Where-Object { $_.f -le $f } | Sort-Object n)[-1].n + 0.5; $e = ConvertFrom-Json (ConvertTo-Json -Depth 20 -Compress -InputObject (& $riderRow $r 'horse-hit' 'rider')); $e.PSObject.Properties.Remove('owed'); $e.PSObject.Properties.Remove('waiting'); $e.phase = 'act'; $e.type = 'UnitAttackOfOpportunity'; $e.free = $true; $e.command = 9999; $e.step = $Step; $e.f = $f; $e.n = $n; $e | Add-Member paid $Paid; $r.events = @($r.events) + $e }
$actions = { param($r, $Step, $Side, $Unit, $To) @((Row $r $Step).$Side | Where-Object { $_.unit -ceq $Unit })[0].actions = $To }
# More of its swings in the same command, each with its act; what they say of its actions is given.
$horseMore = { param($r, $Number, $Had, $Paid) $a = ConvertFrom-Json (ConvertTo-Json (& $horseSwing $r) -Depth 9); $c = ConvertFrom-Json (ConvertTo-Json (& $horseRow $r 'act') -Depth 9); $at = (& $horseRow $r 'act').n; $a.n = $at + 0.2 * $Number; $a.id = 9000 + $Number; $a.number = $Number; $a.standing.riderMount = @(1, 1) + $Had + 0; $c.n = $at + 0.2 * $Number + 0.1; $c.paid = $Paid; $r.events = @($r.events) + $a + $c }
$why = Judge 'recovery-next-fight' $records['recovery-next-fight'] { param($r) & $horseMore $r 1 @(6.0, 3.0, 0.0) @(6.0, 3.0, 0.0); & $horseMore $r 2 @(6.0, 3.0, 0.0) @(6.0, 3.0, 0.0) }; Check ($why.Count -eq 0) "three swings of the Horse in its one attack, paid at the first, are right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
# One more swing of the same command while the Stop is under way, after which the command is over by itself.
$horseLate = { param($r, $Had, $Paid) & $horseMore $r 1 $Had $Paid; $stop = @($r.events | Where-Object { $_.step -ceq 'horse-stop' })[0]; $n = $stop.n; $k = 0.5; foreach ($e in @($r.events)[-2..-1]) { $e.step = 'horse-stop'; $e.f = $stop.f; $e.n = $n - $k; $k -= 0.1 } }
$trip = { param($r) @($r.events | Where-Object { $_.k -ceq 'maneuver' -and $_.step -ceq 'dog-own' })[0] }
$why = Judge 'recovery-next-fight' $records['recovery-next-fight'] { param($r) if (-not (& $trip $r)) { throw 'no trip' }; $r.events = @($r.events | Where-Object { $_.k -cne 'maneuver' }) }; Check ($why.Count -eq 0) "a bite of the Riding Dog that does not try to trip is right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
# The one swing and the one act of a rider's own attack, and that attack as a full one, which costs the move action too.
$swing = { param($r, $Step, $Who) @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $Step -and $_.by -ceq $Who })[0] }
$hisAct = { param($r, $Step, $Who) @($r.events | Where-Object { $_.k -ceq 'command' -and $_.step -ceq $Step -and $_.unit -ceq $Who -and $_.phase -ceq 'act' })[0] }
$whole = { param($r) (& $swing $r 'horse-hit' 'rider').full = $true; (& $hisAct $r 'horse-hit' 'rider').paid = @(6.0, 3.0, 0.0); (& $swing $r 'horse-own' 'riderMount').standing.rider = @(1, 1, 6.0, 3.0, 0.0, 0)
    foreach ($at in @('horse-hit','after'), @('horse-own','before'), @('horse-own','after'), @('horse-stop','before'), @('horse-stop','after'), @('horse-last','before')) { & $actions $r $at[0] $at[1] 'rider' @(6.0, 3.0, 0.0) } }
$why = Judge 'recovery-next-fight' $records['recovery-next-fight'] { param($r) & $whole $r }; Check ($why.Count -eq 0) "a full attack of the rider, paid with both actions at its first act, is right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
# A strike of opportunity of the rider before the ordered attack begins, and what stands against the rider after it.
$early = { param($r, $Left) & $strike $r 'horse-hit' @($Left, 0.0, 0.0); $e = @($r.events)[-1]; $first = & $riderRow $r 'horse-hit' 'rider'; $e.n = $first.n - 0.5; $e.f = $first.f }
$why = Judge 'recovery-next-fight' $records['recovery-next-fight'] { param($r) & $early $r 0.0 }; Check ($why.Count -eq 0) "a free strike of opportunity before the ordered attack is right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
$why = Judge 'recovery-next-fight' $records['recovery-next-fight'] { param($r) & $strike $r 'horse-last' @(6.0, 0.0, 0.0) }; Check ($why.Count -eq 0) "a strike of opportunity of the rider as the turn ends is right and free$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
$why = Judge 'recovery-next-fight' $records['recovery-next-fight'] { param($r) & $horseLate $r @(6.0, 3.0, 0.0) @(6.0, 3.0, 0.0); @($r.events | Where-Object { $_.step -ceq 'horse-stop' -and $_.k -ceq 'command' -and $_.phase -ceq 'end' })[0].result = 'Success' }; Check ($why.Count -eq 0) "a last swing of the Horse as its rider stops, at no more cost, is right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
$why = Judge 'recovery-next-fight' $records['recovery-next-fight'] { param($r) $n = (& $horseRow $r 'start').n; foreach ($p in 'start','act','end') { $c = ConvertFrom-Json (ConvertTo-Json (& $horseRow $r 'act') -Depth 9); $c.phase = $p; $c.type = 'UnitAttackOfOpportunity'; $c.command = 8800; $c.free = $true; $c.action = 'Free'; if ($p -ceq 'act') { $c.paid = @(0.0, 0.0, 0.0) } else { $c.PSObject.Properties.Remove('paid') }; $c.n = $n - 0.5 + 0.1 * @('start','act','end').IndexOf($p); $r.events = @($r.events) + $c }
    $a = ConvertFrom-Json (ConvertTo-Json (& $horseSwing $r) -Depth 9); $a.n = $n - 0.45; $a.id = 8801; $a.order = 8800; $a.opportunity = $true; $a.full = $false; $r.events = @($r.events) + $a }; Check ($why.Count -eq 0) "a reaction of the Horse beside its own attack is right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
$small = { param($r) foreach ($l in Looks-Of $r 'id-secondMount' { $true }) { if ($l.PSObject.Properties['experience']) { $l.level = 2; $l.experience = 2000 } } }
$oneRank = { param($r) foreach ($l in Looks-Of $r 'id-second' { $true }) { if ($l.PSObject.Properties['features']) { $l.features = @($l.features | ForEach-Object { $_ -creplace '^(1670990255e4fe948a863bafd5dbda5d):\d+$', '$1:1' }) } } }
$wrong = @(
    @('recovery-dog-ridden','a level 3 rider whose Horse stayed at level 2','*companion of second has level 2 with 2000 experience*',$small),
    @('recovery-dog-ridden','the same, with a history that says so too','*second at level 2, rank 1*',{ param($r) & $small $r; & $oneRank $r; foreach ($one in $r.actors.second.ranks) { $one.rank = 1; $one.due = 2; $one.petLevel = 2; $one.petExperience = 2000; $one.petNext = 5000 } }),
    @('recovery-dog-ridden','a Horse of level 3 whose history ends at level 2','*second at level 3, rank 3, due level 3, companion level 2*',{ param($r) $one = $r.actors.second.ranks[2]; $one.petLevel = 2; $one.petExperience = 2000; $one.petNext = 5000 }),
    @('recovery-dog-ridden','a Horse whose history is of another animal','*second at level 1: another pair*',{ param($r) foreach ($one in $r.actors.second.ranks) { $one.pet = 'id-else' } }),
    @('recovery-dog-ridden','a Cavalier of level 3 whose rank never grew','*second, a Cavalier of level 3, has the companion rank 1*',$oneRank),
    @('recovery-mammoth-ridden','a Mammoth of level 5 all the time','*companion of rider has level 5 with 15000 experience*',{ param($r) foreach ($l in Looks-Of $r 'id-riderMount' { $true }) { if ($l.PSObject.Properties['experience']) { $l.level = 5; $l.experience = 15000 } } }),
    @('recovery-druid-fight','a Ranger with the rank of a Cavalier','*a Ranger of level 5, has the companion rank 5*',{ param($r) foreach ($l in Looks-Of $r 'id-rider' { $true }) { if ($l.PSObject.Properties['features']) { $l.features = @($l.features | ForEach-Object { $_ -creplace '^(1670990255e4fe948a863bafd5dbda5d):2$', '$1:5' }) } } }),
    @('recovery-mammoth-ridden','a rider of another level than the plan gave','*rider has level 6 in*not 7*',{ param($r) foreach ($l in Looks-Of $r 'id-rider' { $true }) { if ($l.PSObject.Properties['level']) { $l.level = 6 } } }),
    @('recovery-dog-ridden','a Horse that lives as its fatal blow ends','*secondMount in after of blow-second is Conscious with 30 hit points*',{ param($r) foreach ($one in (Row $r 'blow-second').after) { if ($one.unit -ceq 'secondMount') { $one.life = 'Conscious'; $one.hp = 30 } } }),
    @('recovery-conditions-fight','a Horse that lives as Raise Dead is asked about','*ask-raise asked about rider=Conscious second=Conscious riderMount=Conscious*',{ param($r) foreach ($step in 'ask-raise','ask-resurrection') { foreach ($one in (Row $r $step).result.units) { if ($one.unit -ceq 'riderMount') { $one.life = 'Conscious'; $one.hp = 30 } } } }),
    @('recovery-spells','a question about the dead without a word whether they are','*does not say whether it lives*',{ param($r) foreach ($one in (Row $r 'ask-raise').result.units) { $one.PSObject.Properties.Remove('life') } }),
    @('recovery-dog-ridden','a Horse whose death the fight never told','*list and the record of the lives differ: secondMount Dead*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'life' -and $_.unit -ceq 'secondMount') }) }),
    @('recovery-dog-ridden','a mark to be brought back that came and went','*secondMount has the resurrectOnRest*',{ param($r) foreach ($l in Looks-Of $r 'id-secondMount' { param($w) $w -clike 'saddled*' }) { $l.resurrectOnRest = 0 } }),
    @('recovery-dog-ridden','a call that asks for another mark than the animal has','*is asked for with finally dead * and the mark*',{ param($r) foreach ($one in (Logged $r.life 'camp' 'recover')[0].roster) { if ($one.unit -ceq 'secondMount') { $one.is.resurrectOnRest = 0 } } }),
    @('recovery-dog-ridden','a Horse killed by force','*was changed by something that no plan does*',{ param($r) foreach ($l in Looks-Of $r 'id-secondMount' { param($w) $w -clike 'lying*' }) { $l.forceKill = $true } }),
    @('recovery-dog-ridden','a Horse whose abilities were drained in the night','*secondMount has the attributeDrain*',{ param($r) foreach ($l in Looks-Of $r 'id-secondMount' { param($w) $w -clike 'end*' }) { $l.attributeDrain = 4 } }),
    @('recovery-dog-ridden','Death''s Door under settings without it','*settings that do not know it*',{ param($r) foreach ($l in Looks-Of $r 'id-secondMount' { param($w) $w -clike 'lying*' }) { $l.deathDoor = $true; $l.conditions = @('DeathDoor') } }),
    @('recovery-door-fight','Death''s Door without its condition','*at Death''s Door*',{ param($r) foreach ($l in Looks-Of $r 'id-riderMount' { param($w) $w -clike 'alive*' }) { $l.deathDoor = $true } }),
    @('recovery-mammoth-ridden','a history of levels that leaves the fifth out','*rider gained level 5 as level 6*',{ param($r) foreach ($one in $r.actors.rider.ranks) { if ($one.level -ge 5) { $one.level = $one.level + 1 } } }),
    @('recovery-dog-ridden','a fatal blow of less damage than it took','*hit points before blow*',{ param($r) $d = @($r.events | Where-Object { $_.k -ceq 'deal' -and $_.step -ceq 'blow' })[-1]; $d.damage = $d.damage - 5 }),
    @('recovery-dog-ridden','a Dog finally dead a frame before the hit','*dead in blow before the damage*',{ param($r) & $sooner $r 'blow'; $d = @($r.events | Where-Object { $_.k -ceq 'deal' -and $_.step -ceq 'blow' -and $_.to -ceq 'riderMount' })[-1]; foreach ($one in Logged $r.life 'blow' 'finally' 'riderMount') { $one.f = $d.f - 1 } }),
    @('recovery-horse-deadsave','a Horse finally dead a frame before the hit','*dead in blow before the damage*',{ param($r) & $sooner $r 'blow'; $d = @($r.events | Where-Object { $_.k -ceq 'deal' -and $_.step -ceq 'blow' -and $_.to -ceq 'riderMount' })[-1]; foreach ($one in Logged $r.life 'blow' 'finally' 'riderMount') { $one.f = $d.f - 1 } }),
    @('recovery-horse-deadsave','a pair written down before its save began','*The pair of save (atSave) is of frame*',{ param($r) $row = Row $r 'save'; $row.result.atSave.frame = $row.f - 100 }),
    @('recovery-horse-deadsave','a pair written down after its save was over','*The pair of save (committed) is of frame*',{ param($r) $row = Row $r 'save'; $row.result.committed.frame = $row.done.f + 90 }),
    @('recovery-horse-wellsave','a living pair written down before its save began','*The pair of save (atSave) is of frame*',{ param($r) $row = Row $r 'save'; $row.result.atSave.frame = $row.f - 100 }),
    @('recovery-horse-wellsave','a living pair written down after its save was over','*The pair of save (committed) is of frame*',{ param($r) $row = Row $r 'save'; $row.result.committed.frame = $row.done.f + 90 }),
    @('recovery-horse-redeadsave','a settled rank of five','*gendarme, settled: *rank 5*',{ param($r) (Row $r 'gendarme').result.ranks[0].rank = 5 }),
    @('recovery-horse-redeadsave','a settled Horse of 15,000 experience','*gendarme, settled: *15000 experience*',{ param($r) (Row $r 'gendarme').result.ranks[0].petExperience = 15000 }),
    @('recovery-horse-rewellsave','a settled Horse of 15,000 experience over the living one','*gendarme, settled: *15000 experience*',{ param($r) (Row $r 'gendarme').result.ranks[0].petExperience = 15000 }),
    @('recovery-horse-rewellsave','another next threshold as it settled','*gendarme, settled: the next level*15000*',{ param($r) (Row $r 'gendarme').result.ranks[0].petNext = 15000 }),
    @('recovery-horse-newsave','a retraining that never settled','*gendarme settled 0 levels*',{ param($r) (Row $r 'gendarme').result.ranks = @() }),
    @('recovery-turns','a fourth level that gave 15,000 experience','*15000 experience*',{ param($r) (Row $r 'grow').result.ranks[1].petExperience = 15000 }),
    @('recovery-turns','a fourth level whose feature did not grow','*shows the growth False at rank 4*',{ param($r) (Row $r 'grow').result.granted.upgraded = $false }),
    @('recovery-druid-ranger','a Ranger whose taken Horse has the rank of a Druid','*The companion''s feature in the end of ranger*',{ param($r) (Row $r 'ranger').result.companionLevels[0].rank = 5 }),
    @('recovery-mammoth-ridden','a Mammoth of two sources','*by one active source*',{ param($r) $r.actors.rider.granted.ownership.sources = 2 }),
    @('recovery-former-summon','a called creature that somebody hit as well','*is not the declared wounds of s-called alone*',{ param($r) $d = ConvertFrom-Json (ConvertTo-Json @($r.events | Where-Object { $_.k -ceq 'deal' })[-1] -Depth 9); $d.step = 'dies-called'; $d.to = 's-called'; $r.events += $d }),
    @('recovery-former-summon','a called creature finally dead with other hit points','*is not of the death that dies-called confirmed*',{ param($r) foreach ($one in Logged $r.life 'dies-called' 'finally') { $one.is.hp = -150 } }),
    @('recovery-horse-redeadsave','a rank of five in the grant of the saved Horse','*The companion''s feature in the save that held rider*rank 5*',{ param($r) $r.actors.rider.granted.rank = 5 }),
    @('recovery-horse-rewellsave','a rank of five in the grant of the saved living Horse','*The companion''s feature in the save that held rider*rank 5*',{ param($r) $r.actors.rider.granted.rank = 5 }),
    @('recovery-horse-redeadsave','a source of the saved Horse that is not active','*the save that held rider*by one active source*',{ param($r) $r.actors.rider.granted.ownership.active = $false }),
    @('recovery-horse-rewellsave','a source of the saved living Horse that is not active','*the save that held rider*by one active source*',{ param($r) $r.actors.rider.granted.ownership.active = $false }),
    @('recovery-horse-redeadsave','a grant of another animal in the save','*The companion''s feature in the save that held rider*id-else*',{ param($r) $r.actors.rider.granted.id = 'id-else' }),
    @('recovery-horse-rewellsave','no grant of the saved Horse','*the save that held rider does not show the one feature*',{ param($r) $r.actors.rider.granted = $null }),
    @('recovery-horse-rewellsave','a rank of five as the save held him','*rider gained the rank 5*',{ param($r) $r.actors.rider.ranks[0].rank = 5 }),
    @('recovery-horse-newsave','no ranks of the hiring, and a settled Horse of 15,000 experience','*rider has the rank of 0 levels*',{ param($r) $r.actors.rider.PSObject.Properties.Remove('ranks'); (Row $r 'gendarme').result.ranks[0].petExperience = 15000 }),
    @('recovery-turns','no ranks of the hirings, and a fourth level of 15,000 experience','*has the rank of 0 levels*',{ param($r) foreach ($who in 'rider','second') { $r.actors.$who.PSObject.Properties.Remove('ranks') }; (Row $r 'grow').result.ranks[1].petExperience = 15000 }),
    @('recovery-former-summon','a called creature that was hurt as it came','*took s-called from 20 of 30 hit points*',{ param($r) $l = (Row $r 'call').result.summoned; $l.hp = 20; $l.damage = 10 }),
    @('recovery-former-summon','a called creature lying at the end before it was confirmed','*confirmed the death of s-called before it happened*(left of*',{ param($r) & $sooner $r 'dies-called'; $l = (Row $r 'dies-called').result.left.'s-called'; $l.frame = $l.frame - 1 }),
    @('recovery-former-summon','a called creature confirmed dead before the game said so','*confirmed the death of s-called before it happened*',{ param($r) $l = (Row $r 'dies-called').result; $n = (Logged $r.life 'dies-called' 'life')[0].n - 1; $l.killed.n = $n; $l.hurt.'s-called'.n = $n }),
    @('recovery-horse-redeadsave','a Dog''s blueprint in the grant of the saved Horse','*the save that held rider gives the animal 9189*',{ param($r) $r.actors.rider.granted.blueprint = '918939943bf32ba4a95470ea696c2ba5' }),
    @('recovery-horse-rewellsave','the whole grant of a Riding Dog on the saved Horse','*the save that held rider gives the animal b7a1*',{ param($r) $g = $r.actors.rider.granted; $g.blueprint = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'; $g.feature = 'ddc68d9a8dd9645929f41037a8efdb9d' }),
    @('recovery-horse-redeadsave','a grant of another feature for the saved Horse','*the save that held rider comes from another feature*',{ param($r) $r.actors.rider.granted.feature = 'ddc68d9a8dd9645929f41037a8efdb9d' }),
    @('recovery-horse-redeadsave','a saved Horse that grew at rank 3','*shows the growth True at rank 3, set for 3*',{ param($r) $g = $r.actors.rider.granted; $g.upgradeAt = 3; $g.upgraded = $true }),
    @('recovery-horse-rewellsave','a saved Horse set to grow at 7','*shows the growth False at rank 3, set for 7*',{ param($r) $r.actors.rider.granted.upgradeAt = 7 }),
    @('recovery-druid-ranger','a Ranger''s Horse of the Cavalier''s feature','*the end of ranger comes from another feature*',{ param($r) (Row $r 'ranger').result.companionLevels[0].feature = 'b9cfcda10883b8e6a33f85f7ba829127' }),
    @('recovery-druid-fight','a Ranger''s rank of the Cavalier''s feature','*ranger, after it names another companion feature*',{ param($r) (Row $r 'ranger').result.rankAfter.grants = @('b9cfcda10883b8e6a33f85f7ba829127') }),
    @('recovery-druid-fight','a Druid''s rank of the Cavalier''s feature','*druid, after it names another companion feature*',{ param($r) (Row $r 'druid').result.rankAfter.grants = @('ddc68d9a8dd9645929f41037a8efdb9d') }),
    @('recovery-druid-fight','a Ranger''s rank of the Druid''s animal','*ranger, after it names another companion feature*',{ param($r) (Row $r 'ranger').result.rankAfter.grants = @('5c8e2b9a417f4d63a1d07e3bf26c9184') }),
    @('recovery-druid-fight','the selection above the Ranger''s animal, in both records','*ranger*another*feature*ee63330662126374e8785cc901941ac7*',{ param($r) $o = (Row $r 'ranger').result; $o.rankAfter.grants = @('ee63330662126374e8785cc901941ac7'); $o.companionLevels[0].feature = 'ee63330662126374e8785cc901941ac7' }),
    @('recovery-druid-ranger','a Ranger who ends with two companion features','*ranger, after it names another companion feature*',{ param($r) (Row $r 'ranger').result.rankAfter.grants = @('7db7c50677e39f09feef56f3831fc723','b9cfcda10883b8e6a33f85f7ba829127') }),
    @('recovery-turns','a fourth level whose rank names another feature','*grow at level 4 names another companion feature*',{ param($r) (Row $r 'grow').result.ranks[1].grants = @('ddc68d9a8dd9645929f41037a8efdb9d') }),
    @('recovery-turns','a hiring whose first rank names another feature','*rider at level 1 names another companion feature*',{ param($r) $r.actors.rider.ranks[0].grants = @('ddc68d9a8dd9645929f41037a8efdb9d') }),
    @('recovery-druid-fight','a Druid whose rank still comes from the Cavalier','*druid, after it still has its rank from the Cavalier*',{ param($r) (Row $r 'druid').result.rankAfter.source = $script:RecoveryBond.progression }),
    @('recovery-druid-fight','a Ranger whom the Cavalier''s progression still gives a rank','*ranger, after it still has its rank from the Cavalier*',{ param($r) (Row $r 'ranger').result.rankAfter.givers[0].progression = $script:RecoveryBond.progression }),
    @('recovery-turns','a fourth level by another progression','*grow at level 4 has its rank from*',{ param($r) (Row $r 'grow').result.ranks[1].source = 'e' * 32 }),
    @('recovery-wolf-fight','a Fighter whom the Cavalier''s progression still gives a rank','*fighter left rider*rank 0*a1762daa*',{ param($r) (Row $r 'fighter').result.rankAfter.givers = @([pscustomobject]@{ progression = $script:RecoveryBond.progression; levels = @(2..20) }) }),
    @('recovery-wolf-centipede','a Fighter whose rank still names the Cavalier as its source','*fighter-second left second*a1762daa*',{ param($r) (Row $r 'fighter-second').result.rankAfter.source = $script:RecoveryBond.progression }),
    @('recovery-wolf-fight','a Fighter who kept a rank','*fighter-second left second*rank 3*',{ param($r) (Row $r 'fighter-second').result.rankAfter.rank = 3 }),
    @('recovery-wolf-centipede','a Fighter who kept a companion feature','*fighter left rider*b9cfcda1*',{ param($r) (Row $r 'fighter').result.rankAfter.grants = @('b9cfcda10883b8e6a33f85f7ba829127') }),
    @('recovery-wolf-fight','two of the three given ranks, with the same animal','*rider, a Fighter of level 3, has the companion rank 2*',{ param($r) foreach ($l in Looks-Of $r 'id-rider' { $true }) { if ($l.PSObject.Properties['features']) { $l.features = @($l.features | ForEach-Object { $_ -creplace '^(1670990255e4fe948a863bafd5dbda5d):3$', '$1:2' }) } } }),
    @('recovery-wolf-centipede','two of the three given ranks of the Centipede''s owner','*second, a Fighter of level 3, has the companion rank 2*',{ param($r) foreach ($l in Looks-Of $r 'id-second' { $true }) { if ($l.PSObject.Properties['features']) { $l.features = @($l.features | ForEach-Object { $_ -creplace '^(1670990255e4fe948a863bafd5dbda5d):3$', '$1:2' }) } } }),
    @('recovery-wolf-fight','a Fighter who still has the Cavalier''s progression','*a Fighter, still has the progression*',{ param($r) foreach ($l in Looks-Of $r 'id-rider' { $true }) { if ($l.PSObject.Properties['features']) { $l.features = @($l.features) + "$($script:RecoveryBond.progression):1" } } }),
    @('recovery-druid-fight','a Druid with the Cavalier''s Riding Dog beside the own','*second, a Druid, has the companion features*',{ param($r) foreach ($l in Looks-Of $r 'id-second' { $true }) { if ($l.PSObject.Properties['features']) { $l.features = @($l.features) + 'ddc68d9a8dd9645929f41037a8efdb9d:1' } } }),
    @('recovery-mammoth-ridden','a Cavalier''s rank given from level 5 on','*from the Cavalier''s mount at the levels 5*',{ param($r) $r.actors.rider.ranks[6].givers[0].levels = @(5..20) }),
    @('recovery-wolf-fight','a Fighter''s features nowhere, and a Centipede of rank 1','*second in * does not say everything: features is not there*',{ param($r) & $small $r; foreach ($l in Looks-Of $r 'id-second' { $true }) { $l.PSObject.Properties.Remove('features') } }),
    @('recovery-wolf-centipede','a Fighter''s features nowhere, and a Centipede of rank 1','*second in * does not say everything: features is not there*',{ param($r) & $small $r; foreach ($l in Looks-Of $r 'id-second' { $true }) { $l.PSObject.Properties.Remove('features') } }),
    @('recovery-wolf-fight','the other Fighter''s features nowhere','*rider in * does not say everything: features is not there*',{ param($r) foreach ($l in Looks-Of $r 'id-rider' { $true }) { $l.PSObject.Properties.Remove('features') } }),
    @('recovery-wolf-centipede','an animal without its experience','*riderMount in * does not say everything: experience is not there*',{ param($r) foreach ($l in Looks-Of $r 'id-riderMount' { $true }) { $l.PSObject.Properties.Remove('experience') } }),
    @('recovery-turns','a row that does not say whose the animal is','*does not say everything: master is not there*',{ param($r) @($r.life.rows | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq 'riderMount' })[0].is.PSObject.Properties.Remove('master') }),
    @('recovery-olegs','a rider who is not shown after the journey','*rider in after of * is not shown*',{ param($r) $a = @($r.steps | Where-Object { $_.do -ceq 'travel' -and $_.result.PSObject.Properties['after'] })[0].result.after; $a.rider = [pscustomobject]@{ missing = $true } }),
    @('recovery-next-fight','the player''s character in no look before the fights and with no turn in them','*life of woke shows *has to show main, owner*',{ param($r) & $without $r 'woke' 'main' }),
    @('recovery-next-fight','a fight after a look that leaves somebody out','*The last look before horse-foe is at *not at everybody*',{ param($r) & $without $r 'woke' 'main' }),
    @('recovery-next-fight','a pair nobody looked at from the saddle','*life of saddled shows rider, riderMount, and it has to show*',{ param($r) $l = (Row $r 'saddled').result.life; foreach ($out in 'second','secondMount') { $l.PSObject.Properties.Remove($out) } }),
    @('recovery-next-fight','a wound without the rider','*hurt of blow shows riderMount, and it has to show*',{ param($r) (Row $r 'blow').result.hurt.PSObject.Properties.Remove('rider') }),
    @('recovery-next-fight','an observation without its look','*still has no look ''life''*',{ param($r) (Row $r 'still').result.PSObject.Properties.Remove('life') }),
    @('recovery-next-fight','a swing that does not show the Horse''s actions','*horse-hit does not show the actions of riderMount*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'horse-hit' })[0].standing.PSObject.Properties.Remove('riderMount') }),
    @('recovery-next-fight','a swing that shows a part of the Horse''s actions, one of them spent','*horse-hit does not show the actions of riderMount*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'horse-hit' })[0].standing.riderMount = @(1, 1, 6.0, 0.0) }),
    @('recovery-next-fight','a standing charge of the Horse between two zeros','*horse-hit had riderMount at 6/0/0 on the way*and 0/0/0 was spent*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'horse-hit' })[0].standing.riderMount = @(1, 1, 6.0, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a swing that does not show the Riding Dog''s actions','*dog-hit does not show the actions of secondMount*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'dog-hit' })[0].standing.PSObject.Properties.Remove('secondMount') }),
    @('recovery-next-fight','an attack of the Horse whose act names no price','*horse-own does not show that rider''s animal paid once*',{ param($r) (& $horseRow $r 'act').paid = $null }),
    @('recovery-next-fight','an attack of the Horse whose act cost nothing','*horse-own does not show that rider''s animal paid once*: 0/0/0*',{ param($r) (& $horseRow $r 'act').paid = @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','an attack of the Horse paid twice at once','*horse-own does not show that rider''s animal paid once*: 12/3/0*',{ param($r) (& $horseRow $r 'act').paid = @(12.0, 3.0, 0.0) }),
    @('recovery-next-fight','an attack of the Horse paid again at its second swing','*horse-own does not show that rider''s animal paid once*: 12/3/0 after swing 1*',{ param($r) & $horseMore $r 1 @(6.0, 3.0, 0.0) @(12.0, 3.0, 0.0) }),
    @('recovery-next-fight','a full attack of the Horse without its move action','*horse-own does not show that rider''s animal paid once*: 6/0/0*',{ param($r) (& $horseRow $r 'act').paid = @(6.0, 0.0, 0.0) }),
    @('recovery-next-fight','a Horse that had paid as its first swing fell','*horse-own had riderMount at 6/0/0 as its swing 0 fell, not at 0/0/0*',{ param($r) (& $horseSwing $r).standing.riderMount = @(1, 1, 6.0, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a Horse that had paid from its rider''s swing on','*horse-own does not begin with every action of rider''s animal unspent*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'horse-hit' })[0].standing.riderMount = @(1, 1, 6.0, 0.0, 0.0, 0); (& $horseSwing $r).standing.riderMount = @(1, 1, 6.0, 0.0, 0.0, 0)
        foreach ($at in @((Row $r 'horse-hit'), 'after'), @((Row $r 'horse-own'), 'before')) { @($at[0].($at[1]) | Where-Object { $_.unit -ceq 'riderMount' })[0].actions = @(6.0, 0.0, 0.0) } }),
    @('recovery-next-fight','a Horse that still owed an action as its attack began','*animal began its attack in horse-own with ''6'' of a standard action*',{ param($r) (& $horseRow $r 'start').owed = 6.0 }),
    @('recovery-next-fight','an attack of the Horse of which nobody says what it owed','*animal began its attack in horse-own with '''' of a standard action*',{ param($r) (& $horseRow $r 'start').PSObject.Properties.Remove('owed') }),
    @('recovery-next-fight','a swing of the Horse at somebody else','*horse-own swing 0 of rider''s animal is not its attack''s own on t-horse*',{ param($r) (& $horseSwing $r).to = 'main' }),
    @('recovery-next-fight','a swing of the Horse that is another command''s','*horse-own swing 0 of rider''s animal is not its attack''s own on t-horse*',{ param($r) (& $horseSwing $r).order = 1 }),
    @('recovery-next-fight','an attack of the Horse on somebody else','*horse-own holds another act of rider''s animal than its one attack on t-horse*',{ param($r) foreach ($p in 'start','act') { (& $horseRow $r $p).to = 'main' } }),
    @('recovery-next-fight','an attack of the Horse that is no part of its rider''s click','*horse-own holds another act of rider''s animal than its one attack on t-horse*',{ param($r) foreach ($p in 'start','act') { (& $horseRow $r $p).type = 'UnitAttack' } }),
    @('recovery-next-fight','a free attack of the Horse','*horse-own holds another act of rider''s animal than its one attack on t-horse*',{ param($r) foreach ($p in 'start','act') { (& $horseRow $r $p).free = $true } }),
    @('recovery-next-fight','an attack of the Horse before the one of its rider was over','*animal began its attack in horse-own before the one of its rider was over*',{ param($r) (& $horseRow $r 'start').n = @($r.events | Where-Object { $_.step -ceq 'horse-own' -and $_.k -ceq 'command' -and $_.unit -ceq 'rider' -and $_.phase -ceq 'end' })[0].n - 0.5 }),
    @('recovery-next-fight','a Horse that never struck','*horse-own shows 0 orders, 0 swings and 0 acts of rider''s animal*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.step -ceq 'horse-own' -and (($_.k -ceq 'command' -and $_.unit -ceq 'riderMount') -or $_.k -ceq 'attack')) }) }),
    @('recovery-next-fight','a Riding Dog whose attack was only a reaction','*dog-own shows 1 orders, 0 swings and 1 acts of second''s animal*',{ param($r) @($r.events | Where-Object { $_.step -ceq 'dog-own' -and $_.k -ceq 'attack' })[0].opportunity = $true }),
    @('recovery-next-fight','a Riding Dog whose bite cost nothing','*dog-own does not show that second''s animal paid once*',{ param($r) @($r.events | Where-Object { $_.step -ceq 'dog-own' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0].paid = @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','an attack of the Horse that cost its rider another action','*horse-own cost rider 3 of its move action, not 0*',{ param($r) @((Row $r 'horse-own').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[1] = 3.0 }),
    @('recovery-next-fight','an attack of the Horse that was free again at the end','*horse-own cost riderMount 0 of its standard action, not 6*',{ param($r) @((Row $r 'horse-own').after | Where-Object { $_.unit -ceq 'riderMount' })[0].actions = @(0.0, 3.0, 0.0) }),
    @('recovery-next-fight','an attack of the Horse in another turn','*horse-own holds an act of the pair in another turn*',{ param($r) foreach ($e in $r.events) { if ($e.step -ceq 'horse-own' -and $e.k -cin 'command','attack') { $e.turn = @(9, 'rider', 9.0) } } }),
    @('recovery-next-fight','a Stop that gives the Horse its standard action back','*horse-stop cost riderMount -6 of its standard action, not 0*',{ param($r) & $actions $r 'horse-stop' 'after' 'riderMount' @(0.0, 3.0, 0.0); & $actions $r 'horse-last' 'before' 'riderMount' @(0.0, 3.0, 0.0) }),
    @('recovery-next-fight','a Stop that gives the rider an action back','*dog-stop cost second -6 of its standard action, not 0*',{ param($r) & $actions $r 'dog-stop' 'after' 'second' @(0.0, 0.0, 0.0); & $actions $r 'dog-done' 'before' 'second' @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','a Stop that charges the Riding Dog a move action','*dog-stop cost secondMount 3 of its move action, not 0*',{ param($r) & $actions $r 'dog-stop' 'after' 'secondMount' @(6.0, 3.0, 0.0); & $actions $r 'dog-done' 'before' 'secondMount' @(6.0, 3.0, 0.0) }),
    @('recovery-next-fight','a swing of the Horse during the Stop that costs another move action','*does not show that rider''s animal paid once*: 6/6/0 after swing 1*',{ param($r) & $horseLate $r @(6.0, 3.0, 0.0) @(6.0, 6.0, 0.0); & $actions $r 'horse-stop' 'after' 'riderMount' @(6.0, 6.0, 0.0); & $actions $r 'horse-last' 'before' 'riderMount' @(6.0, 6.0, 0.0) }),
    @('recovery-next-fight','a second order of the Horse during the Stop','*horse-own shows 2 orders*',{ param($r) $c = ConvertFrom-Json (ConvertTo-Json (& $horseRow $r 'start') -Depth 9); $c.command = 8900; $c.step = 'horse-stop'; $c.n = @($r.events | Where-Object { $_.step -ceq 'horse-stop' })[0].n + 0.5; $r.events = @($r.events) + $c }),
    @('recovery-next-fight','a second order of the rider during the Stop','*horse-stop holds another act of rider''s pair*',{ param($r) $c = ConvertFrom-Json (ConvertTo-Json @($r.events | Where-Object { $_.step -ceq 'horse-hit' -and $_.k -ceq 'command' -and $_.phase -ceq 'start' })[0] -Depth 9); $c.command = 8900; $c.step = 'horse-stop'; $c.n = @($r.events | Where-Object { $_.step -ceq 'horse-stop' })[0].n + 0.5; $r.events = @($r.events) + $c }),
    @('recovery-next-fight','an attack of the Horse as its turn ends','*horse-last holds another act of rider''s pair*',{ param($r) & $horseLate $r @(6.0, 3.0, 0.0) @(6.0, 3.0, 0.0); foreach ($e in @($r.events)[-2..-1]) { $e.step = 'horse-last'; $e.n = $e.n + 0.8 } }),
    @('recovery-next-fight','an attack of the Horse that nothing ended','*attack of rider''s animal in horse-own was not over once*',{ param($r) $r.events = @($r.events | Where-Object { $_.step -cne 'horse-stop' }) }),
    @('recovery-next-fight','a swing of the Horse after its attack was over','*attack of rider''s animal in horse-own was not over once*',{ param($r) & $horseLate $r @(6.0, 3.0, 0.0) @(6.0, 3.0, 0.0); foreach ($e in @($r.events)[-2..-1]) { $e.n = $e.n + 0.8 } }),
    @('recovery-next-fight','an action of the Horse that came back between two steps','*horse-stop began with riderMount at 0/3/0, and the step before had left it at 6/3/0*',{ param($r) foreach ($at in @('horse-stop','before'), @('horse-stop','after'), @('horse-last','before')) { & $actions $r $at[0] $at[1] 'riderMount' @(0.0, 3.0, 0.0) } }),
    @('recovery-next-fight','an action of the rider that came back before the end of the turn','*horse-last began with rider at 0/0/0, and the step before had left it at 6/0/0*',{ param($r) & $actions $r 'horse-last' 'before' 'rider' @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','an end of the turn that gives the Horse an action back','*end of the turn in horse-last left riderMount at 0/3/6, not at 6/3/6*',{ param($r) & $actions $r 'horse-last' 'after' 'riderMount' @(0.0, 3.0, 6.0) }),
    @('recovery-next-fight','an end of the turn that charges the Horse a second standard action','*end of the turn in horse-last left riderMount at 12/3/6, not at 6/3/6*',{ param($r) & $actions $r 'horse-last' 'after' 'riderMount' @(12.0, 3.0, 6.0) }),
    @('recovery-next-fight','an end of the turn that charges the Riding Dog a second move action','*end of the turn in dog-done left secondMount at 6/6/6, not at 6/3/6*',{ param($r) & $actions $r 'dog-done' 'after' 'secondMount' @(6.0, 6.0, 6.0) }),
    @('recovery-next-fight','an end of the turn that leaves the Riding Dog its other actions','*end of the turn in dog-done left secondMount at 6/0/0, not at 6/3/6*',{ param($r) & $actions $r 'dog-done' 'after' 'secondMount' @(6.0, 0.0, 0.0) }),
    @('recovery-next-fight','an end of the turn that leaves the rider the other actions','*end of the turn in horse-last left rider at 6/0/0, not at 6/3/6*',{ param($r) & $actions $r 'horse-last' 'after' 'rider' @(6.0, 0.0, 0.0) }),
    @('recovery-next-fight','an end of the turn that charges the Riding Dog''s rider twice','*end of the turn in dog-done left second at 12/3/6, not at 6/3/6*',{ param($r) & $actions $r 'dog-done' 'after' 'second' @(12.0, 3.0, 6.0) }),
    @('recovery-next-fight','an end of the turn that charges a second swift action','*end of the turn in dog-done left second at 6/3/12, not at 6/3/6*',{ param($r) & $actions $r 'dog-done' 'after' 'second' @(6.0, 3.0, 12.0) }),
    @('recovery-next-fight','an end of the turn of the ride that adds to what the Horse had walked','*end of the turn in horse-done left riderMount at 6/3.974/6, not at 6/3/6*',{ param($r) & $actions $r 'horse-done' 'after' 'riderMount' @(6.0, 3.974, 6.0) }),
    @('recovery-next-fight','the rider who owed 0.001 s as the attack began','*rider began its attack in horse-hit with ''0.001'' of a standard action*',{ param($r) (& $riderRow $r 'horse-hit' 'rider').owed = 0.001 }),
    @('recovery-next-fight','the rider who owed 0.01 s as the attack began','*rider began its attack in horse-hit with ''0.01'' of a standard action*',{ param($r) (& $riderRow $r 'horse-hit' 'rider').owed = 0.01 }),
    @('recovery-next-fight','the Riding Dog''s rider who owed 0.001 s as the attack began','*second began its attack in dog-hit with ''0.001'' of a standard action*',{ param($r) (& $riderRow $r 'dog-hit' 'second').owed = 0.001 }),
    @('recovery-next-fight','the Riding Dog''s rider who owed 0.01 s as the attack began','*second began its attack in dog-hit with ''0.01'' of a standard action*',{ param($r) (& $riderRow $r 'dog-hit' 'second').owed = 0.01 }),
    @('recovery-next-fight','a rider ready with a spent action, which is gone at the attack','*horse-again ended with rider at 6/0/0, and its turn had just begun*',{ param($r) & $actions $r 'horse-again' 'after' 'rider' @(6.0, 0.0, 0.0) }),
    @('recovery-next-fight','a Horse ready with a spent move action, which is gone at the attack','*horse-again ended with riderMount at 0/3/0, and its turn had just begun*',{ param($r) & $actions $r 'horse-again' 'after' 'riderMount' @(0.0, 3.0, 0.0) }),
    @('recovery-next-fight','a Horse ready with a moment of its move action spent before the ride','*horse-turn ended with riderMount at 0/0.001/0, and its turn had just begun*',{ param($r) & $actions $r 'horse-turn' 'after' 'riderMount' @(0.0, 0.001, 0.0) }),
    @('recovery-next-fight','a rider whose swift action does not come back in the next turn','*horse-third ended with rider at 0/0/6, and its turn had just begun*',{ param($r) & $actions $r 'horse-third' 'after' 'rider' @(0.0, 0.0, 6.0) }),
    @('recovery-next-fight','a rider of the Riding Dog ready with a spent action','*dog-turn ended with second at 6/0/0, and its turn had just begun*',{ param($r) & $actions $r 'dog-turn' 'after' 'second' @(6.0, 0.0, 0.0) }),
    @('recovery-next-fight','a Riding Dog whose actions do not come back in the next turn','*dog-again ended with secondMount at 6/3/6, and its turn had just begun*',{ param($r) & $actions $r 'dog-again' 'after' 'secondMount' @(6.0, 3.0, 6.0) }),
    @('recovery-next-fight','a Riding Dog whose attack is still spent in the third turn','*dog-third ended with secondMount at 6/0/0, and its turn had just begun*',{ param($r) & $actions $r 'dog-third' 'after' 'secondMount' @(6.0, 0.0, 0.0) }),
    @('recovery-next-fight','a wait for the turn that does not show the Horse','*horse-again does not show the actions of riderMount*',{ param($r) $row = Row $r 'horse-again'; $row.after = @($row.after | Where-Object { $_.unit -cne 'riderMount' }) }),
    @('recovery-next-fight','a turn that was over before the step that ends it','*The turn of second that dog-again waited for was over in dog-again*',{ param($r) $row = Row $r 'dog-again'; $n = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.step -ceq 'dog-again' -and $_.unit -ceq 'second' -and $_.phase -ceq 'start' })[-1].n; $e = @($r.events | Where-Object { $_.k -ceq 'turn' -and $_.unit -ceq 'second' -and $_.phase -ceq 'end' -and $_.n -gt $n } | Sort-Object n)[0]; $e.step = 'dog-again'; $e.f = $row.done.f; $e.n = $n + 1.5 }),
    @('recovery-next-fight','a trip that shows the riders action back for a moment','*dog-own had second at 0/0/0 on the way*and 6/0/0 was spent*',{ param($r) $m = & $trip $r; $m.standing.second = @(1, 1, 0.0, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a trip before which the riders action was back','*dog-own had second at 0/0/0 on the way*and 6/0/0 was spent*',{ param($r) $m = & $trip $r; $m.before.second = @(1, 1, 0.0, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a trip that costs the Riding Dog a move action for a moment','*dog-own had secondMount at 0/3/0 on the way*and 0/0/0 was spent*',{ param($r) $m = & $trip $r; $m.standing.secondMount = @(1, 1, 0.0, 3.0, 0.0, 0) }),
    @('recovery-next-fight','a trip that takes 3.0 s of the bites standard action from the Riding Dog','*dog-own had secondMount at 3/0/0 on the way*and 0/0/0 was spent*',{ param($r) $m = & $trip $r; $m.standing.secondMount = @(1, 1, 3.0, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a trip that takes 6.0 s of the bites standard action from the Riding Dog','*dog-own had secondMount at 6/0/0 on the way*and 0/0/0 was spent*',{ param($r) $m = & $trip $r; $m.standing.secondMount = @(1, 1, 6.0, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a trip that takes 0.001 s of the bites standard action from the Riding Dog','*dog-own had secondMount at 0.001/0/0 on the way*and 0/0/0 was spent*',{ param($r) $m = & $trip $r; $m.standing.secondMount = @(1, 1, 0.001, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a bite that was paid before it tried to trip','*dog-own had secondMount at 6/0/0 on the way*and 0/0/0 was spent*',{ param($r) $m = & $trip $r; $m.before.secondMount = @(1, 1, 6.0, 0.0, 0.0, 0); $m.standing.secondMount = @(1, 1, 6.0, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a strike of opportunity of the rider before the attack that leaves 0.001 s, which the attack then owes','*rider began its attack in horse-hit with ''0.001'' of a standard action*',{ param($r) & $early $r 0.001; (& $riderRow $r 'horse-hit' 'rider').owed = 0.001; (& $swing $r 'horse-hit' 'rider').standing.rider = @(1, 1, 0.001, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a strike of opportunity of the rider before the attack that leaves 0.01 s, which the attack then owes','*rider began its attack in horse-hit with ''0.01'' of a standard action*',{ param($r) & $early $r 0.01; (& $riderRow $r 'horse-hit' 'rider').owed = 0.01; (& $swing $r 'horse-hit' 'rider').standing.rider = @(1, 1, 0.01, 0.0, 0.0, 0) }),
    @('recovery-next-fight','the same strike when nothing is owed for it','*horse-hit had rider at 0.001/0/0 on the way*and 0/0/0 was spent*',{ param($r) & $early $r 0.001 }),
    @('recovery-next-fight','a first swing of rider in horse-hit with a moment already spent','*horse-hit had rider at 0.001/0/0 on the way*and 0/0/0 was spent*',{ param($r) (& $swing $r 'horse-hit' 'rider').standing.rider = @(1, 1, 0.001, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a first act of rider in horse-hit that did not pay everything yet','*horse-hit had rider at 5.999/0/0 on the way*and 6/0/0 was spent*',{ param($r) (& $hisAct $r 'horse-hit' 'rider').paid = @(5.999, 0.0, 0.0) }),
    @('recovery-next-fight','a first swing of second in dog-hit with a moment already spent','*dog-hit had second at 0.001/0/0 on the way*and 0/0/0 was spent*',{ param($r) (& $swing $r 'dog-hit' 'second').standing.second = @(1, 1, 0.001, 0.0, 0.0, 0) }),
    @('recovery-next-fight','a first act of second in dog-hit that did not pay everything yet','*dog-hit had second at 5.999/0/0 on the way*and 6/0/0 was spent*',{ param($r) (& $hisAct $r 'dog-hit' 'second').paid = @(5.999, 0.0, 0.0) }),
    @('recovery-next-fight','a full attack of the rider whose move action is paid only later','*horse-hit had rider at 6/0/0 on the way*and 6/3/0 was spent*',{ param($r) & $whole $r; (& $hisAct $r 'horse-hit' 'rider').paid = @(6.0, 0.0, 0.0) }),
    @('recovery-next-fight','a trip that does not show what the rider had before it','*dog-own does not show the actions of second at row*',{ param($r) $m = & $trip $r; $m.before.PSObject.Properties.Remove('second') }),
    @('recovery-next-fight','a trip that does not show what the Riding Dog had after it','*dog-own does not show the actions of secondMount at row*',{ param($r) $m = & $trip $r; $m.standing.PSObject.Properties.Remove('secondMount') }),
    @('recovery-next-fight','a rider who still owed an action as the attack began','*rider began its attack in horse-hit with ''6'' of a standard action*',{ param($r) (& $riderRow $r 'horse-hit' 'rider').owed = 6.0 }),
    @('recovery-next-fight','an attack of the rider of which nobody says what was owed','*rider began its attack in horse-hit with '''' of a standard action*',{ param($r) (& $riderRow $r 'horse-hit' 'rider').PSObject.Properties.Remove('owed') }),
    @('recovery-next-fight','an attack of the rider that owes a word','*rider began its attack in horse-hit with ''none'' of a standard action*',{ param($r) (& $riderRow $r 'horse-hit' 'rider').owed = 'none' }),
    @('recovery-next-fight','a rider of the Riding Dog who still owed an action as the attack began','*second began its attack in dog-hit with ''6'' of a standard action*',{ param($r) (& $riderRow $r 'dog-hit' 'second').owed = 6.0 }),
    @('recovery-next-fight','an attack of the Riding Dog''s rider of which nobody says what was owed','*second began its attack in dog-hit with '''' of a standard action*',{ param($r) (& $riderRow $r 'dog-hit' 'second').PSObject.Properties.Remove('owed') }),
    @('recovery-next-fight','a rider who has the action back for a moment as the turn ends','*horse-last had rider at 0/0/0 on the way*and 6/0/0 was spent*',{ param($r) & $strike $r 'horse-last' @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','a ride whose way is given back before the turn ends','*horse-done began with riderMount at 0/0/0, and the step before had left it at 0/0.974/0*',{ param($r) & $actions $r 'horse-done' 'before' 'riderMount' @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','a turn without an order that begins with a spent action','*dog-last began with second at 6/0/0, and the step before had left it at 0/0/0*',{ param($r) & $actions $r 'dog-last' 'before' 'second' @(6.0, 0.0, 0.0) }),
    @('recovery-next-fight','a turn without an order that is left with an action','*end of the turn in dog-last left secondMount at 0/0/0, not at 6/3/6*',{ param($r) & $actions $r 'dog-last' 'after' 'secondMount' @(0.0, 0.0, 0.0) }),
    @('recovery-next-fight','a Stop that does not show the Riding Dog''s actions','*dog-stop does not show the actions of secondMount*',{ param($r) $row = Row $r 'dog-stop'; $row.after = @($row.after | Where-Object { $_.unit -cne 'secondMount' }) }),
    @('recovery-next-fight','a Horse that had walked before its attack','*horse-own does not begin with every action of rider''s animal unspent*',{ param($r) & $actions $r 'horse-hit' 'before' 'riderMount' @(0.0, 0.9, 0.0); & $actions $r 'horse-hit' 'after' 'riderMount' @(0.0, 0.9, 0.0); & $actions $r 'horse-own' 'before' 'riderMount' @(0.0, 0.9, 0.0); @($r.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'horse-hit' })[0].standing.riderMount = @(1, 1, 0.0, 0.9, 0.0, 0) }),
    @('recovery-next-fight','a Mount refused on the Riding Dog twice','*refused did not click rider''s own dead companion*',{ param($r) (Row $r 'refused').result = ConvertFrom-Json (ConvertTo-Json (Row $r 'refused-second').result -Depth 9) }),
    @('recovery-next-fight','a Mount refused on the Horse twice','*refused-second did not click second''s own dead companion*',{ param($r) (Row $r 'refused-second').result = ConvertFrom-Json (ConvertTo-Json (Row $r 'refused').result -Depth 9) }),
    @('recovery-next-fight','a refused click on the other''s animal','*refused did not click rider''s own dead companion*',{ param($r) (Row $r 'refused').result.target.id = 'id-secondMount' }),
    @('recovery-next-fight','a refused click on an animal of another master','*refused did not click rider''s own dead companion*',{ param($r) (Row $r 'refused').result.target.master = 'id-second' }),
    @('recovery-next-fight','a refused click by a rider who has another companion','*refused did not click rider''s own dead companion*',{ param($r) (Row $r 'refused').result.target.ownPet = 'id-secondMount' }),
    @('recovery-next-fight','a refused click on an animal of another kind','*refused did not click rider''s own dead companion*',{ param($r) (Row $r 'refused').result.target.blueprint = 'f' * 32 }),
    @('recovery-next-fight','a refused Mount that does not say who was clicked','*refused did not click rider''s own dead companion*',{ param($r) (Row $r 'refused').result.PSObject.Properties.Remove('target') }),
    @('recovery-next-fight','a dead Horse that could be mounted as it was clicked','*refused was clicked with ownReady ''True''*',{ param($r) (Row $r 'refused').result.target.ownReady = $true }),
    @('recovery-next-fight','a dead Horse of which nobody says whether it could be mounted','*refused was clicked with ownReady ''''*',{ param($r) (Row $r 'refused').result.target.PSObject.Properties.Remove('ownReady') }),
    @('recovery-spells','a question that saw nobody','*ask-resurrection asked about ,*',{ param($r) (Row $r 'ask-resurrection').result.units = @() }),
    @('recovery-dog-ridden','a rider who is in no pair in the look from the saddle','*in no pair in*nothing had ended the pair*',{ param($r) foreach ($l in Looks-Of $r 'id-rider' { param($w) $w -clike 'saddled*' }) { $l.generation = $null } }),
    @('recovery-dog-ridden','a second mount that is the ended pair again','*made no new pair*',{ param($r) (Row $r 'first-up').result.pair.id = (Row $r 'mount').result.pair.id }),
    @('recovery-mammoth-ridden','a second pair by the id of the first','*made no new pair*',{ param($r) (Row $r 'mount-second').result.pair.id = (Row $r 'mount').result.pair.id }),
    @('recovery-mammoth-ridden','a pair with the animal of somebody else','*put second on another animal*',{ param($r) (Row $r 'mount-second').result.pair.mount = 'id-riderMount' }),
    @('recovery-mammoth-ridden','a pair without a number','*made a pair without a number*',{ param($r) (Row $r 'mount-second').result.pair.generation = 0 }),
    @('recovery-mammoth-ridden','the second pair''s end before anything ended it','*nothing had ended the pair*',{ param($r) foreach ($l in Looks-Of $r 'id-second' { param($w) $w -clike 'saddled*' }) { $l.generation = $null } }),
    @('recovery-dog-ridden','a state of before the fatal blow as the one after it','*secondMount in after of blow-second is of frame*',{ param($r) $row = Row $r 'blow-second'; $was = @($row.before | Where-Object { $_.unit -ceq 'secondMount' })[0]; $row.after = @($row.after | Where-Object { $_.unit -cne 'secondMount' }) + (ConvertFrom-Json (ConvertTo-Json $was -Depth 9)) }),
    @('recovery-dog-ridden','the same state again as the Horse lies','*secondMount in units of lying is of frame*',{ param($r) $was = @((Row $r 'blow-second').before | Where-Object { $_.unit -ceq 'secondMount' })[0]; $row = Row $r 'lying'; $row.result.units = @($row.result.units | ForEach-Object { if ($_.unit -ceq 'secondMount') { ConvertFrom-Json (ConvertTo-Json $was -Depth 9) } else { $_ } }) }),
    @('recovery-dog-ridden','a Horse that lies in another frame with its old hit points','*secondMount in units of lying is Dead with -195*',{ param($r) foreach ($one in (Row $r 'lying').result.units) { if ($one.unit -ceq 'secondMount') { $one.hp = -195 } } }))
# The fatal step over in the very frame of the death: a dead closing state is right, a living one is not.
$soon = { param($r, $step) $row = Row $r $step; $f = $row.result.left.PSObject.Properties.Value[0].frame; $row.done.f = $f; foreach ($one in $row.after) { $one.f = $f } }
$alive = { param($r, $step, $unit) foreach ($one in (Row $r $step).after) { if ($one.unit -ceq $unit) { $one.life = 'Conscious'; $one.hp = 30 } } }
foreach ($pair in @('recovery-dog-ridden','blow-second','secondMount'), @('recovery-horse-deadsave','blow','riderMount')) {
    $why = Judge $pair[0] $records[$pair[0]] { param($r) & $soon $r $pair[1] }; Check (-not $why.Count) "a death and the end of its step in one frame are right in $($pair[0])$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
    $wrong += ,@($pair[0],'a living closing state in the frame of the death',"*$($pair[2]) in after of $($pair[1]) is Conscious*",{ param($r) & $soon $r $pair[1]; & $alive $r $pair[1] $pair[2] }.GetNewClosure()) }
# Two pairs at one time with the same number, and with numbers in no order: both right.
$numbers = { param($r) foreach ($s in 'mount','mount-second') { (Row $r $s).result.pair.generation } }
Check ((@(& $numbers (ConvertFrom-Json $records['recovery-mammoth-ridden'])) -join ',') -ceq '1,1') 'two pairs of two services have the same number, and the record of them is right'
$why = Judge 'recovery-mammoth-ridden' $records['recovery-mammoth-ridden'] { param($r) (Row $r 'mount').result.pair.generation = 9; foreach ($its in 'id-rider','id-riderMount') { foreach ($l in Looks-Of $r $its { param($w) $w -clike 'saddled*' }) { $l.generation = 9 } } }; Check (-not $why.Count) "a second pair of a lower number is right$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
# The pair that a death ended stands again: in one kind of moment alone, on both or on one of the two.
foreach ($name in 'recovery-mammoth-ridden','recovery-dog-ridden','recovery-horse-wellsave','recovery-horse','recovery-ridingdog','recovery-turns') { foreach ($moment in @('as the blow ends','blow.left*'), @('before the rest','lying*'), @('as the camp begins','camp.before*'), @('in the evening','camp.evening*'), @('in the rest''s calls','row * camp recover*'), @('in the night','row * camp night*'), @('after the healing','row * camp rest*')) {
    if ($name -clike '*-wellsave' -and $moment[1] -clike 'lying*') { continue }; $like = $moment[1]; $who = $(if ($moment[1] -clike '*night*') { ,'riderMount' } elseif ($moment[1] -clike '*rest*') { ,'rider' } else { 'rider','riderMount' })
    $wrong += ,@($name,"the old pair stands $($moment[0])",'*is*in the pair*',{ param($r) & $old $r $who { param($w) $w -clike $like } }.GetNewClosure()) } }
foreach ($case in $wrong) { $why = Judge $case[0] $records[$case[0]] $case[3]; $hit = @($why | Where-Object { $_ -clike $case[2] }).Count; Check $hit "refused: $($case[0]): $($case[1])$(if (-not $hit) { ' - said: ' + ($why -join ' || ') })" }
$run = Get-KmcRecoveryColdRun (New-LoadRequest 'recovery-horse-newsave') (ConvertFrom-Json $loads['recovery-horse-newsave']); $was = (Row $run 'up').result.pair.generation
foreach ($name in 'rider','riderMount') { foreach ($l in Looks-Of $run "id-$name" { param($w) $w -clike 'dies*' -or $w -clike 'lying*' -or $w -clike 'camp-again.before*' }) { $l.generation = $was } }
$why = Reason { Assert-RecoveryWhole $run }; Check ($why -clike '*is in the pair*off had ended its last one*') "refused: the load of recovery-horse-newsave: the pair left by the player's Dismount stands through the next death$(if ($why -cnotlike '*off had ended*') { " - said: $why" })"
# The second death of a loading run, slow: the game says it, and it is confirmed, four frames after the blow; the peace comes before that or after it.
$slow = { param($b, $peace) $d = Row $b 'dies'; foreach ($one in $b.life.rows) { if ($one.step -ceq 'dies') { $one.f = $d.f + 4 } }; foreach ($l in @($d.result.killed) + @($d.result.left.PSObject.Properties.Value)) { $l.frame = $d.f + 4 }; foreach ($l in $d.result.hurt.PSObject.Properties.Value) { $l.frame = $d.f }; $d.result.peace = $d.f + $peace }
foreach ($name in 'recovery-horse-deadsave','recovery-ridingdog-deadsave') {
    $why = Loaded $name { param($b) & $slow $b 8 }; Check (-not $why) "${name}: a slow death before the peace is right$(if ($why) { " - said: $why" })"
    $why = Loaded $name { param($b) & $slow $b 2 }; Check ($why -clike '*was over before the companion was dead for good*') "refused: ${name}: peace before the death$(if ($why -cnotlike '*was over before*') { " - said: $why" })"
    $why = Loaded $name { param($b) (Row $b 'still').result.life.riderMount.experience = 15000 }; Check ($why -clike '*The pair in still (life): *with 15000 experience*') "refused: ${name}: a companion of another experience seconds after the load$(if ($why -cnotlike '*The pair in still*') { " - said: $why" })"
    foreach ($bad in @(@('a rank of five seconds after the load','*The pair in still (life): *rank 5*',{ param($b) $l = (Row $b 'still').result.life.rider; $l.features = @($l.features | ForEach-Object { $_ -creplace '^(1670990255e4fe948a863bafd5dbda5d):3$', '$1:5' }) }),
        @('another giver of the rank at the end','*The end does not say where the rank comes from*',{ param($b) (Row $b 'end').result.rank.givers[0].levels = @(20) }),
        @('no word of what is left at the very end','*The end of the run does not have both in view*',{ param($b) $b.final.state.PSObject.Properties.Remove('residue') }),
        @('a view gone at the very end','*The end of the run does not have both in view*',{ param($b) $b.final.state.residue = [pscustomobject]@{ views = $false } }),
        @('a prepared pair still held at the very end','*still owes the last pair a cleanup*',{ param($b) $b.final.state.residue.held = $true }),
        @('a companion out of the game''s state at the very end','*has the mount with inState False*',{ param($b) $b.final.state.mount.inState = $false }),
        @('a feature of rank five at the very end','*The companion''s feature in The end of the run*rank 5*',{ param($b) $b.final.state.granted.rank = 5 }),
        @('no feature at the very end','*The end of the run does not show the one feature*',{ param($b) $b.final.state.granted = $null }),
        @('a second death by nobody','*The hostile of the second death is nobody*',{ param($b) $d = (Row $b 'dies').result; $d.foe.id = $null; $d.deal.by = $null }),
        @('a second death by the companion itself','*is one of the party (id-riderMount)*',{ param($b) $d = (Row $b 'dies').result; $d.foe.id = 'id-riderMount'; $d.deal.by = 'id-riderMount' }),
        @('a second death by its owner','*is one of the party (id-rider)*',{ param($b) $d = (Row $b 'dies').result; $d.foe.id = 'id-rider'; $d.deal.by = 'id-rider' }),
        @('a second death by another animal of the party','*is one of the party (id-ownerMount)*',{ param($b) $d = (Row $b 'dies').result; $d.foe.id = 'id-ownerMount'; $d.deal.by = 'id-ownerMount' }),
        @('a second death by another member of the party','*is one of the party (id-main)*',{ param($b) $d = (Row $b 'dies').result; $d.foe.id = 'id-main'; $d.deal.by = 'id-main' }))) {
        $why = Loaded $name $bad[2]; Check ($why -clike $bad[1]) "refused: ${name}: $($bad[0])$(if ($why -cnotlike $bad[1]) { " - said: $why" })" }
    $why = Loaded $name { param($b) $b.final.state.residue.held = $false }; Check (-not $why) "${name}: a last pair that holds nothing is right$(if ($why) { " - said: $why" })"
    foreach ($bad in @(@('a dead companion at the very end','*The end of the run has the mount with hp -200*',{ param($b) $m = $b.final.state.mount; $m.hp = -200; $m.conscious = $false; $m.dead = $true }), @('another companion at the very end','*The end of the run has the mount with id id-else*',{ param($b) $b.final.state.mount.id = 'id-else' }),
        @('the second ride still standing at the very end','*The end of the run still has a mounted pair*',{ param($b) $p = (Row $b 'up-again').result.pair; $s = $b.final.state; $s.activePair = $true; $s.mounted = $true; $s.pairState = 'Mounted'; $s.pairId = $p.id; $s.pairGeneration = $p.generation }), @('a cleanup still owed at the very end','*still has something of a ride*',{ param($b) $b.final.state.residue.owned = 1 }), @('no word of the end','*does not show the pair*',{ param($b) $b.PSObject.Properties.Remove('final') }))) {
        $why = Loaded $name $bad[2]; Check ($why -clike $bad[1]) "refused: ${name}: $($bad[0])$(if ($why -cnotlike $bad[1]) { " - said: $why" })" } }
# A step that was over before its own death, and one that confirmed it too early.
foreach ($pair in @('recovery-dog-ridden','blow-second','secondMount'), @('recovery-horse-deadsave','blow','riderMount')) { foreach ($bad in @(
    @('a step over before its blow','*the step lasted from*',{ param($r) $row = Row $r $pair[1]; $hit = @($r.events | Where-Object { $_.step -ceq $pair[1] -and $_.k -ceq 'deal' -and $_.to -ceq $pair[2] })[0].f; $row.f = $hit - 2; foreach ($one in $row.before) { $one.f = $hit - 2 }; $row.done.f = $hit - 1; foreach ($one in $row.after) { $one.f = $hit - 1; if ($one.unit -ceq $pair[2]) { $one.life = 'Conscious'; $one.hp = 30 } } }),
    @('an end of the step from before the confirmation','*was over before it was confirmed*',{ param($r) $l = (Row $r $pair[1]).result; $l.killed.frame = $l.killed.frame + 1 }),
    @('a death confirmed before the game told it','*confirmed the death of * before it happened*',{ param($r) $l = (Row $r $pair[1]).result; $l.killed.n = 0; $l.hurt.PSObject.Properties.Value[0].frame = $l.killed.frame }))) {
    $run = ConvertFrom-Json $records[$pair[0]]; $run | Add-Member plan (Read-Plan $pair[0]); $null = . $bad[2] $run
    $why = Judge $pair[0] (ConvertTo-Json -Depth 20 -Compress ($run | Select-Object units, actors, steps, events, party, life)) $null; $hit = @($why | Where-Object { $_ -clike $bad[1] }).Count; Check $hit "refused: $($pair[0]): $($bad[0])$(if (-not $hit) { ' - said: ' + ($why -join ' || ') })" } }
$five = { param($l) $l.features = @($l.features | ForEach-Object { $_ -creplace '^(1670990255e4fe948a863bafd5dbda5d):3$', '$1:5' }) }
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
    @('recovery-horse-deadsave','a pair that nothing says was let go','*Nothing says when the pair of off was let go*',{ param($b) (Row $b 'off').result.PSObject.Properties.Remove('letGo') }),
    @('recovery-horse-deadsave','a pair let go at no stated time','*Nothing says when the pair of off-again was let go*',{ param($b) (Row $b 'off-again').result.letGo.PSObject.Properties.Remove('seconds') }),
    @('recovery-horse-deadsave','a pair that the mod kept for more than a second','*The pair of off-again was not let go at once: 1 left, 3 frames, 1.5 s*',{ param($b) $g = (Row $b 'off-again').result.letGo; $g.frames = 3; $g.free = $g.off + 3; $g.seconds = 1.5 }),
    @('recovery-horse-deadsave','a pair kept for 1.5 s while the controls still settled','*The pair of off-again was not let go at once: 1 left, 2 frames, 1.5 s*',{ param($b) $g = (Row $b 'off-again').result.letGo; $g.frames = 2; $g.free = $g.off + 2; $g.settled = $g.off + 3; $g.seconds = 1.5 }),
    @('recovery-horse-deadsave','a pair kept for more frames than its step has','*The times of off-again contradict each other*',{ param($b) $g = (Row $b 'off-again').result.letGo; $g.frames = 90; $g.free = $g.off + 90 }),
    @('recovery-horse-deadsave','a count of frames that its two moments do not have','*The times of off-again contradict each other*',{ param($b) (Row $b 'off-again').result.letGo.frames = 90 }),
    @('recovery-horse-deadsave','a pair first looked at before its dismount began','*The times of off contradict each other*',{ param($b) $g = (Row $b 'off').result.letGo; $g.off -= 20; $g.free -= 20 }),
    @('recovery-horse-deadsave','a dismount that settled after its step','*The times of off contradict each other*',{ param($b) (Row $b 'off').result.letGo.settled += 20 }),
    @('recovery-horse-deadsave','two pairs left after one dismount','*The pair of off-again was not let go at once: 2 left*',{ param($b) $g = (Row $b 'off-again').result.letGo; $g.owned = 2; $g.frames = 2; $g.free = $g.off + 2 }),
    @('recovery-horse-deadsave','a pair gone in no time though it was left','*The pair of off-again was not let go at once: 1 left, 0 frames*',{ param($b) $g = (Row $b 'off-again').result.letGo; $g.frames = 0; $g.free = $g.off }),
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
    @('recovery-horse-deadsave','a Horse seen alive on the journey, which the log says nothing of','*riderMount in away (after) does not lie finally dead*',{ param($b) $l = (Row $b 'away').result.after.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true }),
    @('recovery-horse-deadsave','a loaded Horse without its own mind','*loaded riderMount has ai False*',{ param($b) (Row $b 'loaded').result.life.riderMount.ai = $false }),
    @('recovery-horse-deadsave','a loaded Horse with other hit points','*loaded riderMount has hp -150*',{ param($b) foreach ($s in 'loaded','still') { (Row $b $s).result.life.riderMount.hp = -150 } }),
    @('recovery-horse-deadsave','a companion that stays behind when both are ordered','*the companion 0 m*together*',{ param($b) $f = (Row $b 'follow').result.together; $f.after[1] = $f.before[1]; $f.after[2] = 1.22 }),
    @('recovery-horse-deadsave','a companion that ends far from its owner','*stand 6.5 m apart together*',{ param($b) $f = (Row $b 'follow').result.together; $f.after[1] = @(7.0, 0.0, 0.7); $f.after[2] = 6.5 }),
    @('recovery-horse-deadsave','a companion that comes along without a move of its own','*stand 2.4 m apart together (its own orders: )*',{ param($b) (Row $b 'follow').result.together.orders = @() }),
    @('recovery-horse-deadsave','a companion that goes after its owner unordered','*the companion 5.3 m*alone*',{ param($b) $f = (Row $b 'follow').result; $f.after[1] = @(6.8, 0.0, 0.0); $f.after[2] = 2.2 }),
    @('recovery-horse-deadsave','a companion with an order of its own while its owner walks alone','*alone (its own orders: UnitMoveTo)*',{ param($b) (Row $b 'follow').result.orders = @('UnitMoveTo') }),
    @('recovery-horse-deadsave','no walk of both','*was not ordered together*',{ param($b) (Row $b 'follow').result.PSObject.Properties.Remove('together') }),
    @('recovery-horse-deadsave','a walk of both that begins somewhere else','*do not belong together*',{ param($b) $f = (Row $b 'follow').result.together; $f.before[1] = @(3.0, 0.0, 0.0); $f.before[2] = 6.0 }),
    @('recovery-horse-deadsave','an owner whose place at the end is not known','*together does not say where both stood*',{ param($b) (Row $b 'follow').result.together.after[0] = @($null, $null, $null) }),
    @('recovery-horse-deadsave','a companion with no place at the start','*alone does not say where both stood*',{ param($b) (Row $b 'follow').result.before[1] = $null }),
    @('recovery-horse-deadsave','a place of two numbers','*alone does not say where both stood*',{ param($b) (Row $b 'follow').result.after[0] = @(9.0, 0.0) }),
    @('recovery-horse-deadsave','a distance that is a text','*together says that they stood*',{ param($b) (Row $b 'follow').result.together.after[2] = '2.4' }),
    @('recovery-horse-deadsave','a companion far away with the distance of one that is near','*together says that they stood 2.4 m apart, and their places are 23.05 m apart*',{ param($b) (Row $b 'follow').result.together.after[1] = @(22.0, 0.0, 9.0) }),
    @('recovery-horse-deadsave','a stale distance where the second walk begins','*together says that they stood 7.5 m apart, and their places are 6 m apart*',{ param($b) (Row $b 'follow').result.together.before[1] = @(3.0, 0.0, 0.0) }),
    @('recovery-horse-deadsave','a companion of another portrait after its last ride','*riderMount at the end changed its portrait*',{ param($b) (Row $b 'end').result.life.riderMount.portrait = 'x' }),
    @('recovery-horse-deadsave','the other companion of another portrait at the end','*ownerMount at the end changed its portrait*',{ param($b) (Row $b 'end').result.life.ownerMount.portrait = 'x' }),
    @('recovery-horse-deadsave','a load of whose failures nothing is known','*recorded a failed or unfinished load*',{ param($b) $b.restoration.nativeLoadFailures = $null }),
    @('recovery-horse-deadsave','an owner sent nowhere that is known','*alone does not say where it was to go*',{ param($b) (Row $b 'follow').result.goal = $null }),
    @('recovery-horse-deadsave','a walk of both without a place to go to','*together does not say where it was to go*',{ param($b) (Row $b 'follow').result.together.PSObject.Properties.Remove('goal') }),
    @('recovery-horse-deadsave','a place to go to with an unknown number','*together does not say where it was to go*',{ param($b) (Row $b 'follow').result.together.goal = @(0.5, 0.0, $null) }),
    @('recovery-horse-deadsave','a place to go to that is a text','*together does not say where it was to go*',{ param($b) (Row $b 'follow').result.together.goal = @('0.5', 0.0, 1.5) }),
    @('recovery-horse-deadsave','two who go away from the click together','*The walk together was to a place 8.6 m from the owner; the owner ended 17.6 m from it and the companion 16.2 m*',{ param($b) $f = (Row $b 'follow').result.together; $f.after = @(@(18.0, 0.0, 0.0), @(16.6, 0.0, 0.0), 1.4) }),
    @('recovery-horse-deadsave','a companion that ends beside its owner and not where the formation has it','*the owner ended 0.8 m from it and the companion 5.1 m*',{ param($b) $f = (Row $b 'follow').result.together; $f.after[1] = @(-4.5, 0.0, 0.7); $f.after[2] = 5.0 }),
    @('recovery-horse-deadsave','an owner alone who stops short of the click','*The walk alone was to a place 9 m from the owner; the owner ended 1.5 m from it*',{ param($b) $f = (Row $b 'follow').result; $f.after[0] = @(7.5, 0.0, 0.0); $f.after[2] = 6.0 }),
    @('recovery-horse-deadsave','an owner sent to where he already stood','*The walk together was to a place 0.5 m from the owner*',{ param($b) (Row $b 'follow').result.together.goal = @(9.0, 0.0, 0.5) }),
    @('recovery-horse-deadsave','a walk of both that only the owner was ordered to','*together was not ordered to rider,riderMount*',{ param($b) (Row $b 'follow').result.together.selected = @('rider') }),
    @('recovery-horse-deadsave','a companion that was ordered along with the first walk','*alone was not ordered to rider*',{ param($b) (Row $b 'follow').result.selected = @('rider','riderMount') }),
    @('recovery-horse-deadsave','a companion whose own mind was off','*it goes with its owner: *alone*',{ param($b) (Row $b 'follow').result.ai = $false }),
    @('recovery-horse-deadsave','a second death out of a fight','*not in a fight with a hostile*',{ param($b) (Row $b 'dies').result.fight[2] = $false }),
    @('recovery-horse-deadsave','a second death by its owner''s hand','*not the hostile''s own damage*',{ param($b) (Row $b 'dies').result.deal.by = 'id-rider' }),
    @('recovery-horse-deadsave','a second death by less than its hit points','*not the hostile''s own damage*',{ param($b) $d = (Row $b 'dies').result.deal; $d.damage = 20; $d.left = 10 }),
    @('recovery-horse-deadsave','a second death after damage that left it with nothing','*from 30 to 0 hit points: with a constitution of 14 it did not kill it*',{ param($b) $d = (Row $b 'dies').result.deal; $d.damage = 30; $d.left = 0 }),
    @('recovery-horse-deadsave','a second death after damage that only felled it','*from 30 to -1 hit points*did not kill it*',{ param($b) $d = (Row $b 'dies').result.deal; $d.damage = 31; $d.left = -1 }),
    @('recovery-horse-deadsave','a second death one hit point above the threshold','*from 30 to -13 hit points*did not kill it*',{ param($b) $d = (Row $b 'dies').result.deal; $d.damage = 43; $d.left = -13 }),
    @('recovery-horse-deadsave','a second death of later damage','*lies with -200 hit points, the hostile''s damage left -30*',{ param($b) $r = (Row $b 'dies').result; $r.deal.damage = 60; $r.deal.left = -30; $r.hurt.riderMount.hp = -30 }),
    @('recovery-horse-deadsave','a second death of a Horse wounded in between','*it did not kill it*',{ param($b) (Row $b 'dies').result.ready.riderMount.hp = 12 }),
    @('recovery-horse-deadsave','a wound that the first look after the blow does not show','*left -200 hit points, and the look after it finds 30*',{ param($b) (Row $b 'dies').result.hurt.riderMount.hp = 30 }),
    @('recovery-horse-deadsave','another animal in the first look after the blow','*The wound in dies does not show riderMount beside its owner*',{ param($b) (Row $b 'dies').result.hurt.riderMount.id = 'id-ownerMount' }),
    @('recovery-horse-deadsave','a companion already down before the blow','*it did not kill it*',{ param($b) (Row $b 'dies').result.ready.riderMount.conscious = $false }),
    @('recovery-horse-deadsave','a loaded rider without the rank feature','*The loaded pair: owner level 3, rank , companion*',{ param($b) $l = (Row $b 'loaded').result.life.rider; $l.features = @($l.features | Where-Object { $_ -cnotlike '1670990255*' }) }),
    @('recovery-horse-deadsave','a walk that kept the selection','*selection was not returned*',{ param($b) (Row $b 'follow').result.reselected = $false }),
    @('recovery-horse-deadsave','a pair that was held after the fight','*own mind again*',{ param($b) (Row $b 'dies').result.mindsReturned = $false }),
    @('recovery-horse-deadsave','a loaded rank of another source','*The load does not say where the rank comes from*',{ param($b) (Row $b 'loaded').result.rank.source = 'c' * 32 }),
    @('recovery-horse-deadsave','a loaded rank of another companion feature','*The load has another companion feature*',{ param($b) (Row $b 'loaded').result.rank.grants = @('c' * 32) }),
    @('recovery-horse-deadsave','a loaded rank that comes at level 20 alone','*The load does not say where the rank comes from: its givers*',{ param($b) (Row $b 'loaded').result.rank.givers[0].levels = @(20) }),
    @('recovery-horse-deadsave','a loaded rider of other experience than the writer''s','*The load changed the rank''s experience: 5000 became 6000*',{ param($b) (Row $b 'loaded').result.rank.experience = 6000 }),
    @('recovery-horse-newsave','a rider of rank 5 seconds after the load alone','*The pair in still (life): owner level 3, rank 5*',{ param($b) & $five (Row $b 'still').result.life.rider }),
    @('recovery-horse-newsave','15,000 experience seconds after the load alone','*The pair in still (life): *with 15000 experience*',{ param($b) (Row $b 'still').result.life.riderMount.experience = 15000 }),
    @('recovery-horse-redeadsave','a rider of rank 5 seconds after the load alone','*The pair in still (life): owner level 3, rank 5*',{ param($b) & $five (Row $b 'still').result.life.rider }),
    @('recovery-horse-redeadsave','15,000 experience seconds after the load alone','*The pair in still (life): *with 15000 experience*',{ param($b) (Row $b 'still').result.life.riderMount.experience = 15000 }),
    @('recovery-horse-rewellsave','a rider of rank 5 seconds after the load alone','*The pair in still (life): owner level 3, rank 5*',{ param($b) & $five (Row $b 'still').result.life.rider }),
    @('recovery-horse-rewellsave','15,000 experience seconds after the load alone','*The pair in still (life): *with 15000 experience*',{ param($b) (Row $b 'still').result.life.riderMount.experience = 15000 }),
    @('recovery-horse-deadsave','15,000 experience in the evening of the first rest alone','*The pair in camp (evening): *with 15000 experience*',{ param($b) (Row $b 'camp').result.evening.riderMount.experience = 15000 }),
    @('recovery-ridingdog-wellsave','a rider of rank 5 while the companion lies dead again','*The pair in lying (life): owner level 3, rank 5*',{ param($b) & $five (Row $b 'lying').result.life.rider }),
    @('recovery-horse-newsave','a new Horse whose experience drifts by the end of the load','*The pair at the end: *with 15000 experience*',{ param($b) (Row $b 'end').result.life.riderMount.experience = 15000 }),
    @('recovery-horse-deadsave','a second death whose fight never ended','*was not over*',{ param($b) (Row $b 'dies').result.peace = $null }),
    @('recovery-horse-deadsave','a loaded Horse of another rank','*The load: owner level 3, rank 5*',{ param($b) (Row $b 'loaded').result.rank.rank = 5 }),
    @('recovery-horse-newsave','a saved new Horse with 15,000 experience at the end','*The end: *with 15000 of 9000*',{ param($b) (Row $b 'end').result.rank.petExperience = 15000 }))) {
    $why = Loaded $case[0] $case[3]; Check ($why -clike $case[2]) "refused: $($case[1])$(if ($why -cnotlike $case[2]) { " - said: $why" })"
}
# A hostile's fight in a whole record: the creature it was set down as, and each blow with every row that the game's own rules leave of it (the shape of a real
# one: order, weapon, die, roll, damage, attack, act, landing, death, end).
function Add-Fight($Rec, $Plan) {
    $all = New-Object 'System.Collections.Generic.List[object]'; $script:rule = 100; $forced = New-Object 'System.Collections.Generic.List[object]'
    # One declared die: thrown here, and said to be forced by the row that took it.
    function Throw-Forced([string]$Step, [int]$Frame, [string]$By, [string]$Roll, [int]$Rule, [int]$Value) { Say $Step $Frame 'die' @{ rule = $Rule; roll = $Roll; by = $By; rolls = 1; die = 20; value = $Value; forced = $forced.Count + 1 }; $forced.Add([ordered]@{ number = $forced.Count + 1; step = $Step; unit = $By; roll = $Roll; die = '1d20'; values = @($Value); used = @($all.Count) }) }
    function Say([string]$Step, [int]$Frame, [string]$Kind, $With) { $row = [ordered]@{ n = $all.Count + 1; f = $Frame; t = 1.0; step = $Step; k = $Kind }; foreach ($key in $With.Keys) { $row[$key] = $With[$key] }; $all.Add([pscustomobject]$row) }
    function Hurt([string]$Step, [int]$Frame, [string]$By, [string]$To, [int]$Die, [int]$Value, [int]$Bonus, [bool]$Weapon, [int]$Parent, [int]$Roll, [int]$Attack, [int]$Left) {
        $calc = $script:rule++; $deal = $script:rule++; $sum = $Value + $Bonus
        Say $Step $Frame 'die' @{ rule = $calc; roll = 'damage'; by = $By; rolls = 1; die = $Die; value = $Value }
        Say $Step $Frame 'calc' @{ id = $calc; parent = $deal; by = $By; to = $To; deal = $deal; chunks = @([pscustomobject]@{ dice = "1d$Die"; bonus = $Bonus; bonusTarget = 0; critical = $null; kept = $null; weapon = $Weapon; precision = $false; type = 'Physical'; alignment = '0'; ignores = $false; maximized = $false; factors = @(1.0, 1.0, 1.0, 1.0); preRolled = $null; rolled = $sum; before = $sum; reduction = 0; immune = $false; after = $sum }) }
        Say $Step $Frame 'deal' @{ id = $deal; parent = $Parent; by = $By; to = $To; roll = $Roll; attack = $Attack; calc = $calc; fake = $false; withoutReduction = $sum; beforeDifficulty = $sum; damage = $sum; hp = $Left; source = $(if ($Weapon) { 'RuleAttackWithWeapon' } else { 'RuleDealDamage' }) }
        return $deal
    }
    foreach ($row in $Rec.steps) {
        $want = @($Plan.steps | Where-Object { $_.id -ceq $row.id })[0]; $own = @($Rec.events | Where-Object { $_.step -ceq $row.id }); $row | Add-Member events $all.Count
        if ($row.do -ceq 'spawn') {
            $as = [string]$want.as; $kind = $Plan.targets.([string]$want.target); $at = "Mammoth:$($kind.blueprint)"; $Rec.units | Add-Member $as ([pscustomobject]@{ id = (Get-Guid $as); blueprint = $at })
            $row.result | Add-Member injected ([pscustomobject]@{ hp = $kind.hp; stats = $kind.stats; facts = $null; fit = $kind.fit }) -Force
            # From then on a look at everybody has a line for it too: gone from the world, once it was taken away.
            $past = $false; foreach ($next in $Rec.steps) { if ([string]$next.id -ceq [string]$row.id) { $past = $true; continue }; if (-not $past -or [string]$next.do -cnotin 'camp','travel','save') { continue }
                foreach ($map in 'before','evening','after','later','lives') { $looks = $(if ($next.result.PSObject.Properties[$map]) { $next.result.$map }); if ($looks -isnot [pscustomobject] -or -not $looks.PSObject.Properties['main']) { continue }; $looks | Add-Member $as ([pscustomobject]@{ missing = $true; n = $looks.main.n; frame = $looks.main.frame; id = (Get-Guid $as); last = $null }) } }
            $row.result | Add-Member target ([pscustomobject]@{ name = $as; id = (Get-Guid $as); blueprint = $at; group = 'KMC.RuntimeHostile.x'; hostile = $true; noLoot = $true; noXp = $true; at = @(0.0, 0.0, 5.0); size = 'Medium'; undead = $false; canProne = $true; stats = [pscustomobject]@{ AC = 10; HitPoints = $kind.hp; BaseAttackBonus = 0 }; features = @() })
        }
        if ($row.do -ceq 'remove') { $row.result | Add-Member removed $true -Force }
        if ($row.do -ceq 'cast') {
            $order = $script:rule++; $issued = $all.Count; $command = @{ unit = [string]$want.actor; command = $order; type = 'UnitUseAbility'; action = 'Standard'; to = $null; ability = "Called:$($want.ability)"; free = $false }
            foreach ($phase in 'start','act','end') { Say ([string]$row.id) ($row.f + 1) 'command' ($command + @{ phase = $phase; result = $(if ($phase -ceq 'start') { 'None' } else { 'Success' }) }) }
            foreach ($pair in @(@('command', $order), @('issued', $issued), @('order', $order), @('acted', $true))) { $row.result | Add-Member $pair[0] $pair[1] -Force }
        }
        if ($row.do -cne 'attack') { foreach ($one in $own) { $one.n = $all.Count + 1; $all.Add($one) } }
        else {
            $s = [string]$row.id; $f = $row.f; $by = [string]$want.actor; $to = [string]$want.target; $man = $to -creplace 'Mount$', ''; $sat = ($own | Where-Object { $_.k -ceq 'roll' } | Select-Object -First 1).around; $issued = $all.Count; $order = $script:rule++; $swing = $script:rule++; $roll = $script:rule++; $gun = $script:rule++
            $command = @{ unit = $by; command = $order; type = 'UnitAttack'; action = 'Standard'; to = $to; ability = $null; free = $false }; $gore = 'GoreTwoHanded1d8:5d7d23f5e35254d4bb087f7476163509'
            Say $s $f 'command' ($command + @{ phase = 'start'; result = 'None' })
            Say $s $f 'weapon' @{ id = $gun; parent = $swing; by = $by; to = $null; attack = $swing; weapon = $gore; twoHanded = $false; nativeEdge = 20; edge = 20; edgeBonus = 0; doubleEdge = $false; multiplier = 2; statBonus = 222; additional = 0; modifiers = @(); damage = @(,@('1d8', 222, 'Physical')) }
            Throw-Forced $s $f $by 'attack' $roll 15
            if ($sat) { Say $s $f 'defense' @{ unit = $man; mount = $to; by = $by; roll = $roll; refusal = 'NoFeat'; attempted = $false; negated = $false } }
            Say $s $f 'roll' @{ id = $roll; parent = $swing; by = $by; to = $to; d20 = 15; result = 'Hit'; hit = $true; confirmed = $false; threat = $false; confirmRoll = 0; attack = $swing; charge = $false; bonus = 142; sources = @(); modifiers = @([pscustomobject]@{ v = 60; d = 'UntypedStackable'; s = $null }); calculation = [pscustomobject]@{ innerResult = 142; result = 142; concealment = 0; flanking = 0; shootIntoCombat = 0; bab = 0; playerFaction = $false; trueDeath = $true }; ac = 19; acSources = @(); acModifiers = @(); around = $sat; flatFooted = $false; nativeEdge = 20; edge = 20; edgeBonus = 0; doubleEdge = $false; multiplier = 2; prepared = @(,@('1d8', 222, 'Physical')); sneakDice = 0; confirmBonus = 0; autoConfirm = $false; confirmAC = 0; immuneCritical = $false; fortification = @(0, 0); sneak = $false; auto = $null }
            $deal = Hurt $s $f $by $to 8 8 222 $true $swing $roll $swing (-200)
            Say $s $f 'attack' @{ id = $swing; parent = 0; by = $by; to = $to; weapon = $gore; category = 'Gore'; roll = $roll; deal = $deal; charge = $false; opportunity = $false; full = $false; first = $true; number = 0; count = 1; down = $false; order = $order; qualifies = $false; standing = [pscustomobject]@{ $by = @(0.0, 5.0, 0.0, 0.0, 0.0, 1) }; threats = @(); waiting = @(); foes = @() }
            Say $s $f 'command' ($command + @{ phase = 'act'; result = 'Success'; paid = @(6.0, 0.0, 0.0) })
            $land = $own | Where-Object { $_.k -ceq 'skill' } | Select-Object -First 1
            if ($land) { $die = [int]@($want.dice | Where-Object { $_.roll -ceq 'skill' })[0].values[0]; $rule = $script:rule++; Throw-Forced $s $f $man 'skill' $rule $die; Say $s $f 'skill' @{ id = $rule; parent = 0; by = $man; to = $null; d20 = $die; total = $die; passed = [bool]$land.passed; stat = 'SkillMobility'; dc = 15; value = 0; modifiers = @(); source = 'RuleSkillCheck' }
                if (-not $land.passed) { $null = Hurt $s $f $man $man 6 3 0 $false 0 0 0 27 } }
            Say $s $f 'life' @{ unit = $to; state = 'Dead'; hp = -200 }; Say $s ($f + 1) 'command' ($command + @{ phase = 'end'; result = 'Success' })
            foreach ($pair in @(@('command', $order), @('issued', $issued), @('order', $order), @('result', 'Success'), @('orderStopped', $true), @('attacks', 1), @('acted', $true))) { $row.result | Add-Member $pair[0] $pair[1] -Force }
        }
        $row | Add-Member t 1.0; $row.done = [pscustomobject]@{ events = $all.Count; f = $row.done.f; t = 1.0 }
        if ($row.do -cin $script:KmcPlanInjected -and $row.do -cne 'spawn') { $row.result | Add-Member injected $true -Force }
    }
    $Rec.events = $all.ToArray()
    return ,$forced.ToArray()
}
# ---- the whole record of a plan run through the reader of every plan run (Assert-KmcCavalierPlanEvidence): made from the same records
$guids = @{}
function Get-Guid([string]$Name) { if (-not $guids[$Name]) { $guids[$Name] = ('{0:x8}-3333-4333-8333-333333333333' -f ($guids.Count + 1)) }; return $guids[$Name] }
function New-Whole([string]$Name, [string]$RunId) {
    # The Horse that a plan over a save begins with is the one of that save, and the one it ends with is new.
    $from = Get-KmcRecoveryInput $RunId; $text = $records[$Name]; if ($from) { $text = $text.Replace('"id-riderMount"', '"id-riderMount-new"').Replace('"id-riderMount-first"', '"id-riderMount"') }
    $rec = ConvertFrom-Json -InputObject ([regex]::Replace($text, '"id-([A-Za-z-]+)"', { param($m) '"' + (Get-Guid $m.Groups[1].Value) + '"' })); $plan = Read-Plan $Name; $pick = Get-KmcCavalierPlanSelection $RunId
    $forced = Add-Fight $rec $plan
    # Each ride is one order up and one down; a pair that a death ends has none down.
    $orders = 2 * @($plan.steps | Where-Object { $_.do -ceq 'mount' }).Count - @($plan.steps | Where-Object { Get-KmcPlanField $_ 'unseats' }).Count
    $foundation = $(if ($from) { @($from,('d' * 64)) } elseif (Test-KmcPlanFoundation $RunId 'cav08-minimal-horse-02' '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a') { @('cav08-minimal-horse-02','4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a') } else { @('cav02-foundation-horse-01','eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba') })
    $actors = [ordered]@{}; foreach ($who in @($plan.actors.PSObject.Properties.Name)) { $want = $plan.actors.$who; $actors[$who] = [ordered]@{ levels = @($(if (-not $from) { 1..$want.level })); sheet = [ordered]@{ level = $want.level; cavalier = $want.level; orders = @($want.order); archetypes = @() }; ranks = @($rec.actors.$who.ranks) }; if ($from) { $actors[$who].saved = $true }; $actors[$who].granted = $rec.actors.$who.granted }
    $control = [ordered]@{ id = $rec.units.main.id; hasPet = $false; cavalierLevel = 0 }; $source = [ordered]@{ fileName = (Get-KmcPlanInputLeaf $RunId); internalName = $(if ($from) { Get-KmcPlanSaveName $from } else { 'KMC_CAV' }); gameId = 'game'; gameName = 'x'; area = 'c' * 32; length = 10; sha256 = $foundation[1] }
    $input1 = [ordered]@{ producerRunId = $foundation[0]; manual = $source; mainId = $rec.units.main.id; ownerId = $rec.units.owner.id; petId = $rec.units.ownerMount.id }
    $played = [ordered]@{ identity = [ordered]@{ name = $pick['name']; sha256 = $pick['sha256']; manifestSha256 = $pick['manifestSha256']; version = 1; steps = @($plan.steps).Count }; steps = $rec.steps; events = @($rec.events); forced = $forced; errors = @(); units = $rec.units; actors = $actors; life = $rec.life
        publication = [ordered]@{ withdrawnExact = $true; autoLevelRestored = $true }; diceReleased = $true; recovery = [ordered]@{ policy = [ordered]@{ restored = $true }; released = $true }
        finish = [ordered]@{ peace = $true; selection = $true; mounted = 0; marks = 0; drained = @(0,0,0,0); unusedDice = 0; mode = [ordered]@{ modeRestored = $true; autoEndRestored = $true; turnBased = $false }; controls = [ordered]@{ shells = $orders; bindings = $orders; requests = $orders; accepted = $orders; rejected = 0 } } }
    $manual = Get-KmcPlanField (Get-KmcPlanField (Get-KmcPlanField $rec.steps[-1] 'result') 'saved') 'manual'
    $fixture = [ordered]@{ runId = $RunId; candidate = 'e' * 40; dll = 'f' * 64; sourceRun = $foundation[0]; sourceSha256 = $foundation[1]; rider = $input1.ownerId; horse = $input1.petId; control = $input1.mainId; stage = 13; levels = @(); controlIdentityBefore = $control; controlIdentityAfter = $control; plan = $played
        cleanup = [ordered]@{ targetRemoved = $true; groupRemoved = $true; factionRemoved = $true; memoryRemoved = $true; brainReleased = $true; sleeplessReleased = $true; aiRestored = $true; pairAiRestored = $true; pauseRestored = $true; errors = @() } }
    if ($manual) { $fixture.checkpoint = [ordered]@{ manual = $manual; callbacks = 1; loads = 1; writes = 1; inputSha256 = $foundation[1]; inCombat = $false } }
    return ConvertFrom-Json (ConvertTo-Json -Depth 40 -Compress ([ordered]@{ request = [ordered]@{ runId = $RunId; scenario = 'cavalier-plan'; commit = 'e' * 40; dllSha256 = 'f' * 64; transactionToken = '7' * 64; cavalierCold = $input1; cavalierPlan = $pick }
        game = [ordered]@{ runId = $RunId; scenario = 'cavalier-plan'; commit = 'e' * 40; dllSha256 = 'f' * 64; transactionToken = '7' * 64; status = 'PASS'; saveRequestCount = 1; loadRequestCount = 1; registeredRelationshipShellCount = $orders; relationshipProcessBindingCount = $orders; nativeCastRequestCount = $orders; dispatchAcceptedCount = $orders; dispatchRejectedCount = 0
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

# The run whose owners let their dead companions go and whose spell calls up a creature, whole: the names it may bind, and who still holds mounted controls.
function Former([scriptblock]$Edit) {
    $x = New-Whole 'recovery-former-summon' 'cav08-plan-recovery-former-summon-01'; $h = $x.game.cavalierIsolatedCold; $h | Add-Member owner ([pscustomobject]@{ id = $h.combatFixture.rider })
    if ($Edit) { $null = & $Edit $h.combatFixture.plan }
    $script:owners = $null; $no = Reason { $script:owners = @(Get-KmcPlanControlOwners $x.request $h) }
    return [pscustomobject]@{ why = [string](Reason { Assert-KmcCavalierPlanEvidence $x.request $h -Game $x.game }); refused = [string]$no; owners = (@($script:owners) -join ',') }
}
$x = Former $null
Check (-not $x.why) "the whole run with the former companions and the summoned creature is accepted$(if ($x.why) { " - said: $($x.why)" })"
Check (-not $x.refused -and $x.owners -ceq (Get-Guid 'owner')) "and only the owner of the earlier save still holds mounted controls$(if ($x.refused) { " - said: $($x.refused)" })"
foreach ($case in @(
    @('a creature under a name no step gives','*units: The named units are not the plan*',{ param($p) $p.units | Add-Member 's-more' ([pscustomobject]@{ id = (Get-Guid 'more'); blueprint = 'creature' }) }),
    @('no summoned creature','*units: The named units are not the plan*',{ param($p) $p.units.PSObject.Properties.Remove('s-called') }),
    @('a summoned creature that is one of the companions','*units: The units are not distinct*',{ param($p) $p.units.'s-called'.id = $p.units.riderMount.id }))) {
    $x = Former $case[2]; Check ($x.why -clike $case[1]) "the whole run is refused: $($case[0])$(if ($x.why -cnotlike $case[1]) { " - said: $($x.why)" })"
}
$x = Former { param($p) (Row $p 'lose').result.released = $p.units.secondMount.id }; Check ($x.refused -clike '*let go another animal than the one of rider*') "no control owner is named when another animal was let go$(if (!$x.refused) { " - named: $($x.owners)" })"
$x = Former { param($p) (Row $p 'lose-second').result.PSObject.Properties.Remove('released') }; Check (-not $x.refused -and $x.owners -ceq ((Get-Guid 'owner'), (Get-Guid 'second') -join ',')) "an owner whose animal the record does not say was let go must still hold his controls$(if ($x.refused) { " - said: $($x.refused)" })"

# A plan that begins from another's save: whole, and against the record of that save.
function Again([string]$State, [scriptblock]$Edit) {
    $from = New-Whole "recovery-horse-${State}save" "cav08-plan-recovery-horse-${State}save-01"; $x = New-Whole "recovery-horse-re${State}save" "cav08-plan-recovery-horse-re${State}save-01"
    $run = $x.game.cavalierIsolatedCold.combatFixture.plan; if ($Edit) { $null = & $Edit $run $from.game.cavalierIsolatedCold.combatFixture.plan $x.request }
    return [pscustomobject]@{ whole = [string](Reason { Assert-KmcCavalierPlanEvidence $x.request $x.game.cavalierIsolatedCold -Game $x.game }); pair = [string](Reason { Assert-KmcRecoveryInputPair $x.request $run $from.game.cavalierIsolatedCold.combatFixture.plan }) }
}
foreach ($state in 'dead','well') { $x = Again $state $null; Check (-not $x.whole) "the whole retraining over the ${state}save is accepted$(if ($x.whole) { " - said: $($x.whole)" })"; Check (-not $x.pair) "and it begins with that save's pair$(if ($x.pair) { " - said: $($x.pair)" })" }
foreach ($case in @(
    @('dead','another Horse than the saved one','*another pair than the save holds*',{ param($p) (Row $p 'gendarme').result.mount[0] = Get-Guid 'stranger' }),
    @('dead','a dead Horse that the load brought back','*riderMount was saved with life Dead and loaded with Conscious*',{ param($p) $l = (Row $p 'loaded').result.life.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true }),
    @('well','a Horse that the load left with other hit points','*riderMount was saved with hp *',{ param($p) (Row $p 'loaded').result.life.riderMount.hp = 7 }),
    @('well','experience that the load changed','*riderMount over the load changed its experience*',{ param($p) (Row $p 'loaded').result.life.riderMount.experience = 15000 }),
    @('dead','a rank that the load changed','*The load changed the rank''s rank: 3 became 5*',{ param($p) $p.actors.rider.ranks[0].rank = 5 }),
    @('dead','another companion feature after the load','*The load changed the rank''s grants*',{ param($p) $p.actors.rider.ranks[0].grants = @('c' * 32) }),
    @('well','another giver of the rank after the load','*The load changed the rank''s givers*',{ param($p) $p.actors.rider.ranks[0].givers[0].levels = @(20) }),
    @('well','another companion feature in the save and after the load','*The loaded rider has another companion feature*',{ param($p, $f) $p.actors.rider.ranks[0].grants = @('c' * 32); $f.actors.rider.ranks[-1].grants = @('c' * 32) }),
    @('dead','a rank that changed before the retraining','*The time before the retraining changed the rank''s petExperience*',{ param($p) (Row $p 'gendarme').result.rankBefore.petExperience = 15000 }),
    @('dead','the save of another run','*did not begin from the save it is named for*',{ param($p, $f, $q) $q.cavalierCold.producerRunId = 'cav08-plan-recovery-horse-deadsave-02' }),
    @('dead','a save without a rank','*rank before the save or after its load is not recorded*',{ param($p, $f) $f.actors.rider.PSObject.Properties.Remove('ranks') }))) {
    $x = Again $case[0] $case[3]; Check ($x.pair -clike $case[2]) "refused over a save: $($case[1])$(if ($x.pair -cnotlike $case[2]) { " - said: $($x.pair)" })"
}
foreach ($case in @(@('a rider who gained levels here','*is not the one the loaded save held*',{ param($p) $p.actors.rider.levels = @(1,2,3) }), @('a rider who was hired here','*is not the one the loaded save held*',{ param($p) $p.actors.rider.PSObject.Properties.Remove('saved') }))) {
    $x = Again 'dead' $case[2]; Check ($x.whole -clike $case[1]) "the whole run over a save is refused: $($case[0])$(if ($x.whole -cnotlike $case[1]) { " - said: $($x.whole)" })"
}
$x = New-Whole 'recovery-horse' 'cav08-plan-recovery-horse-01'; $x.game.cavalierIsolatedCold.combatFixture.plan.actors.rider | Add-Member saved $true; $why = Reason { Assert-KmcCavalierPlanEvidence $x.request $x.game.cavalierIsolatedCold }; Check ($why -clike '*is one whom the loaded save held*') "and so is a run over the foundation whose rider was there before$(if ($why -cnotlike '*is one whom the loaded save held*') { " - said: $why" })"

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
        @('a companion that did not die in it','*case the companion dies by the hostile*',{ param($x) $x.game.cavalierIsolatedCold.combatFixture.plan.life.rows = @() }),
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
