# Cavalier Sprint 03 combined party and persistence readers (offline; dot-sourced by CavalierCombatFixture.ps1).
# cavalier-party-save: the combat fixture over the read-only foundation hires S5 (Cavalier 5: Banner) and S20 (Cavalier 20: Greater
# Banner; its level-1 Tactician pick is S5's, so it permanently owns the shared feat), places the party within both Banners and both
# 30-foot shares, spawns the persistence hostile, casts S5's standard and S20's swift share of that feat and writes one guarded Manual
# (KMC_CAV_PARTY) out of combat; it then waits for every share to expire. cavalier-party-cold loads that Manual in a fresh process and
# records the same state on the first eligible frame, the settled frame and three seconds later, the native rule probes, every share
# expiry and the final state. Every expectation is derived here from the recorded native facts and the Banner and Tactician tables:
#   One live Banner area per source; an effect only from a live area and its own caster; one save and one attack listener per effect.
#   Hostiles receive no Banner effect and no share. Morale does not stack: a probe gains max(Banner, existing) - max(0, existing).
#   Banner 20: fear +5, charge +4; Greater Banner: charm and compulsion +2. Never on an attack of opportunity.
#   A teamwork fact is one instance per unit (a duplicate grant is a rank); a share that carries names an instance its unit holds; a
#   permanent owner's shares carry nothing; the untrained ally holds the feat only while a share does.
#   Buff end times are absolute game time (Buff.m_EndTime, Player.GameTime serialized): equal across the save and the load.

$script:KmcPartySaveRuns = @('cav03-party-save-01','cav03-party-save-02')
$script:KmcPartyColdRuns = @('cav03-party-cold-01','cav03-party-cold-02','cav03-party-cold-03','cav03-party-cold-04')
$script:KmcPartyTurnRuns = @('cav03-party-cold-03','cav03-party-cold-04')
$script:KmcPartyFoundationSha = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'
# Expected Banner morale per save kind and the charge roll for the strongest source (level 20, Greater Banner).
$script:KmcPartyMorale = [ordered]@{ fear = 5; charm = 2; compulsion = 2; fearCompulsion = 5 }
$script:KmcPartyCharge = 4
$script:KmcPartyEndTolerance = 0.002

function Get-KmcPartyInt($Value, [string]$What) {
    if ($Value -isnot [long] -and $Value -isnot [int]) { throw "$What is not an integer." }
    [long]$Value
}
function Get-KmcPartyNumber($Value, [string]$What) {
    if ($Value -isnot [double] -and $Value -isnot [long] -and $Value -isnot [int] -and $Value -isnot [decimal]) { throw "$What is not a number." }
    [double]$Value
}
function Get-KmcPartyRow($Rows, [string]$Id, [string]$What) {
    $row = @(@($Rows) | Where-Object { $null -ne $_ -and [string]$_.id -ceq $Id })
    if ($row.Count -ne 1) { throw "$What has $($row.Count) rows for $Id." }
    $row[0]
}
# guid/hash/rank -> objects; the hash is a per-process instance identity, compared only within one state.
function Get-KmcPartyFacts($Row) {
    @(@($Row.featFacts) | ForEach-Object {
        $p = ([string]$_).Split('/')
        if ($p.Count -ne 3 -or $p[0] -cnotmatch '^[0-9a-f]{32}$' -or $p[1] -cnotmatch '^-?\d+$' -or $p[2] -cnotmatch '^\d+$') { throw "Malformed fact instance '$_'." }
        [pscustomobject]@{ guid = $p[0]; hash = [long]$p[1]; rank = [long]$p[2] } })
}

