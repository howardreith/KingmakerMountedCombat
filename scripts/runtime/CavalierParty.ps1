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
#   A share ends in the first native tick at or after its end: in real time BuffCollection.Tick reads the game time every frame (the
#   Tactician reader's one-tick bracket); in turn-based combat it reads the current turn's start time and only on the owner's or the
#   caster's turn, so never before the end and within one round after it. While any share remains on an untrained recipient exactly
#   one carries, always the same fact instance (the production handoff); with the last share the fact ends.
#   Uses: S5 2 -> 1 (level 5), S20 5 -> 4 (level 20), then unchanged through the write, the loads and every expiry.
#   No route casts after the save, so a share that has gone never comes back (real time: each roster is fixed by its time; turn-based:
#   each recorded state, the final one included, holds no share the one before it lacks).
#   Save and charge values are a claim of their own, per category: credited only when measured before the save and after the load and
#   equal. A category the driver's guard skipped is reported with its recorded reason and credits nothing (Get-KmcPartyProbeCredit).
# Instance identities (hashes) are compared only within one process; across the save and the load only logical identities are.

$script:KmcPartySaveRuns = @('cav03-party-save-01','cav03-party-save-02')
$script:KmcPartyColdRuns = @('cav03-party-cold-01','cav03-party-cold-02','cav03-party-cold-03','cav03-party-cold-04')
$script:KmcPartyTurnRuns = @('cav03-party-cold-03','cav03-party-cold-04')
$script:KmcPartyFoundationSha = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'
# Expected Banner morale per save kind and the charge roll for the strongest source (level 20, Greater Banner).
$script:KmcPartyMorale = [ordered]@{ fear = 5; charm = 2; compulsion = 2; fearCompulsion = 5 }
$script:KmcPartyCharge = 4
$script:KmcPartyEndTolerance = 0.002
# The longest a share can outlive its end in turn-based combat: one six-second round until its caster's next turn, plus one tick.
$script:KmcPartyTurnLate = 6.0 + 1.0 / 12.0 + 0.001
$script:KmcPartyRecord = [pscustomobject]@{ recordVersion = 2 }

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

# A unit's logical Tactician record: level, exact earned choices and remaining and maximum uses.
function Get-KmcPartyLogical($Row) {
    if ($Row.picks -isnot [array]) { throw "The earned choices of $($Row.id) are not an array." }
    @((Get-KmcPartyInt $Row.cavalier 'level'), (Get-KmcPartyInt $Row.character 'character level'), ('[' + (@($Row.picks) -join ',') + ']'),
        (Get-KmcPartyInt $Row.pool 'uses'), (Get-KmcPartyInt $Row.poolMax 'maximum uses')) -join '|'
}
function Get-KmcPartyShareKey($Share) { [string]$Share.caster + '|' + [string]$Share.feat + '|' + [string]$Share.buff }

# The earned choices of one hire at a level: one native teamwork feat each at 1, 9 and 17 as far as the level allows, all different,
# the level-1 choice being the shared feat.
function Assert-KmcPartyPicks($Row, [int]$Level, [string]$Feat, [string]$What) {
    $picks = @(@($Row.picks) | ForEach-Object { [string]$_ })
    $at = @(@(1,9,17) | Where-Object { $_ -le $Level })
    if ((@($picks | ForEach-Object { $_.Split(':')[0] }) -join ',') -cne ($at -join ',') -or $picks[0] -cne ('1:' + $Feat)) { throw "$What does not hold one earned choice at each of $($at -join ', '), the shared feat first." }
    $feats = @($picks | ForEach-Object { $_.Split(':')[1] })
    foreach ($one in $feats) { $null = Get-KmcTacticianNativeKey $one }
    if (@($feats | Select-Object -Unique).Count -ne $feats.Count) { throw "$What repeats an earned choice." }
}

# The absolute end of each source's shares in a state: every share of one source ends together, S5's before S20's.
function Get-KmcPartyDeadlines($S, $C, [string]$What) {
    $t = Get-KmcPartyNumber $S.gameSeconds "$What time"
    $ends = @{}
    foreach ($row in @($S.tactician)) {
        foreach ($x in @($row.shares)) {
            $end = $t + (Get-KmcPartyNumber $x.remaining "$What remaining")
            if (!$ends.ContainsKey([string]$x.caster)) { $ends[[string]$x.caster] = $end }
            elseif ([Math]::Abs($ends[[string]$x.caster] - $end) -gt $script:KmcPartyEndTolerance) { throw "$What holds shares of $($x.caster) with different ends." }
        }
    }
    if ($ends.Count -ne 2 -or !$ends.ContainsKey($C.s5) -or !$ends.ContainsKey($C.s20) -or $ends[$C.s5] -ge $ends[$C.s20]) { throw "$What does not hold both sources' shares, S5's ending first." }
    $ends
}

# The full recorded roster (pets and the hostile included) at a game time, against the initial state of the same process: the same
# units, levels, choices and uses; each initial share present until its own absolute end and gone from then on (Late: how long it may
# outlive the end in turn-based combat); on a recipient without its own fact the same one fact instance, carried by exactly one share,
# while any share remains and none after; every other fact (permanent picks) untouched.
function Assert-KmcPartyRoster($World, $Initial, [double]$At, $C, [string]$What, [double]$Late = 0.0) {
    $rows = @($World); $before = @($Initial.tactician); $from = Get-KmcPartyNumber $Initial.gameSeconds "$What initial time"
    if ((@($rows | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne (@($before | ForEach-Object { [string]$_.id } | Sort-Object) -join ',')) { throw "$What does not record the full roster." }
    foreach ($old in $before) {
        $id = [string]$old.id
        $now = Get-KmcPartyRow $rows $id $What
        if ((Get-KmcPartyLogical $old) -cne (Get-KmcPartyLogical $now)) { throw "$What changes the level, choices or uses of $id." }
        $shares = @($now.shares); $live = 0
        foreach ($x in @($old.shares)) {
            $end = $from + (Get-KmcPartyNumber $x.remaining "$What remaining")
            $y = @($shares | Where-Object { (Get-KmcPartyShareKey $_) -ceq (Get-KmcPartyShareKey $x) })
            if ($y.Count -gt 1) { throw "$What repeats a share on $id." }
            if ($y.Count -eq 0) { if ($At -lt $end - 0.000001) { throw ("$What lost a share on $id {0:0.000} s before its end." -f ($end - $At)) }; continue }
            $live++
            if ([Math]::Abs($At + (Get-KmcPartyNumber $y[0].remaining "$What remaining") - $end) -gt $script:KmcPartyEndTolerance) { throw "$What moves a share's end time on $id." }
            if ($At -ge $end + $Late - 0.000001) { throw ("$What still holds a share on $id {0:0.000} s after its end." -f ($At - $end)) }
        }
        if ($shares.Count -ne $live) { throw "$What holds a new share on $id." }
        $carried = @(@($old.shares) | Where-Object { $_.carries -eq $true } | ForEach-Object { [long]$_.carried })
        $facts = @(@(Get-KmcPartyFacts $old) | Where-Object { $carried.Count -eq 0 -or $_.hash -ne $carried[0] -or $live -gt 0 } | ForEach-Object { $_.guid + '/' + $_.hash + '/' + $_.rank } | Sort-Object)
        $held = @(@(Get-KmcPartyFacts $now) | ForEach-Object { $_.guid + '/' + $_.hash + '/' + $_.rank } | Sort-Object)
        if (($facts -join ',') -cne ($held -join ',')) { throw "$What does not hold exactly the expected teamwork facts on $id." }
        $carriers = @($shares | Where-Object { $_.carries -eq $true })
        if ($carriers.Count -ne [int]($carried.Count -gt 0 -and $live -gt 0) -or ($carriers.Count -eq 1 -and [long]$carriers[0].carried -ne $carried[0])) { throw "$What does not hand the carried fact to exactly one remaining share on $id." }
    }
}

# Two consecutive rosters of a route without a cast: every share (recipient, caster, feat, buff) of the later one is in the earlier one.
# The roster check alone lets a share return inside the turn-based delay after its end.
function Assert-KmcPartyNoReturn($Before, $After, [string]$What) {
    $held = { param($Rows) @(@($Rows) | ForEach-Object { $id = [string]$_.id; @($_.shares) | ForEach-Object { $id + '|' + (Get-KmcPartyShareKey $_) } }) }
    $had = @(& $held $Before)
    foreach ($share in @(& $held $After)) { if ($had -cnotcontains $share) { throw "$What holds the share $share, returned without a cast." } }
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
# Calm: out of combat, unpaused and with the native combat-memory guard held.
function Assert-KmcPartyState($S, $C, [string]$What, [switch]$Live, [switch]$Calm, [switch]$Any) {
    foreach ($k in 'frame','gameSeconds') { $null = Get-KmcPartyNumber $S.$k "$What $k" }
    $pair = (@($C.s5,$C.s20) | Sort-Object) -join ','
    if ($S.inCombat -isnot [bool] -or $S.paused -isnot [bool] -or ($Calm -and $S.inCombat)) { throw "$What is in combat or unreadable." }
    if ($S.peaceful -isnot [bool] -or ($Calm -and ($S.paused -or !$S.peaceful))) { throw "$What is paused or not held out of combat." }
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
        # The shared feat on every unit without it as an earned choice: exactly one fact carried by exactly one share while it holds a share.
        $own = @(@($row.picks) | Where-Object { ([string]$_).EndsWith(':' + $C.feat) }).Count -gt 0
        $needs = [int](!$own -and @($row.shares).Count -gt 0)
        if (!$own -and ($carriers.Count -ne $needs -or @($facts | Where-Object { $_.guid -ceq $C.feat }).Count -ne $needs)) { throw "$What does not give $($row.id) exactly one shared fact and one carrier while a share lasts." }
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
    $census = { param($Rows) (@(@($Rows) | Where-Object { @($_.shares).Count } | ForEach-Object { [string]$_.id + ':' + (@(@($_.shares) | ForEach-Object { Get-KmcPartyShareKey $_ } | Sort-Object) -join '+') } | Sort-Object) -join ',') }
    if ((& $census $S.everyShare) -cne (& $census $S.tactician)) { throw "$What's area-wide share census disagrees with the units." }
}

# Who received each share, from the native facts of the pre-save state (nobody has moved since the casts): every conscious, sighted
# ally in line of sight of the source within 30 ft plus its footprint, pets included, never the source itself or the hostile. Within
# half a metre of the boundary either outcome is accepted.
function Assert-KmcPartyRecipients($S, $C) {
    foreach ($r in @($S.range)) {
        $has = @(@((Get-KmcPartyRow $S.tactician ([string]$r.id) 'recipient').shares) | Where-Object { [string]$_.caster -ceq [string]$r.source }).Count
        $admits = $r.isSource -eq $false -and $r.ally -eq $true -and $r.conscious -eq $true -and $r.blind -eq $false -and $r.los -eq $true
        $margin = 9.144 + (Get-KmcPartyNumber $r.corpulence 'footprint') - (Get-KmcPartyNumber $r.distance 'distance')
        if (($has -and (!$admits -or $margin -lt -0.5)) -or (!$has -and $admits -and $margin -gt 0.5)) { throw "The share of $($r.source) on $($r.id) does not follow the native recipient facts." }
    }
}

# One paid cast: its caster's level, choices and one-use debit, the earned variant of the shared feat in the expected form, the native
# command that ran it, and the shares it delivered (feat, buff key and duration in rounds) ending when the pre-save state says.
function Assert-KmcPartyCast($X, $Saved, $C, [string]$Caster, [int]$Level, [string]$Action, [string]$Parent, [long]$Uses, [int]$Rounds) {
    Assert-KmcTacticianPaid $script:KmcPartyRecord $X $Caster $Action $Uses
    Assert-KmcTacticianCommand $script:KmcPartyRecord $X $Caster $Action $C.feat
    foreach ($row in @($X.before,$X.after)) {
        if ((Get-KmcPartyInt $row.cavalier 'cast level') -ne $Level -or (Get-KmcPartyInt $row.poolMax 'cast maximum') -ne $Uses) { throw "The caster is not level $Level with $Uses uses." }
        Assert-KmcPartyPicks $row $Level $C.feat "The caster $Caster"
    }
    $null = Assert-KmcTacticianVariantFeats $script:KmcPartyRecord $X.before $Action $Parent
    if ((Get-KmcPartyLogical $X.after) -cne (Get-KmcPartyLogical (Get-KmcPartyRow $Saved.tactician $Caster 'pre-save caster'))) { throw 'The caster changed between its cast and the save.' }
    $key = Get-KmcTacticianNativeKey $C.feat
    if ((Get-KmcTacticianVariantKey ([string]$X.variant) $Action) -cne $key -or (Get-KmcTacticianShareBuffKey $X.everyAfter $Caster $C.feat) -cne $key) { throw 'The cast variant or the delivered buff is not the shared feat''s.' }
    $of = { param($Rows) @(@($Rows) | Where-Object { @(@($_.shares) | Where-Object { [string]$_.caster -ceq $Caster }).Count } | ForEach-Object { [string]$_.id } | Sort-Object) -join ',' }
    if ((& $of $X.everyBefore) -cne '' -or (& $of $X.everyAfter) -cne (& $of $Saved.tactician)) { throw 'The cast did not deliver exactly the pre-save shares.' }
    $t = Get-KmcPartyNumber $X.gameSecondsAfter 'cast time'
    if ($t -lt (Get-KmcPartyNumber $X.gameSecondsBefore 'cast time') -or $t -gt (Get-KmcPartyNumber $Saved.gameSeconds 'save time')) { throw 'The cast times are out of order.' }
    $end = (Get-KmcPartyDeadlines $Saved $C 'the pre-save state')[$Caster]
    foreach ($given in @(@($X.everyAfter) | ForEach-Object { @($_.shares) } | Where-Object { [string]$_.caster -ceq $Caster })) {
        $left = Get-KmcPartyNumber $given.remaining 'cast remaining'
        if ($left -gt 6.0 * $Rounds + 0.001 -or $left -lt 6.0 * $Rounds - 3.0 -or [Math]::Abs($t + $left - $end) -gt $script:KmcPartyEndTolerance) { throw "The delivered share does not last $Rounds rounds to its saved end." }
    }
}

# Two states of one world (within a run, or across the save and the load): the same areas, effects, listeners, shares with the same
# absolute end times and carriers, the same levels, earned choices and uses, the same teamwork facts and ranks (the same instances
# within one process); game time never runs backwards.
function Assert-KmcPartyContinuity($A, $B, [string]$What, [switch]$SameProcess) {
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
        if ((Get-KmcPartyLogical $row) -cne (Get-KmcPartyLogical $other)) { throw "$What changes the level, choices or uses of $($row.id)." }
        if ($SameProcess -and (@(@($row.featFacts) | Sort-Object) -join ',') -cne (@(@($other.featFacts) | Sort-Object) -join ',')) { throw "$What replaces a teamwork fact instance of $($row.id)." }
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

# The driver's handlers that guard only one category (BannerSaveBlockers, BannerAttackBlockers and the mirror images); any other name,
# such as a d20 replacement, may guard both.
$script:KmcPartySaveGuards = @('AddInitiatorSavingThrowTrigger','SaveSuccessIfBonus')
$script:KmcPartyAttackGuards = @('AddInitiatorAttackRollTrigger','AddTargetAttackRollTrigger','AddTargetBeforeAttackRollTrigger','DuelistParry','SiezeTheMoment','FastBombs','IncreaseAttackerMissChance','MissAgainstFactOwner','UnitPartMirrorImage')

# One probe category (saves or attacks) of one run: measured on both units, or not, with the recorded reason. The driver's guard skips a
# category for the whole party exactly when it recorded a handler that could change the world (unit:fact:component, or a unit's mirror
# images); a skip without such a record, a record without the skip and a partial skip are refused. Only an attack can lack a weapon.
function Get-KmcPartyProbeStatus($Rows, $Guard, [string[]]$Units, [string]$Category, [string]$What) {
    $skip = if ($Category -ceq 'saves') { 'savesSkipped' } else { 'attackSkipped' }
    $blockers = $null
    if ($null -ne $Guard) { if ($Category -ceq 'saves') { $blockers = $Guard.save } else { $blockers = $Guard.attack } }
    if ($blockers -isnot [array]) { throw "$What does not record the handlers guarding its $Category probes." }
    $ids = @(@($Rows) | ForEach-Object { [string]$_.id })
    foreach ($one in $blockers) {
        $m = [regex]::Match([string]$one, '^([^:\s]+):(?:[^:\s]+:\w+|UnitPartMirrorImage)$')
        if (!$m.Success -or $ids -cnotcontains $m.Groups[1].Value) { throw "$What skips its $Category probes without a usable reason ('$one')." }
    }
    $foreign = if ($Category -ceq 'saves') { $script:KmcPartyAttackGuards } else { $script:KmcPartySaveGuards }
    foreach ($one in $blockers) { if ($foreign -ccontains ([string]$one).Split(':')[-1]) { throw "$What names a handler that cannot guard its $Category probes ('$one')." } }
    $none = @(); $allowed = @('','guard') + @(if ($Category -ceq 'attacks') { 'no weapon' })
    foreach ($r in @($Rows)) {
        $has = $null -ne $r.PSObject.Properties[$Category]
        $why = if ($null -ne $r.PSObject.Properties[$skip]) { [string]$r.$skip } else { '' }
        if ($has -eq ($why -cne '') -or $allowed -cnotcontains $why -or ($why -ceq 'guard') -ne ($blockers.Count -gt 0)) { throw "$What $Category probe of $($r.id) ('$why') does not follow its $($blockers.Count) recorded guard reasons." }
        if (!$has -and $why -cne 'guard' -and $Units -ccontains [string]$r.id) { $none += $why + ' on ' + [string]$r.id }
    }
    $reason = if ($blockers.Count) { 'guard: ' + (@($blockers | Sort-Object -Unique) -join ', ') } else { $none -join ', ' }
    [pscustomobject]@{ category = $Category; measured = ($reason -ceq ''); reason = $reason }
}

# What one run's probes show, for its caller. One run alone never credits a persisted value.
function Write-KmcPartyProbeStatus($Rows, $Guard, $C, [string]$What) {
    foreach ($category in 'saves','attacks') {
        $one = Get-KmcPartyProbeStatus $Rows $Guard @($C.main,$C.pet) $category $What
        if ($one.measured) { Write-Host "PARTY PROBES $What ${category}: measured in this run (no persisted value credited by one run)" }
        else { Write-Host "PARTY PROBES $What ${category}: SKIPPED, nothing measured or credited ($($one.reason))" }
    }
}

# The native rule probes on the untrained ally and the pet: the single strongest Banner morale over the existing morale.
function Assert-KmcPartyProbes($Rows, $C, [string]$What, $Guard) {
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
    foreach ($category in 'saves','attacks') { $null = Get-KmcPartyProbeStatus $Rows $Guard @($C.main,$C.pet) $category $What }
}

# The persisted save and charge values, per category: credited only when both units were measured before the save and after the load with
# equal values. Skipped on both sides passes uncredited, with each side's reason; measured on one side only is refused, as any other
# difference is.
function Get-KmcPartyProbeCredit($Saved, $SavedGuard, $Loaded, $LoadedGuard, [string[]]$Units) {
    $kinds = @{ saves = @('none','fear','charm','compulsion','fearCompulsion'); attacks = @('nonCharge','charge','opportunityOnly','opportunity') }
    foreach ($category in 'saves','attacks') {
        $a = Get-KmcPartyProbeStatus $Saved $SavedGuard $Units $category 'save-run'
        $b = Get-KmcPartyProbeStatus $Loaded $LoadedGuard $Units $category 'cold'
        foreach ($u in $Units) {
            $x = (Get-KmcPartyRow $Saved $u 'saved probes').PSObject.Properties[$category]; $y = (Get-KmcPartyRow $Loaded $u 'loaded probes').PSObject.Properties[$category]
            if (($null -eq $x) -ne ($null -eq $y)) { throw "The probe values of $u ($category) were measured on one side of the load only." }
            if ($null -eq $x) { continue }
            foreach ($k in $kinds[$category]) {
                if ((Get-KmcPartyNumber $x.Value.$k.value "saved $category $k") -ne (Get-KmcPartyNumber $y.Value.$k.value "loaded $category $k")) { throw "The probe values of $u differ after the load ($category, $k)." }
            }
        }
        [pscustomobject]@{ category = $category; credited = ($a.measured -and $b.measured); savedReason = $a.reason; loadedReason = $b.reason }
    }
}

# The native combat-memory guard (UnitMemoryController.Peaceful): held exactly once (count 0 to 1) and released exactly once (1 to 0).
function Assert-KmcPartyPeace($Log) {
    if ((@(@($Log) | ForEach-Object { Get-KmcPartyInt $_ 'guard count' }) -join ',') -cne '0,1,1,0') { throw 'The native combat-memory guard was not held and released exactly once.' }
}

# Every real-time transition against the initial state: one record per source end, each bracketed by the frame just before it (the
# Tactician reader's one-tick bracket), each with the full roster that end leaves, and the final state after both.
function Assert-KmcPartyExpiries($Rows, $Calm, $Initial, $Final, $C, [string]$What) {
    $rows = @($Rows)
    if ($rows.Count -eq 0) { throw "$What recorded no share expiry." }
    if (@($Calm).Count -ne $rows.Count -or @(@($Calm) | Where-Object { $_ -ne $true }).Count) { throw "$What is in combat at an expiry." }
    $prev = -1.0
    foreach ($r in $rows) {
        $t = Get-KmcPartyNumber $r.gameSeconds "$What expiry time"
        if ($t -lt $prev -or (Get-KmcPartyNumber $r.previousGameSeconds "$What expiry time") -gt $t -or $r.world -isnot [array]) { throw "$What expiries are out of order." }
        $prev = $t
    }
    $ends = Get-KmcPartyDeadlines $Initial $C "$What initial state"
    if ($rows.Count -ne 2) { throw "$What recorded $($rows.Count) transitions, not one per source." }
    $order = @($C.s5, $C.s20)
    foreach ($i in 0, 1) {
        $label = "$What expiry of $($order[$i])"
        Assert-KmcPartyRoster $rows[$i].world $Initial ([double]$rows[$i].gameSeconds) $C $label
        Assert-KmcTacticianLag $rows[$i].gameSeconds $ends[$order[$i]] $label
        Assert-KmcTacticianBracket $script:KmcPartyRecord $rows[$i] $ends[$order[$i]] $label
    }
    if ((Get-KmcPartyNumber $Final.gameSeconds "$What final time") -lt $prev) { throw "$What final state precedes the last expiry." }
    Assert-KmcPartyRoster $Final.tactician $Initial ([double]$Final.gameSeconds) $C "$What final state"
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
          foreach ($set in @(@($h0,$c.s5,5),@($h1,$c.s20,20))) {
            if (@($set[0]).Count -ne $set[2]) { throw "The hire $($set[1]) does not record its $($set[2]) levels." }
            for ($i = 0; $i -lt $set[2]; $i++) {
                $row = $set[0][$i]
                if ([string]$row.id -cne $set[1] -or (Get-KmcPartyInt $row.cavalier 'hire level') -ne $i + 1) { throw "The hire $($set[1]) skips level $($i + 1)." }
                Assert-KmcPartyPicks $row ($i + 1) $c.feat "The hire $($set[1]) at level $($i + 1)"
                if ($i -gt 0 -and !(@($row.picks) -join ',').StartsWith(@($set[0][$i - 1].picks) -join ',', [StringComparison]::Ordinal)) { throw "The hire $($set[1]) changes an earned choice at level $($i + 1)." }
            }
            if ((@($set[0][-1].picks) -join ',') -cne (@((Get-KmcPartyRow $p.atSave.tactician $set[1] 'saved hire').picks) -join ',')) { throw "The hire $($set[1]) is saved with other choices than it earned." }
          }
          if ($h0.Count -ne 5 -or $h1.Count -ne 20 -or $h0[-1].id -cne $c.s5 -or $h1[-1].id -cne $c.s20 -or $h0[-1].cavalier -ne 5 -or $h1[-1].cavalier -ne 20 -or
            (@($p.sources) -join ',') -cne ($c.s5 + ',' + $c.s20) -or $p.feat -cne $c.feat -or $p.withdrawnExact -ne $true -or $p.autoLevelRestored -ne $true -or $p.aiRestored -ne $true) { throw 'The hires are not S5 then S20 through every level, withdrawn and restored.' } }
        { $c = & $ctx; if ((@(@($p.rests) | ForEach-Object { [string]$_.id }) -join ',') -cne ($c.s5 + ',' + $c.s20) -or
            (Get-KmcPartyInt $p.rests[0].poolAfter 'pool') -ne 2 -or (Get-KmcPartyInt $p.rests[1].poolAfter 'pool') -ne 5) { throw 'The hires were not rested to 2 and 5 uses.' } }
        { $c = & $ctx
          Assert-KmcPartyCast $p.castS5 $p.atSave $c $c.s5 5 'Standard' $script:KmcTacticianStandardParent 2 5
          Assert-KmcPartyCast $p.castS20 $p.atSave $c $c.s20 20 'Swift' $script:KmcTacticianSwiftParent 5 13
          if ((Get-KmcPartyNumber $p.castS20.gameSecondsBefore 'cast time') -lt $p.castS5.gameSecondsAfter) { throw 'The casts are out of order.' }
          Assert-KmcPartyRecipients $p.atSave $c }
        { $c = & $ctx; if ($f.foe.id -cne $c.hostile -or $f.foe.hostile -ne $true -or (Get-KmcPartyNumber $f.foe.distance 'hostile distance') -lt 7 -or $f.foe.distance -gt 10 -or $p.settle.settle.settled -ne $true) { throw 'The hostile or the settle is not as declared.' } }
        { Assert-KmcPartyProbes $p.probes (& $ctx) 'save-run' $p.probeGuard }
        { Assert-KmcPartyState $p.atSave (& $ctx) 'atSave' -Live -Calm; Assert-KmcPartyState $p.committed (& $ctx) 'committed' -Live -Calm; Assert-KmcPartyContinuity $p.atSave $p.committed 'the write' -SameProcess }
        { $cp = $f.checkpoint
          if ($cp.manual.fileName -cne 'Manual_2_KMC_CAV_PARTY.zks' -or $cp.manual.internalName -cne 'KMC_CAV_PARTY' -or $cp.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or
            $cp.inputSha256 -cne $script:KmcPartyFoundationSha -or $cp.inCombat -ne $false -or $cp.saveAllowed -ne $true -or $cp.nativeNumber -ne 2 -or
            $cp.loads -ne 1 -or $cp.writes -ne 1 -or $cp.callbacks -ne 1) { throw 'The guarded Manual is not the one declared party checkpoint.' } }
        { Assert-KmcPartyExpiries $p.expiries $p.expiryCalm $p.committed $p.final (& $ctx) 'save-run'; Assert-KmcPartyState $p.final (& $ctx) 'save-run final' -Calm }
        { Assert-KmcPartyPeace $p.peace }
        { $k = $f.cleanup
          if ($k.targetRemoved -ne $true -or $k.groupRemoved -ne $true -or $k.brainReleased -ne $true -or $k.aiRestored -ne $true -or $k.pauseRestored -ne $true -or @($k.errors).Count) { throw 'The hostile or a lease was not released after the save.' } }
    ) @('identity','hires','rests','casts','hostile','probes','at save','checkpoint','expiries','guard','cleanup')
    Write-KmcPartyProbeStatus $p.probes $p.probeGuard $C 'save-run'
}

# Turn-based after the load: the preferences set and restored exactly, at least one round passed, every recorded turn an observed unit's
# own turn in actual turn-based combat and in order, each state sound with the full roster its game time allows against every absolute
# end (the final state too, so a share gone between the last turn and the final sample still answers to its end) and no share the state
# before it lacks, from the loaded state to the final one, and the three intervals shown: both sources, S20 alone on every remaining
# recipient, and none. A unit has one turn a round. A share ends only on its holder's or its caster's turn (BuffCollection.Tick), so
# the turn that first shows it gone is one of theirs. Every holder and caster is directly controllable, automatic End is off, and the
# driver records each new turn before it ends one or stops: none goes unrecorded.
function Assert-KmcPartyRounds($Rows, $First, $Mode, $C, $Final) {
    $rows = @($Rows); $m = @($Mode)
    if ($m.Count -ne 4 -or $m[1] -ne $true -or $m[2] -ne $true -or $m[3] -ne $true) { throw 'The turn-based and automatic-End preferences were not set and restored exactly.' }
    if ($rows.Count -lt 2) { throw 'The turn-based run recorded fewer than two turns.' }
    $null = Get-KmcPartyDeadlines $First $C 'the loaded state'
    $ids = @(@($First.tactician) | ForEach-Object { [string]$_.id })
    $prevRound = -1; $prevT = -1.0; $prevReal = -1.0; $prevToken = $null; $both = 0; $alone = 0; $world = $First.tactician
    foreach ($r in $rows) {
        $round = Get-KmcPartyInt $r.turn.round 'round'; $t = Get-KmcPartyNumber $r.state.gameSeconds 'turn time'; $real = Get-KmcPartyNumber $r.real 'turn real time'
        if ($r.turn.turnBased -ne $true -or $round -lt $prevRound -or $t -lt $prevT -or $real -lt $prevReal) { throw 'A recorded turn is not turn-based or runs backwards.' }
        if ($r.state.inCombat -ne $true -or $r.state.peaceful -ne $false) { throw "Round $round is recorded out of combat." }
        $token = Get-KmcPartyInt $r.turn.token 'turn token'
        if ($ids -cnotcontains [string]$r.turn.unit -or [string]::IsNullOrEmpty([string]$r.turn.status) -or $token -eq 0 -or $token -eq $prevToken) { throw "Round $round records no distinct turn of an observed unit." }
        $prevReal = $real; $prevToken = $token
        Assert-KmcPartyState $r.state $C "round $round" -Any
        Assert-KmcPartyRoster $r.state.tactician $First $t $C "round $round" $script:KmcPartyTurnLate
        Assert-KmcPartyNoReturn $world $r.state.tactician "round $round"; $world = $r.state.tactician
        $from = @(@($r.state.tactician) | ForEach-Object { @($_.shares) } | ForEach-Object { [string]$_.caster } | Select-Object -Unique)
        if (@((Get-KmcPartyRow $r.state.tactician $C.main "round $round").shares).Count -eq 2) { $both++ }
        if ($from.Count -eq 1 -and $from[0] -ceq $C.s20) { $alone++ }
        $prevRound = $round; $prevT = $t
    }
    if ((Get-KmcPartyInt $rows[-1].turn.round 'round') -le (Get-KmcPartyInt $rows[0].turn.round 'round')) { throw 'The turn-based run never passed a round.' }
    # The final state is taken in turn-based combat, before the preferences are restored (the native combat end then flips the AI
    # flags): still in combat, within one round of the last turn, with the lease flags as loaded.
    if ($Final.inCombat -ne $true -or (Get-KmcPartyNumber $Final.gameSeconds 'final time') - $prevT -gt 6.0 -or (Get-KmcPartyNumber $Final.gameSeconds 'final time') -lt $prevT -or
        (@($Final.flags) -join ',') -cne (@($First.flags) -join ',')) { throw 'The turn-based final state is not the last turn-based sample with the loaded flags.' }
    Assert-KmcPartyRoster $Final.tactician $First ([double]$Final.gameSeconds) $C 'the turn-based final state' $script:KmcPartyTurnLate
    Assert-KmcPartyNoReturn $world $Final.tactician 'the turn-based final state'
    if ($both -eq 0 -or $alone -eq 0) { throw 'The turn-based run does not show both the overlap and the one-source interval.' }
    $turns = @($rows | ForEach-Object { [string]$_.turn.round + '/' + [string]$_.turn.unit })
    if (@($turns | Select-Object -Unique).Count -ne $turns.Count) { throw 'A unit has two recorded turns in one round.' }
    $held = { param($S) @(@($S.tactician) | ForEach-Object { $id = [string]$_.id; @($_.shares) | ForEach-Object { $id + '|' + [string]$_.caster } }) }
    for ($i = 1; $i -le $rows.Count; $i++) {
        $last = $rows[$i - 1]; $turn = $rows[[Math]::Min($i, $rows.Count - 1)].turn
        $now = @(& $held $(if ($i -lt $rows.Count) { $rows[$i].state } else { $Final }))
        foreach ($gone in @(@(& $held $last.state) | Where-Object { $now -cnotcontains $_ })) {
            $may = $gone.Split('|')
            if ($may -cnotcontains [string]$turn.unit) { throw "The share $gone ends on the turn of $($turn.unit)." }
        }
    }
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
        { if ((Get-KmcPartyNumber $p.first.gameSeconds 'load time') -lt (Get-KmcPartyNumber $p.savedGameSeconds 'serialized clock') - 0.000001) { throw 'The first loaded sample precedes the serialized game clock.' }
          Assert-KmcPartyState $p.first (& $ctx) 'first frame' -Live -Calm; Assert-KmcPartyState $p.settled (& $ctx) 'settled' -Live -Calm; Assert-KmcPartyState $p.later (& $ctx) 'later' -Live -Calm }
        { Assert-KmcPartyContinuity $p.first $p.settled 'settling' -SameProcess; Assert-KmcPartyContinuity $p.settled $p.later 'three seconds' -SameProcess }
        { Assert-KmcPartyProbes $p.probes (& $ctx) 'cold' $p.probeGuard }
        { if ($Request.runId -cin $script:KmcPartyTurnRuns) { Assert-KmcPartyRounds $p.rounds $p.first $p.mode (& $ctx) $p.final } else { Assert-KmcPartyExpiries $p.expiries $p.expiryCalm $p.later $p.final (& $ctx) 'cold' }
          Assert-KmcPartyState $p.final (& $ctx) 'cold final' -Calm:($Request.runId -cnotin $script:KmcPartyTurnRuns) }
        { Assert-KmcPartyPeace $p.peace }
    ) @('identity','loaded state','continuity','probes','expiries','guard')
    Write-KmcPartyProbeStatus $p.probes $p.probeGuard $C 'cold'
}

# The final reader: the cold run against its one declared producer's pre-save evidence (the same areas, effects, listeners, shares
# with the same absolute end times, levels, choices, uses, facts and ranks; the serialized game clock, the save header's GameSaveTime,
# between the pre-save record and the committed write, whatever later moment either process happens to sample; the same
# final levels, choices, uses and permanent facts after every expiry). The save and charge values are reported apart from all that, per
# category: credited, or skipped on both sides with the recorded reasons and not credited.
function Assert-KmcCavalierPartyCold($Request, $Cold, $Producer) {
    $p = $Cold.party; $q = $Producer.party
    $credit = { Get-KmcPartyProbeCredit $q.probes $q.probeGuard $p.probes $p.probeGuard @([string]$Producer.control, [string]$Producer.horse) }
    Invoke-KmcPartySteps @(
        { if (!(Test-KmcPartyPair $Request.runId $Request.cavalierCold.producerRunId) -or $Producer.runId -cne $Request.cavalierCold.producerRunId -or
            $q.hostile -cne $p.hostile -or $Producer.foe.id -cne $p.hostile) { throw 'The cold run does not read its own producer.' } }
        { $a = Get-KmcPartyColdContext $Request $p; $b = Get-KmcPartyContext $q.atSave ([string]$Producer.control) ([string]$Producer.rider) ([string]$Producer.horse) ([string]$q.hostile)
          if (($a | ConvertTo-Json -Compress) -cne ($b | ConvertTo-Json -Compress)) { throw 'The reloaded identities differ from the saved ones.' } }
        { Assert-KmcPartyContinuity $q.atSave $p.first 'the save and load'
          $saved = Get-KmcPartyNumber $p.savedGameSeconds 'serialized clock'
          if ($saved -lt (Get-KmcPartyNumber $q.atSave.gameSeconds 'pre-save time') - 0.000001 -or $saved -gt (Get-KmcPartyNumber $q.committed.gameSeconds 'write time') + 0.000001) { throw 'The serialized game clock is not the producer''s write.' }
          foreach ($row in @($q.final.tactician)) {
            $other = Get-KmcPartyRow $p.final.tactician ([string]$row.id) 'loaded final'
            $f = { param($R) (Get-KmcPartyLogical $R) + '|' + (@(Get-KmcPartyFacts $R | ForEach-Object { $_.guid + '/' + $_.rank } | Sort-Object) -join ',') }
            if ((& $f $row) -cne (& $f $other)) { throw "The final state of $($row.id) differs after the load." }
          } }
        $credit
    ) @('lineage','identities','persistence','probes')
    foreach ($one in @(& $credit)) {
        if ($one.credited) { Write-Host "PARTY PROBES across the load $($one.category): CREDITED if this run ends in PASS, measured before the save and after the load with equal values" }
        else { Write-Host "PARTY PROBES across the load $($one.category): NOT CREDITED, skipped before the save ($($one.savedReason)) and after the load ($($one.loadedReason))" }
    }
}