# The identities every state is read against: the two sources by their recorded levels, the untrained ally (the main character), the
# foundation owner and its Horse (the pet) and the hostile; the shared feat is S5's level-1 Tactician pick.
function Get-KmcPartyContext($State, [string]$Main, [string]$Owner, [string]$Pet, [string]$Hostile) {
    $rows = @($State.banner)
    $s5 = @($rows | Where-Object { $_.banner -eq $true -and $_.cavalier -eq 5 })
    $s20 = @($rows | Where-Object { $_.banner -eq $true -and $_.cavalier -eq 20 })
    if ($s5.Count -ne 1 -or $s20.Count -ne 1) { throw 'The two Banner sources (Cavalier 5 and 20) are not each recorded once.' }
    $picks = @(@((Get-KmcPartyRow $State.tactician ([string]$s5[0].id) 'Tactician').picks) | Where-Object { ([string]$_).StartsWith('1:') })
    if ($picks.Count -ne 1 -or ([string]$picks[0]).Substring(2) -cnotmatch '^[0-9a-f]{32}$') { throw 'S5 has no single level-1 Tactician pick.' }
    $ids = @([string]$s5[0].id, [string]$s20[0].id, $Main, $Owner, $Pet, $Hostile)
    if (@($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -or @($ids | Select-Object -Unique).Count -ne 6) { throw 'The party identities are not six distinct units.' }
    [pscustomobject]@{ s5 = $ids[0]; s20 = $ids[1]; main = $Main; owner = $Owner; pet = $Pet; hostile = $Hostile; feat = ([string]$picks[0]).Substring(2) }
}

# One recorded state. Live: both shares active on the untrained ally; Any: shares may be live or ended (turn-based rows); otherwise
# every share has ended. Each unit's serialized lab lease flags are recorded once.
function Assert-KmcPartyState($S, $C, [string]$What, [switch]$Live, [switch]$Calm, [switch]$Any) {
    foreach ($k in 'frame','gameSeconds') { $null = Get-KmcPartyNumber $S.$k "$What $k" }
    $pair = (@($C.s5,$C.s20) | Sort-Object) -join ','
    if ($S.inCombat -isnot [bool] -or $S.paused -isnot [bool] -or ($Calm -and $S.inCombat)) { throw "$What is in combat or unreadable." }
    $ids = @(@($S.banner) | ForEach-Object { [string]$_.id })
    if ((@($ids | Sort-Object) -join ',') -cne (@(@($S.tactician) | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -or @($ids | Select-Object -Unique).Count -ne $ids.Count -or
        @($C.s5,$C.s20,$C.main,$C.owner,$C.pet,$C.hostile | Where-Object { $ids -cnotcontains $_ }).Count) { throw "$What does not observe every party unit and the hostile once." }
    $flags = @(@($S.flags) | ForEach-Object { $m = [regex]::Match([string]$_, '^(.+)/(True|False)/(True|False)/(True|False)$'); if ($m.Success) { $m.Groups[1].Value } })
    if ((@($flags | Sort-Object) -join ',') -cne (@($ids | Sort-Object) -join ',')) { throw "$What does not record each unit's lease flags once." }
    foreach ($one in @($C.s5,$C.s20)) {
        $b = Get-KmcPartyRow $S.banner $one "$What Banner"
        if ($b.banner -ne $true -or $b.aura -ne $true -or $b.greater -ne ($one -ceq $C.s20) -or $b.conscious -ne $true) { throw "$What source $one lacks its Banner, aura or consciousness." }
    }
    $areas = @($S.areas)
    $open = @($areas | Where-Object { $_.ended -eq $false })
    if ($areas.Count -ne 2 -or $open.Count -ne 2 -or (@($open | ForEach-Object { [string]$_.caster } | Sort-Object) -join ',') -cne $pair -or
        @($open | ForEach-Object { [string]$_.id } | Select-Object -Unique).Count -ne 2) { throw "$What does not hold exactly one live Banner area per source." }
    $caster = @{}; foreach ($a in $open) { $caster[[string]$a.id] = [string]$a.caster }
    foreach ($row in @($S.banner)) {
        $effects = @($row.effects)
        foreach ($e in $effects) { if (!$caster.ContainsKey([string]$e.area) -or $caster[[string]$e.area] -cne [string]$e.caster) { throw "$What has a stale Banner effect on $($row.id)." } }
        if (@($effects | ForEach-Object { [string]$_.area } | Select-Object -Unique).Count -ne $effects.Count) { throw "$What has a duplicate Banner effect on $($row.id)." }
        if ((Get-KmcPartyInt $row.listeners.save "$What save listeners") -ne $effects.Count -or (Get-KmcPartyInt $row.listeners.attack "$What attack listeners") -ne $effects.Count) {
            throw "$What has Banner rule listeners other than one per effect on $($row.id)."
        }
    }
    foreach ($cen in @($S.census)) {
        if ($ids -cnotcontains [string]$cen.id -or @($cen.effects).Count -ne @((Get-KmcPartyRow $S.banner ([string]$cen.id) "$What census").effects).Count) { throw "$What has a Banner effect outside the observed units." }
    }
    foreach ($u in @($C.main,$C.pet)) {
        $e = @((Get-KmcPartyRow $S.banner $u "$What overlap").effects)
        if ($e.Count -ne 2 -or (@($e | ForEach-Object { [string]$_.caster } | Sort-Object) -join ',') -cne $pair) { throw "$What does not overlap both Banners on $u." }
    }
    $h = Get-KmcPartyRow $S.banner $C.hostile "$What hostile"
    if (@($h.effects).Count -or @((Get-KmcPartyRow $S.tactician $C.hostile "$What hostile").shares).Count -or
        @(@($S.range) | Where-Object { [string]$_.id -ceq $C.hostile -and $_.ally -ne $false }).Count -or @(@($S.range) | Where-Object { [string]$_.id -ceq $C.hostile }).Count -ne 2) {
        throw "$What gives the hostile a Banner effect or a share, or records it as an ally."
    }
    foreach ($row in @($S.tactician)) {
        $facts = Get-KmcPartyFacts $row
        if (@($facts | Group-Object guid | Where-Object { $_.Count -gt 1 }).Count -or @($facts | Where-Object { $_.rank -ne 1 }).Count) { throw "$What has a duplicate teamwork fact on $($row.id)." }
        $carriers = @(@($row.shares) | Where-Object { $_.carries -eq $true })
        foreach ($sh in $carriers) {
            if (@($facts | Where-Object { $_.guid -ceq [string]$sh.feat -and $_.hash -eq [long]$sh.carried }).Count -ne 1) { throw "$What has an orphaned carried fact on $($row.id)." }
        }
        if (@($carriers | Group-Object { [string]$_.feat } | Where-Object { $_.Count -gt 1 }).Count) { throw "$What has two carriers of one feat on $($row.id)." }
        foreach ($sh in @($row.shares)) { if ($sh.carries -ne $true -and [long]$sh.carried -ne 0) { throw "$What has a non-carrying share naming a fact on $($row.id)." } }
    }
    foreach ($one in @($C.s5,$C.s20)) {
        $row = Get-KmcPartyRow $S.tactician $one "$What owner"
        if (@($row.picks) -cnotcontains ('1:' + $C.feat) -or @((Get-KmcPartyFacts $row) | Where-Object { $_.guid -ceq $C.feat }).Count -ne 1 -or @(@($row.shares) | Where-Object { $_.carries -ne $false }).Count) {
            throw "$What permanent owner $one does not hold its own feat, or one of its shares carries."
        }
    }
    foreach ($e in @($S.everyShare)) { if ($ids -cnotcontains [string]$e.id) { throw "$What has a share outside the observed units." } }
    $main = Get-KmcPartyRow $S.tactician $C.main "$What ally"
    $mainFeat = @((Get-KmcPartyFacts $main) | Where-Object { $_.guid -ceq $C.feat })
    if ($Live) {
        $shares = @($main.shares)
        if ($shares.Count -ne 2 -or @($shares | Where-Object { [string]$_.feat -cne $C.feat -or (Get-KmcPartyNumber $_.remaining "$What remaining") -le 0 }).Count -or
            (@($shares | ForEach-Object { [string]$_.caster } | Sort-Object) -join ',') -cne $pair -or
            @($shares | Where-Object { $_.carries -eq $true }).Count -ne 1 -or $mainFeat.Count -ne 1) { throw "$What does not show both shares on the untrained ally with one carried fact." }
    }
    elseif (!$Any -and (@($S.everyShare).Count -or $mainFeat.Count)) { throw "$What still holds a share or the untrained ally's carried fact." }
}

# Two states of one world (within a run, or across the save and the load): the same areas, effects, listeners, shares with the same
# absolute end times and carriers, the same teamwork facts and ranks; game time never runs backwards.
function Assert-KmcPartyContinuity($A, $B, [string]$What) {
    if ((Get-KmcPartyNumber $B.gameSeconds "$What time") -lt (Get-KmcPartyNumber $A.gameSeconds "$What time")) { throw "$What runs game time backwards." }
    $key = { param($S) (@(@($S.areas) | ForEach-Object { [string]$_.id + '@' + [string]$_.caster + ':' + [string]$_.ended } | Sort-Object) -join ',') }
    if ((& $key $A) -cne (& $key $B)) { throw "$What changes the Banner areas." }
    if ((@($A.flags) -join ',') -cne (@($B.flags) -join ',')) { throw "$What changes the saved lease flags." }
    foreach ($row in @($A.banner)) {
        $other = Get-KmcPartyRow $B.banner ([string]$row.id) $What
        $e = { param($R) (@(@($R.effects) | ForEach-Object { [string]$_.caster + '/' + [string]$_.area } | Sort-Object) -join ',') + '|' + $R.listeners.save + '/' + $R.listeners.attack }
        if ((& $e $row) -cne (& $e $other)) { throw "$What changes the Banner effects or listeners of $($row.id)." }
    }
    foreach ($row in @($A.tactician)) {
        $other = Get-KmcPartyRow $B.tactician ([string]$row.id) $What
        $f = { param($R) (@(Get-KmcPartyFacts $R | ForEach-Object { $_.guid + '/' + $_.rank } | Sort-Object) -join ',') }
        if ((& $f $row) -cne (& $f $other)) { throw "$What changes the teamwork facts of $($row.id)." }
        $sa = @($row.shares); $sb = @($other.shares)
        if ($sa.Count -ne $sb.Count) { throw "$What changes the shares of $($row.id)." }
        foreach ($x in $sa) {
            $y = @($sb | Where-Object { [string]$_.caster -ceq [string]$x.caster -and [string]$_.feat -ceq [string]$x.feat -and [string]$_.buff -ceq [string]$x.buff })
            if ($y.Count -ne 1 -or $y[0].carries -ne $x.carries -or
                [Math]::Abs(([double]$A.gameSeconds + [double]$x.remaining) - ([double]$B.gameSeconds + [double]$y[0].remaining)) -gt $script:KmcPartyEndTolerance) {
                throw "$What changes a share's end time or carrier on $($row.id)."
            }
        }
    }
}

# The native rule probes on the untrained ally and the pet: the single strongest Banner morale over the existing morale.
function Assert-KmcPartyProbes($Rows, $C, [string]$What) {
    foreach ($u in @($C.main,$C.pet)) {
        $r = Get-KmcPartyRow $Rows $u "$What probes"
        if ($null -ne $r.PSObject.Properties['saves']) {
            $m = [Math]::Max(0, [double](@(@($r.morale.will) + 0) | Measure-Object -Maximum).Maximum)
            $none = Get-KmcPartyNumber $r.saves.none.value "$What none"
            foreach ($k in $script:KmcPartyMorale.Keys) {
                $gain = [Math]::Max($script:KmcPartyMorale[$k], $m) - $m
                if ((Get-KmcPartyNumber $r.saves.$k.value "$What $k") - $none -ne $gain -or $r.saves.$k.triggered -ne $true) { throw "$What $k save of $u is not the single strongest Banner morale." }
            }
        }
        elseif ($r.savesSkipped -cne 'guard') { throw "$What has no save probe for $u." }
        if ($null -ne $r.PSObject.Properties['attacks']) {
            $m = [Math]::Max(0, [double](@(@($r.morale.attack) + 0) | Measure-Object -Maximum).Maximum)
            $a = $r.attacks
            if ($a.nonCharge.computed -ne $true -or $a.charge.computed -ne $true -or $a.opportunity.computed -ne $true -or $a.opportunityOnly.computed -ne $true -or
                (Get-KmcPartyNumber $a.charge.value "$What charge") - (Get-KmcPartyNumber $a.nonCharge.value "$What attack") -ne [Math]::Max($script:KmcPartyCharge, $m) - $m -or
                (Get-KmcPartyNumber $a.opportunity.value "$What AoO") -ne (Get-KmcPartyNumber $a.opportunityOnly.value "$What AoO")) { throw "$What charge roll of $u is not the strongest Banner's, or an attack of opportunity gains." }
        }
        elseif ($r.attackSkipped -cnotin @('guard','no weapon')) { throw "$What has no attack probe for $u." }
    }
}

function Assert-KmcPartyExpiries($Rows, $Calm, [string]$What) {
    $rows = @($Rows)
    if ($rows.Count -eq 0) { throw "$What recorded no share expiry." }
    if (@($Calm).Count -ne $rows.Count -or @(@($Calm) | Where-Object { $_ -ne $true }).Count) { throw "$What is in combat at an expiry." }
    $prev = -1.0
    foreach ($r in $rows) {
        $t = Get-KmcPartyNumber $r.gameSeconds "$What expiry time"
        if ($t -lt $prev -or (Get-KmcPartyNumber $r.previousGameSeconds "$What expiry time") -gt $t -or $r.world -isnot [array]) { throw "$What expiries are out of order." }
        $prev = $t
    }
}

# The mounted-control owners at the finish: the foundation owner and both hires (each a Cavalier with its own KMC Horse), read from
# the state the run recorded (the save run's pre-save record, the cold run's first frame).
function Get-KmcPartyControlOwners($Request, $Holder) {
    $state = if ($Request.scenario -ceq 'cavalier-party-save') { $Holder.combatFixture.party.atSave } else { $Holder.party.first }
    $owner = [string]$Holder.owner.id
    $ids = @($owner) + @(@($state.tactician) | Where-Object { $_.cavalier -ge 1 -and [string]$_.id -cne $owner } | ForEach-Object { [string]$_.id })
    if ($ids.Count -ne 3 -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -or @($ids | Select-Object -Unique).Count -ne 3) { throw 'Party control owners are not three distinct Cavaliers.' }
    $ids
}

function Invoke-KmcPartySteps([scriptblock[]]$Steps, [string[]]$Names) {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    for ($i = 0; $i -lt $Steps.Count; $i++) { try { $null = & $Steps[$i] } catch { $failures.Add($Names[$i] + ': ' + $_.Exception.Message) } }
    if ($failures.Count) { throw ('Cavalier party evidence failed: ' + ($failures -join ' | ')) }
}

function Assert-KmcCavalierPartySaveEvidence($Request, $Cold) {
    $f = $Cold.combatFixture; $p = $f.party; $src = $Request.cavalierCold
    $C = $null
    try { $C = Get-KmcPartyContext $p.atSave ([string]$f.control) ([string]$f.rider) ([string]$f.horse) ([string]$p.hostile) } catch { }
    $ctx = { if ($null -eq $C) { throw 'The party identities are unreadable.' }; $C }
    Invoke-KmcPartySteps @(
        { if ($Request.scenario -cne 'cavalier-party-save' -or $Request.runId -cnotin $script:KmcPartySaveRuns -or $f.runId -cne $Request.runId -or $f.candidate -cne $Request.commit -or
            $f.dll -cne $Request.dllSha256 -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or $f.sourceRun -cne $src.producerRunId -or $f.sourceSha256 -cne $script:KmcPartyFoundationSha -or
            $f.sourceSha256 -cne $src.manual.sha256 -or $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId -or $p.recordVersion -ne 1) { throw 'Party source, candidate or actor differs.' } }
        { $c = & $ctx; $h0 = @($p.hire0); $h1 = @($p.hire1)
          if ($h0.Count -ne 5 -or $h1.Count -ne 20 -or $h0[-1].id -cne $c.s5 -or $h1[-1].id -cne $c.s20 -or $h0[-1].cavalier -ne 5 -or $h1[-1].cavalier -ne 20 -or
            (@($p.sources) -join ',') -cne ($c.s5 + ',' + $c.s20) -or $p.feat -cne $c.feat -or $p.withdrawnExact -ne $true -or $p.autoLevelRestored -ne $true -or $p.aiRestored -ne $true) { throw 'The hires are not S5 then S20 through every level, withdrawn and restored.' } }
        { $c = & $ctx; if ((@(@($p.rests) | ForEach-Object { [string]$_.id }) -join ',') -cne ($c.s5 + ',' + $c.s20) -or @(@($p.rests) | Where-Object { (Get-KmcPartyInt $_.poolAfter 'pool') -lt 1 }).Count) { throw 'A hire was not rested to a usable pool.' } }
        { $c = & $ctx
          foreach ($pair in @(@($p.castS5,$c.s5,'Standard'),@($p.castS20,$c.s20,'Swift'))) {
            $x = $pair[0]
            if ($x.acted -ne $true -or $x.finished -ne $true -or $null -ne $x.runFault -or $x.interruptedUnfinished -ne $false -or $x.variantFeat -cne $c.feat -or
                $x.variantAction -cne $pair[2] -or $x.commandExecutor -cne $pair[1] -or $x.available -ne $true) { throw "The $($pair[2]) share of $($pair[1]) did not act." } } }
        { $c = & $ctx; if ($f.foe.id -cne $c.hostile -or $f.foe.hostile -ne $true -or (Get-KmcPartyNumber $f.foe.distance 'hostile distance') -lt 7 -or $f.foe.distance -gt 10 -or $p.settle.settle.settled -ne $true) { throw 'The hostile or the settle is not as declared.' } }
        { Assert-KmcPartyProbes $p.probes (& $ctx) 'save-run' }
        { Assert-KmcPartyState $p.atSave (& $ctx) 'atSave' -Live -Calm; Assert-KmcPartyState $p.committed (& $ctx) 'committed' -Live; Assert-KmcPartyContinuity $p.atSave $p.committed 'the write' }
        { $cp = $f.checkpoint
          if ($cp.manual.fileName -cne 'Manual_2_KMC_CAV_PARTY.zks' -or $cp.manual.internalName -cne 'KMC_CAV_PARTY' -or $cp.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or
            $cp.inputSha256 -cne $script:KmcPartyFoundationSha -or $cp.inCombat -ne $false -or $cp.saveAllowed -ne $true -or $cp.nativeNumber -ne 2 -or
            $cp.loads -ne 1 -or $cp.writes -ne 1 -or $cp.callbacks -ne 1) { throw 'The guarded Manual is not the one declared party checkpoint.' } }
        { Assert-KmcPartyExpiries $p.expiries $p.expiryCalm 'save-run'; Assert-KmcPartyState $p.final (& $ctx) 'save-run final' }
        { $k = $f.cleanup
          if ($k.targetRemoved -ne $true -or $k.groupRemoved -ne $true -or $k.brainReleased -ne $true -or $k.aiRestored -ne $true -or $k.pauseRestored -ne $true -or @($k.errors).Count) { throw 'The hostile or a lease was not released after the save.' } }
    ) @('identity','hires','rests','casts','hostile','probes','at save','checkpoint','expiries','cleanup')
}

# Turn-based after the load: the preferences set and restored exactly, at least one round passed, every recorded turn turn-based and
# in order, each state sound, each share's absolute end time unchanged and no share gone more than one round (6 s) before its end.
function Assert-KmcPartyRounds($Rows, $First, $Mode, $C, $Final) {
    $rows = @($Rows); $m = @($Mode)
    if ($m.Count -ne 4 -or $m[1] -ne $true -or $m[2] -ne $true -or $m[3] -ne $true) { throw 'The turn-based and automatic-End preferences were not set and restored exactly.' }
    if ($rows.Count -lt 2) { throw 'The turn-based run recorded fewer than two turns.' }
    $ends = @{}
    foreach ($row in @($First.tactician)) { foreach ($x in @($row.shares)) { $ends["$($row.id)|$($x.caster)|$($x.feat)"] = [double]$First.gameSeconds + [double]$x.remaining } }
    $prevRound = -1; $prevT = -1.0; $prevReal = -1.0
    foreach ($r in $rows) {
        $round = Get-KmcPartyInt $r.turn.round 'round'; $t = Get-KmcPartyNumber $r.state.gameSeconds 'turn time'; $real = Get-KmcPartyNumber $r.real 'turn real time'
        if ($r.turn.turnBased -ne $true -or $round -lt $prevRound -or $t -lt $prevT -or $real -lt $prevReal) { throw 'A recorded turn is not turn-based or runs backwards.' }
        $prevReal = $real
        Assert-KmcPartyState $r.state $C "round $round" -Any
        $held = @{}
        foreach ($row in @($r.state.tactician)) {
            foreach ($x in @($row.shares)) {
                $k = "$($row.id)|$($x.caster)|$($x.feat)"; $held[$k] = 1
                if (!$ends.ContainsKey($k) -or [Math]::Abs($t + [double]$x.remaining - $ends[$k]) -gt $script:KmcPartyEndTolerance) { throw 'A share end time moved in turn-based combat.' }
            }
        }
        foreach ($k in @($ends.Keys)) { if (!$held.ContainsKey($k) -and $t -lt $ends[$k] - 6.0) { throw 'A share ended before its time in turn-based combat.' } }
        $prevRound = $round; $prevT = $t
    }
    if ((Get-KmcPartyInt $rows[-1].turn.round 'round') -le (Get-KmcPartyInt $rows[0].turn.round 'round')) { throw 'The turn-based run never passed a round.' }
    # The final state is taken in turn-based combat, before the preferences are restored (the native combat end then flips the AI
    # flags): still in combat, within one round of the last turn, with the lease flags as loaded.
    if ($Final.inCombat -ne $true -or (Get-KmcPartyNumber $Final.gameSeconds 'final time') - $prevT -gt 6.0 -or (Get-KmcPartyNumber $Final.gameSeconds 'final time') -lt $prevT -or
        (@($Final.flags) -join ',') -cne (@($First.flags) -join ',')) { throw 'The turn-based final state is not the last turn-based sample with the loaded flags.' }
}

function Get-KmcPartyColdContext($Request, $Party) {
    $src = $Request.cavalierCold
    Get-KmcPartyContext $Party.first ([string]$src.mainId) ([string]$src.ownerId) ([string]$src.petId) ([string]$src.chargeTargetId)
}

function Assert-KmcCavalierPartyColdEvidence($Request, $Cold) {
    $p = $Cold.party
    $C = $null
    try { $C = Get-KmcPartyColdContext $Request $p } catch { }
    $ctx = { if ($null -eq $C) { throw 'The party identities are unreadable.' }; $C }
    Invoke-KmcPartySteps @(
        { if ($Request.scenario -cne 'cavalier-party-cold' -or $Request.runId -cnotin $script:KmcPartyColdRuns -or !(Test-KmcPartyPair $Request.runId $Request.cavalierCold.producerRunId) -or
            $p.hostile -cne $Request.cavalierCold.chargeTargetId -or $null -ne $Cold.PSObject.Properties['combatFixture']) { throw 'Party cold source or run differs.' } }
        { Assert-KmcPartyState $p.first (& $ctx) 'first frame' -Live -Calm; Assert-KmcPartyState $p.settled (& $ctx) 'settled' -Live -Calm; Assert-KmcPartyState $p.later (& $ctx) 'later' -Live -Calm }
        { Assert-KmcPartyContinuity $p.first $p.settled 'settling'; Assert-KmcPartyContinuity $p.settled $p.later 'three seconds' }
        { Assert-KmcPartyProbes $p.probes (& $ctx) 'cold' }
        { if ($Request.runId -cin $script:KmcPartyTurnRuns) { Assert-KmcPartyRounds $p.rounds $p.first $p.mode (& $ctx) $p.final } else { Assert-KmcPartyExpiries $p.expiries $p.expiryCalm 'cold' }
          Assert-KmcPartyState $p.final (& $ctx) 'cold final' }
    ) @('identity','loaded state','continuity','probes','expiries')
}

# The final reader: the cold run against its one declared producer's pre-save evidence (the same areas, effects, listeners, shares
# with the same absolute end times, facts and ranks; the load lands between the pre-save record and the committed write; the same probe
# values; the same final picture after every expiry).
function Assert-KmcCavalierPartyCold($Request, $Cold, $Producer) {
    $p = $Cold.party; $q = $Producer.party
    Invoke-KmcPartySteps @(
        { if (!(Test-KmcPartyPair $Request.runId $Request.cavalierCold.producerRunId) -or $Producer.runId -cne $Request.cavalierCold.producerRunId -or
            $q.hostile -cne $p.hostile -or $Producer.foe.id -cne $p.hostile) { throw 'The cold run does not read its own producer.' } }
        { $a = Get-KmcPartyColdContext $Request $p; $b = Get-KmcPartyContext $q.atSave ([string]$Producer.control) ([string]$Producer.rider) ([string]$Producer.horse) ([string]$q.hostile)
          if (($a | ConvertTo-Json -Compress) -cne ($b | ConvertTo-Json -Compress)) { throw 'The reloaded identities differ from the saved ones.' } }
        { Assert-KmcPartyContinuity $q.atSave $p.first 'the save and load'
          if ((Get-KmcPartyNumber $p.first.gameSeconds 'load time') -gt (Get-KmcPartyNumber $q.committed.gameSeconds 'write time')) { throw 'The load is later than the committed write.' } }
        { foreach ($u in @([string]$Producer.control, [string]$Producer.horse)) {
            $x = Get-KmcPartyRow $q.probes $u 'saved probes'; $y = Get-KmcPartyRow $p.probes $u 'loaded probes'
            $v = { param($R) $sv = $R.PSObject.Properties['saves']; $av = $R.PSObject.Properties['attacks']
                (@(if ($sv) { 'none','fear','charm','compulsion','fearCompulsion' | ForEach-Object { $sv.Value.$_.value } } else { 'skipped' }) +
                 @(if ($av) { 'nonCharge','charge','opportunityOnly','opportunity' | ForEach-Object { $av.Value.$_.value } } else { 'skipped' })) -join ',' }
            if ((& $v $x) -cne (& $v $y)) { throw "The probe values of $u differ after the load." } } }
    ) @('lineage','identities','persistence','probes')
}
