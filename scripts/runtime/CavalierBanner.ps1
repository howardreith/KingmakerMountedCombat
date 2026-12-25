. (Join-Path $PSScriptRoot 'CavalierControlEvidence.ps1')

# Cavalier Sprint 03B Banner readers.
# cavalier-banner-aura: the run reads the same foundation Manual as every combat fixture, branches at fixture step 1 and finishes
# through step 13: no foe, combat, Challenge cast, debit or mark. Every assertion reads the recorded evidence
# (combatFixture.banner). Each check runs on its own and every failure is reported together. Expectations are derived here from
# the recorded native facts (range, line of sight, ally, footprint, the sources' levels, features, aura and consciousness, the
# member's blindness, the native cylinder test at the edge) and the Banner tables, never from the product's code:
#   Banner (level 5): morale +2 on saves against fear and +1 on charge attack rolls, +1 each at 10, 15 and 20.
#   Greater Banner (level 14): morale +2 on saves against charm and compulsion.
#   Morale bonuses do not stack: a save or roll takes the single highest morale value among the active Banners.
#   A Banner benefits an ally in its area while the source is conscious (not asleep) and the ally can see it: never while the
#   recipient is blinded (the source itself included), and an invisible source only by itself or with See Invisibility; never an
#   attack of opportunity.
# cavalier-banner-charge: a Sprint 02 strike run (its Challenge fixture reader runs first) whose Banner evidence
# (combatFixture.bannerCharge) attributes the stock charge, Cavalier's Charge and Banner terms of every real charge roll.
# Sprint 02 strike rolls: Assert-KmcStrikeBannerTerm attributes the Banner term where the roll records its Banner evidence.

$script:KmcBannerPhaseNames = @('P1','P2','P3','P4','P4restored','P5','P5restored','P6out','P6back','P7','P8','Ein','Eon','Eout')
$script:KmcBannerEdgePhases = [ordered]@{ Ein = 'in'; Eon = 'on'; Eout = 'out' }
# The native membership test is float32 (ScriptZoneCylinder.Contains: SqrDistance2D <= (Radius + corpulence)^2, Radius 60 ft =
# 18.288 m): a realized margin within 1 mm of the boundary is on the edge (either outcome is native), 1 mm to 5 cm is inside or
# outside and must be decided as such.
$script:KmcBannerEdgeBand = 0.001
$script:KmcBannerEdgeReach = 0.05
$script:KmcBannerLimit = 18.288
# What the player sees on a beneficiary (KMC.Cavalier.BannerEffect.Name); the stock charge ability.
$script:KmcBannerDisplayName = 'Banner'
$script:KmcStockChargeAbility = 'c78506dd0e14f7c45a599990e4e65038'
# Save kinds: native descriptor value, against fear, against charm or compulsion.
$script:KmcBannerKinds = [ordered]@{ none = @(0L,$false,$false); fear = @(32L,$true,$false); charm = @(32768L,$false,$true)
    compulsion = @(64L,$false,$true); fearCompulsion = @(96L,$true,$true) }

function Get-KmcBannerInt($Value, [string]$Label) {
    if (!(Test-KmcManifestJsonInteger $Value)) { throw "$Label is not an integer." }
    return [long]$Value
}

function Test-KmcBannerNumber($Value) {
    return (Test-KmcManifestJsonInteger $Value) -or $Value -is [double] -or $Value -is [decimal] -or $Value -is [single]
}

function Get-KmcBannerNumber($Value, [string]$Label) {
    if (!(Test-KmcBannerNumber $Value)) { throw "$Label is not a number." }
    return [double]$Value
}

function Get-KmcBannerBool($Value, [string]$Label) {
    if ($Value -isnot [bool]) { throw "$Label is not a boolean." }
    return $Value
}

function Test-KmcBannerHas($Object, [string]$Name) { return $null -ne $Object -and $null -ne $Object.PSObject.Properties[$Name] }

function Get-KmcBannerVector($Value, [string]$Label) {
    if ($Value -isnot [array] -or $Value.Count -ne 3) { throw "$Label is not a position." }
    return ,([double[]]@(foreach ($c in $Value) { Get-KmcBannerNumber $c $Label }))
}

# The Banner tables, clamped to level 20.
function Get-KmcBannerFearValue([long]$Level) {
    $L = [Math]::Min($Level, 20)
    if ($L -lt 5) { return 0L }
    return [long](2 + [Math]::Floor(($L - 5) / 5))
}

function Get-KmcBannerChargeValue([long]$Level) {
    $L = [Math]::Min($Level, 20)
    if ($L -lt 5) { return 0L }
    return [long](1 + [Math]::Floor(($L - 5) / 5))
}

# The recorded 60-foot limit from the driver's own plan record (combatFixture.banner.geometry.plan.limit), compared with 18.288 m.
function Get-KmcBannerLimit($Banner) {
    if (!(Test-KmcBannerHas $Banner 'geometry') -or !(Test-KmcBannerHas $Banner.geometry 'plan')) { throw 'The recorded placement plan is missing.' }
    if (!(Test-KmcBannerHas $Banner.geometry.plan 'limit')) { throw 'The recorded plan has no limit.' }
    $limit = $Banner.geometry.plan.limit
    if (!(Test-KmcBannerNumber $limit)) { throw 'The recorded plan limit is not a number.' }
    if ([Math]::Abs([double]$limit - $script:KmcBannerLimit) -gt 0.01) { throw "The recorded 60-foot limit $limit is not 18.288 m." }
    return [double]$limit
}

function Get-KmcBannerPhase($Banner, [string]$Name) {
    $match = @($Banner.phases | Where-Object { [string]$_.name -ceq $Name })
    if ($match.Count -ne 1) { throw "Phase $Name is not recorded exactly once." }
    return $match[0]
}

function Get-KmcBannerById($Rows, [string]$Id, [string]$Label) {
    $match = @($Rows | Where-Object { [string]$_.id -ceq $Id })
    if ($match.Count -ne 1) { throw "$Label does not hold exactly one $Id." }
    return $match[0]
}

# A source's native facts in a phase; conscious is read from the raw life state and conditions.
function Get-KmcBannerSource($Phase, [string]$Id) {
    $s = Get-KmcBannerById $Phase.sources $Id "Phase $($Phase.name) sources"
    foreach ($field in @('banner','greater','aura','sleeping','unconscious','invisible')) { $null = Get-KmcBannerBool $s.$field "$Id $field" }
    return [pscustomobject]@{ id = $Id; level = (Get-KmcBannerInt $s.cavalier "$Id level"); greater = [bool]$s.greater; aura = [bool]$s.aura
        conscious = ([string]$s.lifeState -ceq 'Conscious' -and !$s.sleeping -and !$s.unconscious); invisible = [bool]$s.invisible; sleeping = [bool]$s.sleeping }
}

function Get-KmcBannerRow($Phase, [string]$Source, [string]$Unit) {
    $match = @($Phase.range | Where-Object { [string]$_.source -ceq $Source -and [string]$_.id -ceq $Unit })
    if ($match.Count -ne 1) { throw "Phase $($Phase.name) has no single range row for $Unit from $Source." }
    $row = $match[0]
    foreach ($field in @('isSource','ally','inRange','los','blind','seeInvisibility')) { $null = Get-KmcBannerBool $row.$field "range $Unit from $Source $field" }
    return $row
}

# Whether the native area of the source must hold the unit: for the edge unit of an edge phase the native cylinder test, line of
# sight and grid bounds recorded in the same frame (the float32 decision itself); otherwise the native range helper and line of sight.
function Test-KmcBannerInside($Phase, [string]$Source, [string]$Unit) {
    if ((Test-KmcBannerHas $Phase 'edge') -and [string]$Phase.edge.source -ceq $Source -and [string]$Phase.edge.unit -ceq $Unit) {
        $e = $Phase.edge
        return (Get-KmcBannerBool $e.contains 'edge contains') -and (Get-KmcBannerBool $e.los 'edge line of sight') -and (Get-KmcBannerBool $e.gridBounds 'edge grid bounds')
    }
    $r = Get-KmcBannerRow $Phase $Source $Unit
    return [bool]($r.inRange -and $r.los)
}

# The members of a source's area: its allies the native area must hold while its aura exists.
function Get-KmcBannerMembers($Phase, [string]$Source) {
    $src = Get-KmcBannerSource $Phase $Source
    $rows = @($Phase.range | Where-Object { [string]$_.source -ceq $Source })
    if ($rows.Count -eq 0) { throw "Phase $($Phase.name) has no range rows from $Source." }
    $ids = foreach ($row in $rows) {
        $r = Get-KmcBannerRow $Phase $Source ([string]$row.id)
        if ($src.aura -and $r.ally -and (Test-KmcBannerInside $Phase $Source ([string]$r.id))) { [string]$r.id }
    }
    return ,([string[]]@($ids | Sort-Object -Unique))
}

# The sources whose Banner benefits the unit: a conscious source, a recipient that is not blinded (the source included), an invisible
# source only by itself or with See Invisibility.
function Get-KmcBannerActive($Phase, [string]$Unit, [string[]]$Sources) {
    $active = foreach ($id in $Sources) {
        $src = Get-KmcBannerSource $Phase $id
        if ((Get-KmcBannerMembers $Phase $id) -cnotcontains $Unit) { continue }
        $row = Get-KmcBannerRow $Phase $id $Unit
        $self = $Unit -ceq $id
        if (!$src.conscious -or $row.blind -or (!$self -and $src.invisible -and !$row.seeInvisibility)) { continue }
        $src
    }
    return ,@($active)
}

function Get-KmcBannerActiveIds($Phase, [string]$Unit, [string[]]$Sources) {
    return ((@((Get-KmcBannerActive $Phase $Unit $Sources) | ForEach-Object { $_.id }) | Sort-Object) -join ',')
}

# The single highest morale value per rule among the active sources.
function Get-KmcBannerExpected($Active) {
    $e = [ordered]@{ fear = 0L; charm = 0L; compulsion = 0L; fearCompulsion = 0L; charge = 0L; opportunity = 0L }
    foreach ($s in @($Active)) {
        $fear = Get-KmcBannerFearValue $s.level
        $cc = if ($s.greater -and $s.level -ge 5) { 2L } else { 0L }
        $e.fear = [Math]::Max($e.fear, $fear)
        $e.charm = [Math]::Max($e.charm, $cc)
        $e.compulsion = [Math]::Max($e.compulsion, $cc)
        $e.fearCompulsion = [Math]::Max($e.fearCompulsion, [Math]::Max($fear, $cc))
        $e.charge = [Math]::Max($e.charge, (Get-KmcBannerChargeValue $s.level))
    }
    return $e
}

# The observed differences of the native rules: each save from the descriptor-free save, the charge and the charged attack of
# opportunity from the plain weapon attack.
function Get-KmcBannerObserved($Row) {
    $none = Get-KmcBannerInt $Row.saves.none.value "$($Row.id) unrelated save"
    $plain = Get-KmcBannerInt $Row.attacks.nonCharge.value "$($Row.id) plain attack"
    $o = [ordered]@{}
    foreach ($kind in @('fear','charm','compulsion','fearCompulsion')) { $o[$kind] = (Get-KmcBannerInt $Row.saves.$kind.value "$($Row.id) $kind save") - $none }
    $o.charge = (Get-KmcBannerInt $Row.attacks.charge.value "$($Row.id) charge attack") - $plain
    # A charged attack of opportunity against the plain attack of opportunity: any native AoO bonus cancels, the Banner adds none.
    $o.opportunity = (Get-KmcBannerInt $Row.attacks.opportunity.value "$($Row.id) opportunity attack") - (Get-KmcBannerInt $Row.attacks.opportunityOnly.value "$($Row.id) plain opportunity attack")
    return $o
}

# The Banner values as the native stat applies them: a morale modifier the unit already holds on the stat absorbs up to its own
# size (morale does not stack). An attack at the native difficulty floor (BAB - 2) cannot show the bonus: unexplained, it fails.
function Get-KmcBannerAdjusted($Row, $Expected) {
    $moraleOf = { param($Values) $m = 0L; foreach ($v in @($Values)) { $m = [Math]::Max($m, (Get-KmcBannerInt $v 'morale modifier')) }; $m }
    if ($Row.morale.will -isnot [array] -or $Row.morale.attack -isnot [array]) { throw "$($Row.id) lacks its recorded morale modifiers." }
    $mw = & $moraleOf $Row.morale.will
    $ma = & $moraleOf $Row.morale.attack
    $a = [ordered]@{}
    foreach ($k in @('fear','charm','compulsion','fearCompulsion')) { $a[$k] = [Math]::Max([long]$Expected[$k], $mw) - $mw }
    $a.charge = [Math]::Max([long]$Expected.charge, $ma) - $ma
    $a.opportunity = [long]$Expected.opportunity
    if ($a.charge -gt 0 -and $null -ne $Row.attackFloor -and (Get-KmcBannerInt $Row.attacks.nonCharge.value 'plain attack') -le (Get-KmcBannerInt $Row.attackFloor 'attack floor')) {
        throw "$($Row.id) attacks at the native difficulty floor; the charge bonus cannot be observed."
    }
    return $a
}

function Get-KmcBannerUnitRow($Phase, [string]$Id) { return Get-KmcBannerById $Phase.units $Id "Phase $($Phase.name) measurements" }

function Get-KmcBannerEffects($Phase, [string]$Unit, [string]$Caster) {
    $u = Get-KmcBannerById $Phase.world $Unit "Phase $($Phase.name) world"
    if ($u.effects -isnot [array]) { throw "$Unit effects are not an array." }
    return ,@($u.effects | Where-Object { [string]$_.caster -ceq $Caster })
}

function Assert-KmcBannerMembership($Phase, [string[]]$Sources) {
    foreach ($s in $Sources) {
        $derived = Get-KmcBannerMembers $Phase $s
        $actual = @($Phase.world | Where-Object { @($_.effects | Where-Object { [string]$_.caster -ceq $s }).Count -gt 0 } | ForEach-Object { [string]$_.id } | Sort-Object -Unique)
        if (($actual -join '|') -cne ($derived -join '|')) { throw ("Effects from $s on (" + ($actual -join ',') + ') differ from the derived members (' + ($derived -join ',') + ').') }
        foreach ($u in @($Phase.world)) {
            if (@($u.effects | Where-Object { [string]$_.caster -ceq $s }).Count -gt 1) { throw "$($u.id) holds more than one effect from $s." }
        }
    }
}

# The native area's own unit list against the native membership facts: per source with an aura exactly one live area, holding
# exactly the observed units it must hold, and every effect from that source naming that area.
function Assert-KmcBannerAreaRange($Phase, [string[]]$Sources, [string[]]$Observed) {
    if ($Phase.areas -isnot [array]) { throw 'The native areas are not recorded.' }
    foreach ($s in $Sources) {
        $src = Get-KmcBannerSource $Phase $s
        $areas = @($Phase.areas | Where-Object { [string]$_.caster -ceq $s -and $_.ended -is [bool] -and !$_.ended })
        if (!$src.aura) { if ($areas.Count -ne 0) { throw "$s has an area without its aura." }; continue }
        if ($areas.Count -ne 1) { throw "$s does not have exactly one live area." }
        $inside = @($areas[0].units | ForEach-Object { [string]$_ } | Where-Object { $Observed -ccontains $_ } | Sort-Object -Unique)
        $ranged = @(foreach ($id in $Observed) { if (Test-KmcBannerInside $Phase $s $id) { $id } }) | Sort-Object -Unique
        if (($inside -join '|') -cne (@($ranged) -join '|')) { throw ("Area of $s holds (" + ($inside -join ',') + ') but the native membership facts give (' + (@($ranged) -join ',') + ').') }
        foreach ($u in @($Phase.world)) {
            foreach ($e in @($u.effects | Where-Object { [string]$_.caster -ceq $s })) { if ([string]$e.area -cne [string]$areas[0].id) { throw "$($u.id) holds an effect from $s naming another area." } }
        }
    }
}

# No Banner from anywhere else in this controlled party: every native Banner area names a known source; every Banner effect anywhere
# in the area (the census) is held by an observed unit, names a known source and that source's live area, and equals the observed
# unit's own effect list. A masked extra effect (a weaker or equal morale value) changes no number, so it is refused by identity.
function Assert-KmcBannerForeign($Holder, [string[]]$Sources, [string[]]$Observed, [string]$Label) {
    if ($Holder.areas -isnot [array] -or $Holder.census -isnot [array] -or $Holder.world -isnot [array]) { throw "$Label lacks its areas, census or world." }
    $live = @{}
    foreach ($a in @($Holder.areas)) {
        if ($a.caster -isnot [string] -or [string]$a.caster -cnotin $Sources) { throw "$Label holds a Banner area with an unknown or missing caster ($($a.caster))." }
        if ($a.ended -isnot [bool]) { throw "$Label area end state is unreadable." }
        if (!$a.ended) { if ($live.ContainsKey([string]$a.caster)) { throw "$Label holds two live areas from $($a.caster)." }; $live[[string]$a.caster] = [string]$a.id }
    }
    $holders = @()
    foreach ($row in @($Holder.census)) {
        $id = [string]$row.id
        if ($Observed -cnotcontains $id) { throw "$Label census: an unobserved unit $id holds a Banner effect." }
        if ($holders -ccontains $id) { throw "$Label census lists $id twice." }
        $holders += $id
        $world = Get-KmcBannerById $Holder.world $id "$Label world"
        $a = @($row.effects | ForEach-Object { "$($_.caster)/$($_.area)/$($_.instance)" } | Sort-Object) -join '|'
        $b = @($world.effects | ForEach-Object { "$($_.caster)/$($_.area)/$($_.instance)" } | Sort-Object) -join '|'
        if ($a -cne $b) { throw "$Label census effects of $id differ from its world row." }
    }
    foreach ($u in @($Holder.world)) {
        if ($u.effects -isnot [array]) { throw "$Label $($u.id) effects are not an array." }
        if ($u.effects.Count -gt 0 -and $holders -cnotcontains [string]$u.id) { throw "$Label census misses $($u.id)." }
        foreach ($e in @($u.effects)) {
            if ($e.caster -isnot [string] -or [string]$e.caster -cnotin $Sources) { throw "$Label $($u.id) holds a Banner effect with an unknown or missing caster ($($e.caster))." }
            if (!$live.ContainsKey([string]$e.caster) -or [string]$e.area -cne $live[[string]$e.caster]) { throw "$Label $($u.id) holds a Banner effect outside its source's live area." }
        }
    }
}

# One Banner rule listener per Banner effect (no duplicate or leaked subscription), and every effect presented to the player: its
# buff carries an icon and a name and is not hidden in the UI.
function Assert-KmcBannerListeners($Rows, [string]$Label) {
    foreach ($u in @($Rows)) {
        if ($u.effects -isnot [array]) { throw "$Label $($u.id) effects are not an array." }
        $n = $u.effects.Count
        if ((Get-KmcBannerInt $u.listeners.save "$Label $($u.id) save listeners") -ne $n -or (Get-KmcBannerInt $u.listeners.attack "$Label $($u.id) attack listeners") -ne $n) {
            throw "$Label $($u.id) holds $($u.listeners.save)/$($u.listeners.attack) Banner listeners for $n effects."
        }
        Assert-KmcBannerIcons $u.effects "$Label $($u.id)"
    }
}

function Assert-KmcBannerIcons($Effects, [string]$Label) {
    foreach ($e in @($Effects)) {
        if (!(Get-KmcBannerBool $e.icon "$Label effect icon") -or (Get-KmcBannerBool $e.hidden "$Label effect hidden") -or $e.name -cne $script:KmcBannerDisplayName) {
            throw "$Label holds a Banner effect without a visible icon and the display name '$($script:KmcBannerDisplayName)'."
        }
    }
}

# One settled Banner state without rule probes (BannerState). $Live: the sources that may project, each with exactly one area; every
# other effect, area or listener is stale. $Leftover: for each unit that left the game with its dismissed source, the one effect of
# that source's ended area it left with (caster/area/instance). Natively those are not taken by the area's exit pass
# (AreaEffectEntityData.UnitsInside skips units out of the game) and stay, switched off while out of the game, until
# UnitBuffsController next activates (a mode change or an area load); exactly those are tolerated, each once, and only where given.
function Assert-KmcBannerState($State, [string[]]$Live, [string[]]$Units, [string]$Label, [hashtable]$Leftover = @{}) {
    if ($State.world -isnot [array] -or $State.areas -isnot [array] -or $State.census -isnot [array] -or $State.inGame -isnot [array]) { throw "$Label is incomplete." }
    if ((@($State.world | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne (@($Units | Sort-Object) -join ',')) { throw "$Label does not cover its units." }
    $areaOf = @{}
    foreach ($a in $State.areas) {
        if ([string]$a.caster -cnotin $Live -or $areaOf.ContainsKey([string]$a.caster) -or (Get-KmcBannerBool $a.ended "$Label area end")) { throw "$Label holds a stale or duplicate Banner area from '$($a.caster)'." }
        $areaOf[[string]$a.caster] = [string]$a.id
    }
    foreach ($s in $Live) { if (!$areaOf.ContainsKey($s)) { throw "$Label has no live area from $s." } }
    foreach ($row in $State.census) {
        $w = Get-KmcBannerById $State.world ([string]$row.id) "$Label world"
        if ((@($row.effects | ForEach-Object { $_.instance }) -join ',') -cne (@($w.effects | ForEach-Object { $_.instance }) -join ',')) { throw "$Label census differs from its world." }
    }
    foreach ($u in $State.world) {
        $id = [string]$u.id; $inGame = $State.inGame -ccontains $id; $seen = @{}
        # The census walks the native unit pool, whose enumerator skips every unit that is out of the game.
        if ($u.effects -isnot [array] -or @($State.census | Where-Object { [string]$_.id -ceq $id }).Count -ne [int]($inGame -and $u.effects.Count -gt 0)) { throw "$Label census misses $id or lists it wrongly." }
        foreach ($e in $u.effects) {
            $caster = [string]$e.caster
            if (Test-KmcBannerLeftover $Leftover $id $e) { if ($seen.ContainsKey('leftover')) { throw "$Label ${id}: a leftover effect twice." }; $seen['leftover'] = $true; continue }
            if (!$inGame -or !$areaOf.ContainsKey($caster) -or [string]$e.area -cne $areaOf[$caster] -or $seen.ContainsKey($caster)) { throw "$Label ${id}: a stale or duplicate Banner effect from '$caster'." }
            $seen[$caster] = $true
        }
        $n = if ($inGame) { $u.effects.Count } else { 0 }
        if ((Get-KmcBannerInt $u.listeners.save "$Label $id save listeners") -ne $n -or (Get-KmcBannerInt $u.listeners.attack "$Label $id attack listeners") -ne $n) { throw "$Label $id holds a leaked or missing Banner listener." }
        Assert-KmcBannerIcons $u.effects "$Label $id"
    }
    return $areaOf
}

function Test-KmcBannerLeftover([hashtable]$Leftover, [string]$Id, $Effect) { return $Leftover.ContainsKey($Id) -and "$($Effect.caster)/$($Effect.area)/$($Effect.instance)" -ceq $Leftover[$Id] }

# A settled state with rule values: the state itself, then the native membership, areas and values. The tolerated leftover effects are
# left out of the expectation, so whatever they still gave shows as a wrong value.
function Assert-KmcBannerMeasured($State, [string[]]$Live, [string[]]$Units, [string]$Main, [string]$Label, [hashtable]$Leftover = @{}) {
    $areaOf = Assert-KmcBannerState $State $Live $Units $Label $Leftover
    if ((@($State.units | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne (@($Units | Sort-Object) -join ',')) { throw "$Label values do not cover its units." }
    $view = [pscustomobject]@{ name = $Label; sources = $State.sources; range = $State.range; areas = $State.areas; units = $State.units; areaOf = $areaOf
        world = @($State.world | ForEach-Object { $id = [string]$_.id; [pscustomobject]@{ id = $id; effects = @($_.effects | Where-Object { !(Test-KmcBannerLeftover $Leftover $id $_) }) } }) }
    Assert-KmcBannerMembership $view $Live
    Assert-KmcBannerAreaRange $view $Live $Units
    Assert-KmcBannerValues $view $Live $Main
    return $view
}

# Retraining a live source into another class (recorded by the Tactician life run's native respec): the Banner feature, aura, area,
# every effect it gave and every listener are gone; before it, the source projected onto at least one other unit.
function Assert-KmcBannerRespec($Before, $After, [string]$Unit) {
    $null = Assert-KmcBannerState $Before @($Unit) @($Before.world | ForEach-Object { [string]$_.id }) 'Banner before the respec'
    $b = Get-KmcBannerById $Before.world $Unit 'Banner before the respec'
    if ((Get-KmcBannerInt $b.cavalier 'level before') -lt 5 -or !(Get-KmcBannerBool $b.banner 'Banner before') -or !(Get-KmcBannerBool $b.aura 'aura before') -or
        @($Before.world | Where-Object { [string]$_.id -cne $Unit -and @($_.effects | Where-Object { [string]$_.caster -ceq $Unit }).Count -eq 1 }).Count -eq 0) { throw 'The retrained unit did not project a live Banner before the respec.' }
    $null = Assert-KmcBannerState $After @() @($After.world | ForEach-Object { [string]$_.id }) 'Banner after the respec'
    $a = Get-KmcBannerById $After.world $Unit 'Banner after the respec'
    if ((Get-KmcBannerInt $a.cavalier 'level after') -ne 0 -or (Get-KmcBannerBool $a.banner 'Banner after') -or (Get-KmcBannerBool $a.aura 'aura after')) { throw 'The retrained unit keeps its Banner.' }
    if ((Get-KmcBannerInt $After.frame 'frame after') -le (Get-KmcBannerInt $Before.frame 'frame before')) { throw 'The respec states are out of order.' }
}

function Assert-KmcBannerValues($Phase, [string[]]$Sources, [string]$Main) {
    $wrong = foreach ($row in @($Phase.units | Where-Object { [string]$_.id -cne $Main })) {
        $expected = Get-KmcBannerAdjusted $row (Get-KmcBannerExpected (Get-KmcBannerActive $Phase ([string]$row.id) $Sources))
        $observed = Get-KmcBannerObserved $row
        foreach ($k in @($expected.Keys)) { if ([long]$observed[$k] -ne [long]$expected[$k]) { "$($row.id) $k +$($observed[$k]) (expected +$($expected[$k]))" } }
    }
    if (@($wrong).Count -ne 0) { throw ($wrong -join '; ') }
}

function Assert-KmcBannerObservedIs($Phase, [string]$Unit, $Expected, [string]$Label) {
    $row = Get-KmcBannerUnitRow $Phase $Unit
    $observed = Get-KmcBannerObserved $row
    $Expected = Get-KmcBannerAdjusted $row $Expected
    $wrong = foreach ($k in @($Expected.Keys)) { if ([long]$observed[$k] -ne [long]$Expected[$k]) { "$k +$($observed[$k]) (expected +$($Expected[$k]))" } }
    if (@($wrong).Count -ne 0) { throw ("$Label ${Unit}: " + ($wrong -join ', ')) }
}

function Get-KmcBannerZero { return [ordered]@{ fear = 0; charm = 0; compulsion = 0; fearCompulsion = 0; charge = 0; opportunity = 0 } }

function Test-KmcBannerSameObserved($A, $B, [string]$Unit) {
    $x = Get-KmcBannerObserved (Get-KmcBannerUnitRow $A $Unit)
    $y = Get-KmcBannerObserved (Get-KmcBannerUnitRow $B $Unit)
    return ((@($x.Keys | ForEach-Object { "$_=$($x[$_])" })) -join ',') -ceq ((@($y.Keys | ForEach-Object { "$_=$($y[$_])" })) -join ',')
}

# The horizontal margin inside the native boundary from the recorded centre, position, radius and footprint (positive inside).
function Get-KmcBannerMargin($Edge) {
    $c = Get-KmcBannerVector $Edge.center 'edge centre'
    $p = Get-KmcBannerVector $Edge.at 'edge position'
    $dx = $p[0] - $c[0]; $dz = $p[2] - $c[2]
    return (Get-KmcBannerNumber $Edge.radius 'edge radius') + (Get-KmcBannerNumber $Edge.corpulence 'edge footprint') - [Math]::Sqrt($dx * $dx + $dz * $dz)
}

function Get-KmcBannerEdgeClass([double]$Margin) {
    if ([Math]::Abs($Margin) -le $script:KmcBannerEdgeBand) { return 'on' }
    if ($Margin -gt 0 -and $Margin -le $script:KmcBannerEdgeReach) { return 'in' }
    if ($Margin -lt 0 -and $Margin -ge -$script:KmcBannerEdgeReach) { return 'out' }
    return 'far'
}

# One edge observation: the realized class is the intended one; the native cylinder test agrees with the margin outside the float
# band; the native member list, the unit's effect and the area's unit list all follow the native test, line of sight and grid bounds.
function Assert-KmcBannerEdge($Phase, [string]$Intended, [string]$Unit, [string]$Source, [double]$Limit) {
    if (!(Test-KmcBannerHas $Phase 'edge')) { throw "Phase $($Phase.name) has no edge observation." }
    $e = $Phase.edge
    if ([string]$e.intended -cne $Intended -or [string]$e.unit -cne $Unit -or [string]$e.source -cne $Source) { throw "Phase $($Phase.name) observed another edge." }
    $radius = Get-KmcBannerNumber $e.radius 'edge radius'
    if ([Math]::Abs($radius - $script:KmcBannerLimit) -gt 0.001 -or [Math]::Abs($radius - $Limit) -gt 0.01) { throw "The native radius $radius is not 60 feet (18.288 m)." }
    $attempts = Get-KmcBannerInt $e.attempts 'edge attempts'
    if ($attempts -lt 1 -or $attempts -gt 3) { throw 'Edge placement attempts out of bounds.' }
    $row = Get-KmcBannerRow $Phase $Source $Unit
    if ([Math]::Abs((Get-KmcBannerNumber $e.corpulence 'edge footprint') - (Get-KmcBannerNumber $row.corpulence 'range footprint')) -gt 1e-6) { throw 'The edge footprint differs from the range row.' }
    $margin = Get-KmcBannerMargin $e
    $class = Get-KmcBannerEdgeClass $margin
    if ($class -cne $Intended) { throw ("Phase $($Phase.name) realized margin {0:R} m is '$class', not '$Intended'." -f $margin) }
    $c = Get-KmcBannerVector $e.center 'edge centre'; $p = Get-KmcBannerVector $e.at 'edge position'
    $grid = [Math]::Abs($p[0] - $c[0]) -le $radius -and [Math]::Abs($p[2] - $c[2]) -le $radius
    if ((Get-KmcBannerBool $e.gridBounds 'edge grid bounds') -ne $grid -or !$grid) { throw 'The edge unit is not inside the native grid query bounds.' }
    $contains = Get-KmcBannerBool $e.contains 'edge contains'
    $los = Get-KmcBannerBool $e.los 'edge line of sight'
    if (!$los -or !$row.los) { throw 'The edge unit is not in native line of sight.' }
    if ($class -cne 'on' -and $contains -ne ($margin -gt 0)) { throw "The native cylinder test ($contains) disagrees with a margin of $margin m." }
    if ($class -cne 'on' -and [bool]$row.inRange -ne ($margin -gt 0)) { throw "The native range helper ($($row.inRange)) disagrees with a margin of $margin m." }
    $member = Get-KmcBannerBool $e.member 'edge member'
    if ($member -ne ($contains -and $los -and $grid)) { throw 'The native member list differs from the native cylinder test.' }
    $area = @($Phase.areas | Where-Object { [string]$_.caster -ceq $Source -and $_.ended -is [bool] -and !$_.ended })
    if ($area.Count -ne 1 -or [string]$area[0].id -cne [string]$e.area -or (@($area[0].units | ForEach-Object { [string]$_ }) -ccontains $Unit) -ne $member) { throw "The area list disagrees with the edge member record." }
    if ((Get-KmcBannerEffects $Phase $Unit $Source).Count -ne [int]$member) { throw 'The edge unit''s Banner effect does not follow the native membership.' }
    return [pscustomobject]@{ margin = $margin; member = $member; contains = $contains }
}

# The mounted-control owners at the finish: the foundation owner and both Banner hires (each a Cavalier with its own KMC Horse).
function Get-KmcBannerControlOwners($Request, $Holder) {
    if ($Request.scenario -cne 'cavalier-banner-aura') { throw 'Not a Banner scenario.' }
    $b = $Holder.combatFixture.banner
    $ids = @([string]$Holder.owner.id, [string]$b.hire0[0].id, [string]$b.hire1[0].id)
    if ($Holder.owner.id -cne $Holder.combatFixture.rider -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -ne 0 -or
        @($ids | Select-Object -Unique).Count -ne $ids.Count) { throw 'Banner control owners are not distinct native identities.' }
    $ids
}

function Assert-KmcCavalierBannerEvidence($Request, $Cold, [switch]$PassThru) {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) {
        try { $null = & $Body; $passed.Add($Name) }
        catch { $failures.Add($Name + ': ' + $_.Exception.Message) }
    }
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    $b = $null; $s5 = $null; $s20 = $null; $s5Horse = $null; $s20Horse = $null; $sources = $null
    try { $b = $f.banner } catch { }
    try { $s5 = [string]$b.hires.s5; $s20 = [string]$b.hires.s20; $s5Horse = [string]$b.hires.s5Horse; $s20Horse = [string]$b.hires.s20Horse; $sources = [string[]]@($s5, $s20) } catch { }
    function Get-Sources { if ($null -eq $sources -or [string]::IsNullOrEmpty($s5) -or [string]::IsNullOrEmpty($s20)) { throw 'The hire identities are unreadable.' }; return ,$sources }
    function Get-Observed { return [string[]]@($f.rider,$f.horse,$s5,$s5Horse,$s20,$s20Horse,$f.control) }
    # Every record with rule values: the phases and the measured states of the dismissed source's return.
    $measured = @(if ($b) { @($b.phases); if (Test-KmcBannerHas $b 'ends') { foreach ($n in @('rejoinedOut','rejoinedIn','cleaned')) { if (Test-KmcBannerHas $b.ends $n) { $b.ends.$n } } } })

    Step 'identity' {
        if ($Request.scenario -cne 'cavalier-banner-aura' -or $Request.runId -cnotin @('cav03-banner-aura-01','cav03-banner-aura-02','cav08-banner-aura-01','cav08-banner-aura-02','cav08-banner-aura-03') -or $f.runId -cne $Request.runId -or
            $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
            $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
            $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Banner source, candidate or actor differs.' }
        $ids = @($f.rider,$f.horse,$f.control)
        if (@($ids | Select-Object -Unique).Count -ne 3 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Three distinct native identities required.' }
    }
    Step 'no combat' {
        foreach ($prop in @('foe','beforeCombat','afterCombat','beforeCommand','afterCommand','debits','events','command','markAfterRemoval','checkpoint','tactician','bannerCharge')) {
            if ($null -ne $f.PSObject.Properties[$prop]) { throw "Banner run recorded other evidence ($prop)." }
        }
        if (@($f.levels).Count -ne 0) { throw 'The foundation owner was levelled.' }
        if ((Get-KmcBannerInt $f.initialChallenge.marks 'initial marks') -ne 0 -or (Get-KmcBannerInt $f.stage 'stage') -ne 13) { throw 'Banner run did not finish through its own step without a mark.' }
    }
    Step 'control identity' {
        if ($f.controlBefore.feature -isnot [bool] -or $f.controlBefore.feature) { throw 'The control holds Challenge.' }
        foreach ($control in @($f.controlIdentityBefore,$f.controlIdentityAfter)) {
            if ($control.id -cne $f.control -or $control.featureIdentities -isnot [array] -or $control.features -isnot [array] -or
                $control.featureCount -ne $control.featureIdentities.Count -or $control.featureCount -ne $control.features.Count -or
                $control.hasPet -isnot [bool] -or $control.hasPet -or (Get-KmcBannerInt $control.cavalierLevel 'control Cavalier level') -ne 0) { throw 'Ordinary control identity is incomplete.' }
        }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'Full ordinary control identity changed.' }
    }
    Step 'cleanup' {
        if ($f.cleanup.errors -isnot [array] -or $f.cleanup.errors.Count -ne 0 -or $f.cleanup.pauseRestored -isnot [bool] -or !$f.cleanup.pauseRestored) { throw 'Fixture cleanup faulted or left the pause changed.' }
    }
    Step 'restored' {
        if ($b.aiRestored -isnot [bool] -or !$b.aiRestored -or $b.autoLevelRestored -isnot [bool] -or !$b.autoLevelRestored -or
            $b.injectionsReleased -isnot [bool] -or !$b.injectionsReleased) { throw 'AI, auto-level or an injected condition was not restored.' }
        foreach ($row in @($b.injections)) { if ($row.after -isnot [bool] -or $row.after) { throw "The injected $($row.condition) on $($row.unit) was not verified removed." } }
    }
    Step 'withdrawn exact' {
        if ($b.withdrawnExact -isnot [bool] -or !$b.withdrawnExact) { throw 'The private publication was not withdrawn exactly.' }
    }
    Step 'older checkpoint' {
        $o = $b.olderCheckpoint
        if ($o.id -cne $f.rider -or (Get-KmcBannerInt $o.cavalier 'older Cavalier level') -ne 1 -or (Get-KmcBannerBool $o.banner 'older banner') -or
            (Get-KmcBannerBool $o.greater 'older greater') -or (Get-KmcBannerBool $o.aura 'older aura')) { throw 'The pre-Sprint-03 owner holds a retroactive Banner.' }
    }
    Step 'hire identities' {
        $null = Get-Sources
        $ids = @($f.rider,$f.horse,$f.control,$s5,$s20,$s5Horse,$s20Horse)
        if (@($ids | Select-Object -Unique).Count -ne 7 -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Hire identities are not seven distinct units.' }
        if ([string]$b.hire0[0].id -cne $s5 -or [string]$b.hire1[0].id -cne $s20) { throw 'The level records are not the S5 and S20 hires.' }
    }
    Step 'hire levels' {
        foreach ($pair in @(@($b.hire0,5),@($b.hire1,20))) {
            $records = $pair[0]
            if ($records -isnot [array] -or $records.Count -ne $pair[1]) { throw "A hire does not have $($pair[1]) level records." }
            for ($i = 0; $i -lt $records.Count; $i++) {
                $r = $records[$i]; $L = $i + 1
                if ((Get-KmcBannerInt $r.cavalier 'Cavalier level') -ne $L -or (Get-KmcBannerInt $r.character 'character level') -ne $L) { throw "Level record $L out of order." }
                if ((Get-KmcBannerBool $r.banner "L$L banner") -ne ($L -ge 5) -or (Get-KmcBannerBool $r.aura "L$L aura") -ne ($L -ge 5) -or
                    (Get-KmcBannerBool $r.greater "L$L greater") -ne ($L -ge 14)) { throw "Level $L Banner, aura or Greater Banner differs from the tables." }
            }
        }
    }
    Step 'banner 4->5' {
        foreach ($records in @($b.hire0,$b.hire1)) {
            if ((Get-KmcBannerBool $records[3].banner 'L4 banner') -or (Get-KmcBannerBool $records[3].aura 'L4 aura') -or
                !(Get-KmcBannerBool $records[4].banner 'L5 banner') -or !(Get-KmcBannerBool $records[4].aura 'L5 aura')) { throw 'The Banner and its aura do not begin exactly at level 5.' }
        }
    }
    Step 'greater 13->14' {
        if ((Get-KmcBannerBool $b.hire1[12].greater 'L13 greater') -or !(Get-KmcBannerBool $b.hire1[13].greater 'L14 greater') -or
            (Get-KmcBannerBool $b.hire0[4].greater 'S5 greater')) { throw 'Greater Banner does not begin exactly at level 14.' }
    }
    Step 'geometry' {
        $g = $b.geometry
        if ($g.fits -isnot [bool] -or !$g.fits -or $g.boundsHeld -isnot [bool] -or !$g.boundsHeld) { throw 'The placement did not fit before the hires or a hire exceeded the footprint bound.' }
        $null = Get-KmcBannerLimit $b
        $search = $g.search
        if ((Get-KmcBannerInt $search.originsTried 'origins tried') -lt 1 -or (Get-KmcBannerInt $search.originsTried 'origins tried') -gt (Get-KmcBannerInt $search.candidates 'origin candidates') -or
            (Get-KmcBannerInt $search.crowdedOrigins 'crowded origins') -lt 0 -or (Get-KmcBannerInt $search.bystanders 'bystanders') -lt 0 -or $search.errors -isnot [array]) { throw 'The origin search is not recorded.' }
        $origin = Get-KmcBannerVector $g.plan.origin 'plan origin'
        $at = Get-KmcBannerVector (Get-KmcBannerById (Get-KmcBannerPhase $b 'P1').sources $s5 'P1 sources').position 'S5 position'
        if ([Math]::Sqrt([Math]::Pow($at[0] - $origin[0], 2) + [Math]::Pow($at[2] - $origin[2], 2)) -gt 0.5) { throw 'S5 does not stand at the planned origin in P1.' }
        $bearing = Get-KmcBannerNumber $g.plan.edgeBearing 'edge bearing'
        $off = $bearing % 90
        if ($off -lt 30 -or $off -gt 60 -or $g.plan.edges -isnot [array] -or $g.plan.edges.Count -ne 3) { throw 'The edge line is not 30 to 60 degrees off the world axes.' }
    }
    Step 'guard' {
        foreach ($kind in @('save','attack','sleep')) {
            if ($b.guard.$kind -isnot [array] -or $b.guard.$kind.Count -ne 0) { throw ("A native handler with a lasting $kind effect blocked the measurement: " + (@($b.guard.$kind) -join ', ')) }
        }
        foreach ($p in $measured) {
            foreach ($row in @($p.units)) {
                foreach ($skipped in @('savesSkipped','attackSkipped')) { if ($null -ne $row.PSObject.Properties[$skipped]) { throw "Phase $($p.name): $($row.id) $skipped ($($row.$skipped))." } }
            }
        }
    }
    Step 'phases' {
        $names = @($b.phases | ForEach-Object { [string]$_.name })
        if (($names -join ',') -cne ($script:KmcBannerPhaseNames -join ',')) { throw "Phases are $($names -join ',')." }
        $observed = @(Get-Observed) | Sort-Object
        foreach ($p in @($b.phases)) {
            if ($p.settle.settled -isnot [bool] -or !$p.settle.settled) { throw "Phase $($p.name) did not settle." }
            foreach ($set in @($p.world,$p.units)) {
                if ((@($set | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne ($observed -join ',')) { throw "Phase $($p.name) does not cover the seven observed units." }
            }
            foreach ($id in (Get-Sources)) { $null = Get-KmcBannerMembers $p $id }
            if ((Test-KmcBannerHas $p 'edge') -ne $script:KmcBannerEdgePhases.Contains([string]$p.name)) { throw "Phase $($p.name) edge record presence differs." }
        }
    }
    Step 'side effects' {
        foreach ($p in $measured) {
            foreach ($row in @($p.units)) {
                foreach ($field in @('will','attack','hp','buffs')) {
                    if ((Get-KmcBannerInt $row.before.$field "$($row.id) $field before") -ne (Get-KmcBannerInt $row.after.$field "$($row.id) $field after")) { throw "Phase $($p.name): $($row.id) $field changed across the rules." }
                }
                foreach ($kind in @($script:KmcBannerKinds.Keys)) {
                    $s = $row.saves.$kind
                    if ($s.triggered -isnot [bool] -or !$s.triggered -or (Get-KmcBannerInt $s.descriptor "$kind descriptor") -ne $script:KmcBannerKinds[$kind][0]) { throw "Phase $($p.name): $($row.id) $kind save context differs." }
                }
                foreach ($attack in @(@('nonCharge',$false,$false),@('charge',$true,$false),@('opportunityOnly',$false,$true),@('opportunity',$true,$true))) {
                    $a = $row.attacks.($attack[0])
                    if ($a.computed -isnot [bool] -or !$a.computed -or $a.weaponRuleTriggered -isnot [bool] -or $a.weaponRuleTriggered -or
                        (Get-KmcBannerBool $a.charge 'charge flag') -ne $attack[1] -or (Get-KmcBannerBool $a.opportunity 'opportunity flag') -ne $attack[2]) { throw "Phase $($p.name): $($row.id) $($attack[0]) attack was not a computed, untriggered weapon attack." }
                }
            }
        }
    }
    Step 'unrelated' {
        foreach ($p in $measured) {
            foreach ($row in @($p.units)) {
                if ((Get-KmcBannerInt $row.saves.none.value 'unrelated save') -ne (Get-KmcBannerInt $row.will 'Will')) { throw "Phase $($p.name): $($row.id) gained a bonus on a save without a descriptor." }
            }
        }
    }
    Step 'placement P1' {
        $p = Get-KmcBannerPhase $b 'P1'
        $limit = Get-KmcBannerLimit $b
        $members5 = Get-KmcBannerMembers $p $s5
        $members20 = Get-KmcBannerMembers $p $s20
        foreach ($edge in @(@($f.rider,1.5),@($f.horse,0.6))) {
            $row = Get-KmcBannerRow $p $s5 $edge[0]
            if (!(Test-KmcBannerNumber $row.distance) -or !(Test-KmcBannerNumber $row.corpulence)) { throw "Range of $($edge[0]) is unreadable." }
            $margin = $limit + [double]$row.corpulence - [double]$row.distance
            if ($members5 -cnotcontains [string]$edge[0] -or $margin -le 0 -or $margin -gt $edge[1]) { throw "$($edge[0]) is not a member within $($edge[1]) m inside the boundary (margin $margin)." }
        }
        if ($members5 -ccontains $s20 -or $members5 -ccontains $s20Horse -or $members20 -ccontains $s5 -or $members20 -ccontains [string]$f.rider -or $members20 -ccontains [string]$f.horse) { throw 'The two Banners overlap in P1.' }
    }
    Step 'main outside' {
        foreach ($p in @($b.phases)) {
            foreach ($id in (Get-Sources)) {
                if ((Get-KmcBannerMembers $p $id) -ccontains [string]$f.control -or (Get-KmcBannerEffects $p ([string]$f.control) $id).Count -ne 0) { throw "The main character is in a Banner in $($p.name)." }
            }
        }
    }
    foreach ($phaseName in $script:KmcBannerPhaseNames) {
        Step "membership $phaseName" { Assert-KmcBannerMembership (Get-KmcBannerPhase $b $phaseName) (Get-Sources) }
        Step "area range $phaseName" { Assert-KmcBannerAreaRange (Get-KmcBannerPhase $b $phaseName) (Get-Sources) (Get-Observed) }
        Step "foreign $phaseName" { Assert-KmcBannerForeign (Get-KmcBannerPhase $b $phaseName) (Get-Sources) (Get-Observed) "Phase $phaseName" }
        Step "listeners $phaseName" { Assert-KmcBannerListeners (Get-KmcBannerPhase $b $phaseName).world "Phase $phaseName" }
        Step "values $phaseName" { Assert-KmcBannerValues (Get-KmcBannerPhase $b $phaseName) (Get-Sources) ([string]$f.control) }
    }
    Step 'main unchanged' {
        $p1 = Get-KmcBannerPhase $b 'P1'
        foreach ($p in @($b.phases)) { if (!(Test-KmcBannerSameObserved $p $p1 ([string]$f.control))) { throw "The main character's rule differences changed in $($p.name)." } }
    }
    Step 'P1 values' {
        $p = Get-KmcBannerPhase $b 'P1'
        if ((Get-KmcBannerSource $p $s5).level -ne 5) { throw 'S5 is not level 5.' }
        foreach ($id in @($f.rider,$f.horse,$s5,$s5Horse)) {
            if ((Get-KmcBannerActiveIds $p $id (Get-Sources)) -cne $s5) { throw "$id is not under S5 alone." }
            Assert-KmcBannerObservedIs $p $id ([ordered]@{ fear = 2; charm = 0; compulsion = 0; fearCompulsion = 2; charge = 1; opportunity = 0 }) 'P1'
        }
    }
    Step 'P2 max morale' {
        $p = Get-KmcBannerPhase $b 'P2'
        $both = (@($s5,$s20) | Sort-Object) -join ','
        foreach ($id in @($f.rider,$f.horse)) {
            if ((Get-KmcBannerActiveIds $p $id (Get-Sources)) -cne $both) { throw "$id is not under both Banners." }
            Assert-KmcBannerObservedIs $p $id ([ordered]@{ fear = 5; charm = 2; compulsion = 2; fearCompulsion = 5; charge = 4; opportunity = 0 }) 'P2 (the higher morale once)'
        }
    }
    Step 'P3 restored once' {
        $p = Get-KmcBannerPhase $b 'P3'
        $p1 = Get-KmcBannerPhase $b 'P1'
        foreach ($id in @($f.rider,$f.horse)) {
            if ((Get-KmcBannerEffects $p $id $s5).Count -ne 1 -or (Get-KmcBannerEffects $p $id $s20).Count -ne 0) { throw "$id does not hold exactly the one S5 effect." }
        }
        foreach ($id in @($f.rider,$f.horse,$s5,$s5Horse)) { if (!(Test-KmcBannerSameObserved $p $p1 $id)) { throw "$id values differ from P1 after S20 left." } }
    }
    Step 'P4 blind' {
        $owner = [string]$f.rider
        $inj = @($b.injections | Where-Object { [string]$_.phase -ceq 'P4' -and [string]$_.unit -ceq $owner -and [string]$_.condition -ceq 'Blindness' })
        if ($inj.Count -ne 1 -or (Get-KmcBannerBool $inj[0].before 'blind before') -or !(Get-KmcBannerBool $inj[0].during 'blind during') -or (Get-KmcBannerBool $inj[0].after 'blind after')) { throw 'The Blindness injection was not recorded as added and removed.' }
        $p = Get-KmcBannerPhase $b 'P4'
        if (!(Get-KmcBannerBool (Get-KmcBannerById $p.world $owner 'P4 world').blind 'P4 blind') -or (Get-KmcBannerEffects $p $owner $s5).Count -ne 1) { throw 'The blinded member is not blind or left the area.' }
        Assert-KmcBannerObservedIs $p $owner (Get-KmcBannerZero) 'P4 (blind)'
        $back = Get-KmcBannerPhase $b 'P4restored'
        if ((Get-KmcBannerBool (Get-KmcBannerById $back.world $owner 'P4restored world').blind 'P4restored blind') -or !(Test-KmcBannerSameObserved $back (Get-KmcBannerPhase $b 'P1') $owner)) { throw 'The bonus did not return after the Blindness was removed.' }
    }
    Step 'P5 asleep' {
        $inj = @($b.injections | Where-Object { [string]$_.phase -ceq 'P5' -and [string]$_.unit -ceq $s5 -and [string]$_.condition -ceq 'Sleeping' })
        if ($inj.Count -ne 1 -or (Get-KmcBannerBool $inj[0].before 'asleep before') -or !(Get-KmcBannerBool $inj[0].during 'asleep during') -or (Get-KmcBannerBool $inj[0].after 'asleep after')) { throw 'The Sleeping injection was not recorded as added and removed.' }
        $p = Get-KmcBannerPhase $b 'P5'
        $source = Get-KmcBannerSource $p $s5
        if (!$source.sleeping -or !$source.aura) { throw 'The sleeping source is not asleep or lost its aura.' }
        foreach ($id in @($f.rider,$f.horse,$s5,$s5Horse)) {
            if ((Get-KmcBannerEffects $p $id $s5).Count -ne 1) { throw "$id left the sleeping source's area." }
            Assert-KmcBannerObservedIs $p $id (Get-KmcBannerZero) 'P5 (source asleep)'
        }
        $back = Get-KmcBannerPhase $b 'P5restored'
        if ((Get-KmcBannerSource $back $s5).sleeping -or (Get-KmcBannerBool (Get-KmcBannerById $back.world $s5 'P5restored world').prone 'P5restored prone')) { throw 'The source still sleeps or lies prone.' }
        foreach ($id in @($f.rider,$f.horse,$s5,$s5Horse)) { if (!(Test-KmcBannerSameObserved $back (Get-KmcBannerPhase $b 'P1') $id)) { throw "$id did not regain the bonus on waking." } }
    }
    Step 'P6 re-entry' {
        $owner = [string]$f.rider
        $before = Get-KmcBannerEffects (Get-KmcBannerPhase $b 'P5restored') $owner $s5
        $outPhase = Get-KmcBannerPhase $b 'P6out'
        $out = Get-KmcBannerEffects $outPhase $owner $s5
        $back = Get-KmcBannerEffects (Get-KmcBannerPhase $b 'P6back') $owner $s5
        if ($before.Count -ne 1 -or $out.Count -ne 0 -or $back.Count -ne 1) { throw "Effect counts inside, outside, inside are $($before.Count), $($out.Count), $($back.Count)." }
        if ((Get-KmcBannerMembers $outPhase $s5) -ccontains $owner) { throw 'The member never left the native area.' }
        if ((Get-KmcBannerInt $back[0].instance 'instance') -eq (Get-KmcBannerInt $before[0].instance 'instance') -or [string]$back[0].area -cne [string]$before[0].area) { throw 'Re-entry did not add one new effect from the same area.' }
        Assert-KmcBannerObservedIs $outPhase $owner (Get-KmcBannerZero) 'P6out (outside)'
    }
    Step 'P7 once' {
        $p = Get-KmcBannerPhase $b 'P7'
        $s = Get-KmcBannerSource $p $s20
        if ($s.level -ne 20 -or !$s.greater) { throw 'S20 is not a level 20 source with Greater Banner.' }
        if ((Get-KmcBannerActiveIds $p $s20Horse (Get-Sources)) -cne $s20) { throw "S20's Horse is not under S20 alone." }
        Assert-KmcBannerObservedIs $p $s20Horse ([ordered]@{ fear = 5; charm = 2; compulsion = 2; fearCompulsion = 5; charge = 4; opportunity = 0 }) 'P7 (fear and compulsion once)'
    }
    Step 'P8 blinded source' {
        $inj = @($b.injections | Where-Object { [string]$_.phase -ceq 'P8' -and [string]$_.unit -ceq $s5 -and [string]$_.condition -ceq 'Blindness' })
        if ($inj.Count -ne 1 -or (Get-KmcBannerBool $inj[0].before 'source blind before') -or !(Get-KmcBannerBool $inj[0].during 'source blind during') -or (Get-KmcBannerBool $inj[0].after 'source blind after')) { throw 'The source Blindness injection was not recorded as added and removed.' }
        $p = Get-KmcBannerPhase $b 'P8'
        $source = Get-KmcBannerSource $p $s5
        if (!(Get-KmcBannerBool (Get-KmcBannerById $p.world $s5 'P8 world').blind 'P8 source blind') -or !$source.conscious -or !$source.aura -or (Get-KmcBannerEffects $p $s5 $s5).Count -ne 1) { throw 'The blinded source is not a conscious member of its own area.' }
        # The charter's "allies who can see it" for the source itself: its own Banner gives it nothing while it is blinded.
        Assert-KmcBannerObservedIs $p $s5 (Get-KmcBannerZero) 'P8 (blinded source, own Banner)'
        # Its sighted members keep the Banner: the source's own blindness never decides an ally's benefit.
        foreach ($id in @($f.rider,$f.horse,$s5Horse)) { if (!(Test-KmcBannerSameObserved $p (Get-KmcBannerPhase $b 'P1') $id)) { throw "$id lost the blinded source's Banner." } }
    }
    $edgeResults = @{}
    foreach ($edgeName in @($script:KmcBannerEdgePhases.Keys)) {
        Step "edge $edgeName" { $edgeResults[$edgeName] = Assert-KmcBannerEdge (Get-KmcBannerPhase $b $edgeName) $script:KmcBannerEdgePhases[$edgeName] ([string]$f.horse) $s5 (Get-KmcBannerLimit $b) }
    }
    Step 'edges straddle' {
        foreach ($edgeName in @($script:KmcBannerEdgePhases.Keys)) { if (!$edgeResults.ContainsKey($edgeName)) { throw "Edge $edgeName was not read." } }
        if (!$edgeResults.Ein.member -or $edgeResults.Eout.member -or !($edgeResults.Ein.margin -gt $edgeResults.Eon.margin -and $edgeResults.Eon.margin -gt $edgeResults.Eout.margin)) { throw 'The edge observations do not straddle the boundary.' }
        if (!(Test-KmcBannerSameObserved (Get-KmcBannerPhase $b 'Ein') (Get-KmcBannerPhase $b 'P1') ([string]$f.horse))) { throw 'The Horse just inside does not hold the P1 Banner values.' }
        Assert-KmcBannerObservedIs (Get-KmcBannerPhase $b 'Eout') ([string]$f.horse) (Get-KmcBannerZero) 'Eout (just outside)'
        $on = Get-KmcBannerPhase $b 'Eon'
        if ($edgeResults.Eon.member) { if (!(Test-KmcBannerSameObserved $on (Get-KmcBannerPhase $b 'P1') ([string]$f.horse))) { throw 'The Horse on the edge is a member without the Banner values.' } }
        else { Assert-KmcBannerObservedIs $on ([string]$f.horse) (Get-KmcBannerZero) 'Eon (on the edge, outside natively)' }
    }
    Step 'final' {
        $final = $b.final
        if ($final.settle.settled -isnot [bool] -or !$final.settle.settled) { throw 'The final wait did not settle.' }
        foreach ($id in @($f.rider,$f.horse,$f.control)) {
            $u = Get-KmcBannerById $final.world $id 'final world'
            if ($u.effects -isnot [array] -or $u.effects.Count -ne 0) { throw "$id still holds a Banner effect." }
            foreach ($source in (Get-Sources)) {
                $row = @($final.range | Where-Object { [string]$_.source -ceq $source -and [string]$_.id -ceq [string]$id })
                if ($row.Count -ne 1 -or $row[0].inRange -isnot [bool] -or $row[0].inRange) { throw "$id is still in range of $source." }
            }
        }
        foreach ($u in @($final.world)) {
            if ((Get-KmcBannerBool $u.blind "$($u.id) blind") -or (Get-KmcBannerBool $u.sleeping "$($u.id) sleeping") -or (Get-KmcBannerBool $u.prone "$($u.id) prone")) { throw "$($u.id) kept an injected condition or lies prone." }
        }
        Assert-KmcBannerForeign $final (Get-Sources) (Get-Observed) 'Final'
        Assert-KmcBannerListeners $final.world 'Final'
        if ([string[]]@($final.party) -cnotcontains $s5 -or [string[]]@($final.party) -cnotcontains $s20) { throw 'A hire left the party.' }
    }
    # The ends of a source after the finish state (C03B-3): S20 is dismissed beside the living S5 and rejoins, then S5 dies.
    function Get-End([string]$Name) {
        $e = $b.ends.$Name
        if (!(Get-KmcBannerBool $e.settle.settled "$Name settled")) { throw "The $Name state did not settle." }
        if ((@($e.finallyDead) -join ',') -cne $(if ($Name -ceq 'death') { $s5 } else { '' })) { throw "The finally dead units of $Name differ." }
        $gone = @(if ($Name -ceq 'removed') { $s20; $s20Horse })
        if ((@($e.inGame | Sort-Object) -join ',') -cne (@((Get-Observed) | Where-Object { $_ -cnotin $gone } | Sort-Object) -join ',')) { throw "The units in the game at $Name differ." }
        return $e
    }
    function Get-FinalArea([string]$Source) {
        $a = @($b.final.areas | Where-Object { [string]$_.caster -ceq $Source -and $_.ended -is [bool] -and !$_.ended })
        if ($a.Count -ne 1) { throw "The finish state has no single live area from $Source." }
        return [string]$a[0].id
    }
    # The effects S20 and its Horse left the game with: their own copies of S20's Banner at the finish state.
    function Get-Leftover {
        $map = @{}; $old = Get-FinalArea $s20
        foreach ($id in @($s20,$s20Horse)) {
            $e = @((Get-KmcBannerById $b.final.world $id 'final world').effects | Where-Object { [string]$_.caster -ceq $s20 -and [string]$_.area -ceq $old })
            if ($e.Count -ne 1) { throw "$id does not hold exactly one effect of S20's Banner before the dismissal." }
            $map[$id] = "$s20/$old/$($e[0].instance)"
        }
        return $map
    }
    function Assert-S5Untouched($State, $AreaOf, [string]$Label) {
        if ($AreaOf[$s5] -cne (Get-FinalArea $s5) -or !(Get-Kept $State.world) -or (Get-Kept $State.world) -cne (Get-Kept $b.final.world)) { throw "The living source's Banner changed ($Label)." }
    }
    # The living S5's effects (holder and buff instance) on the units that never left: the other source's dismissal must not touch them.
    function Get-Kept($World) { return (@($World | Where-Object { [string]$_.id -cnotin @($s20,$s20Horse) } | ForEach-Object { $u = $_; $u.effects | Where-Object { [string]$_.caster -ceq $s5 } | ForEach-Object { "$($u.id)/$($_.area)/$($_.instance)" } } | Sort-Object) -join ',') }
    Step 'source dismissed' {
        $r = Get-End 'removed'
        if (@($b.final.world | Where-Object { [string]$_.id -cnotin @($s20,$s20Horse) -and @($_.effects | Where-Object { [string]$_.caster -ceq $s20 }).Count -eq 1 }).Count -eq 0) { throw 'No unit that stays held S20''s Banner before its dismissal.' }
        $areas = Assert-KmcBannerState $r @($s5) (Get-Observed) 'Dismissed' (Get-Leftover)
        Assert-S5Untouched $r $areas 'dismissal'
    }
    Step 'source rejoined' {
        $old = Get-FinalArea $s20; $leftover = Get-Leftover; $o = Get-End 'rejoinedOut'
        $out = Assert-KmcBannerMeasured $o (Get-Sources) (Get-Observed) ([string]$f.control) 'Rejoined, Horse outside' $leftover
        if ($out.areaOf[$s20] -ceq $old -or (Get-KmcBannerEffects $out $s20 $s20).Count -ne 1) { throw 'The rejoined source does not project one new area beside the living one.' }
        Assert-S5Untouched $o $out.areaOf 'return'
        # Beyond both live Banners, the Horse's own footprint included: nothing, whatever effect it came back with.
        foreach ($s in (Get-Sources)) {
            $row = Get-KmcBannerRow $out $s $s20Horse
            if ($row.inRange -or (Get-KmcBannerNumber $row.distance 'Horse distance') -le (Get-KmcBannerLimit $b) + (Get-KmcBannerNumber $row.corpulence 'Horse footprint') + 0.25) { throw "S20's Horse is not clearly beyond $s." }
        }
        Assert-KmcBannerObservedIs $out $s20Horse (Get-KmcBannerZero) 'Rejoined, Horse outside'
        $i = Get-End 'rejoinedIn'
        $in = Assert-KmcBannerMeasured $i (Get-Sources) (Get-Observed) ([string]$f.control) 'Rejoined, Horse inside' $leftover
        if ($in.areaOf[$s20] -cne $out.areaOf[$s20] -or (Get-KmcBannerEffects $in $s20Horse $s20).Count -ne 1) { throw 'S20''s Horse does not hold one effect of the new area.' }
        Assert-S5Untouched $i $in.areaOf 'Horse back inside'
        Assert-KmcBannerObservedIs $in $s20Horse ([ordered]@{ fear = 5; charm = 2; compulsion = 2; fearCompulsion = 5; charge = 4; opportunity = 0 }) 'Rejoined, Horse inside (once)'
    }
    Step 'orphans cleaned' {
        $p = $b.pauseCycle
        if ((Get-KmcBannerBool $p.before 'paused before') -or !(Get-KmcBannerBool $p.during 'paused during') -or (Get-KmcBannerBool $p.after 'paused after')) { throw 'The native pause cycle was not observed.' }
        # Nothing is tolerated any more: one effect and one listener pair per member and live source, each naming that source's live area.
        $e = Get-End 'cleaned'
        $c = Assert-KmcBannerMeasured $e (Get-Sources) (Get-Observed) ([string]$f.control) 'After the native cleanup'
        Assert-S5Untouched $e $c.areaOf 'native cleanup'
        # The pause restarts neither Banner: S20 still projects the area of its return.
        $returned = @($b.ends.rejoinedOut.areas | Where-Object { [string]$_.caster -ceq $s20 } | ForEach-Object { [string]$_.id })
        if ($returned.Count -ne 1 -or $c.areaOf[$s20] -cne $returned[0] -or $c.areaOf[$s20] -ceq (Get-FinalArea $s20) -or (Get-KmcBannerEffects $c $s20Horse $s20).Count -ne 1) { throw 'S20''s Horse does not hold exactly its new Banner after the native cleanup.' }
    }
    Step 'source death' {
        $d = Get-End 'death'
        if (@($b.ends.cleaned.world | Where-Object { [string]$_.id -cne $s5 -and @($_.effects | Where-Object { [string]$_.caster -ceq $s5 }).Count -eq 1 }).Count -eq 0) { throw 'No other unit held S5''s Banner before its death.' }
        $null = Assert-KmcBannerState $d @($s20) (Get-Observed) 'Death'
        $u = Get-KmcBannerById $d.world $s5 'Death world'
        if ([string]$u.lifeState -cne 'Dead') { throw 'S5 did not die finally (revived, or only at Death''s Door).' }
        if (!(Get-KmcBannerBool $u.banner 'dead source feature') -or (Get-KmcBannerBool $u.aura 'dead source aura') -or $u.effects.Count -ne 0) { throw 'S5 is not a dead Banner source without its aura.' }
        if (@($d.world | Where-Object { [string]$_.id -cne $s20 -and $_.effects.Count -eq 1 }).Count -eq 0) { throw 'The living source''s Banner did not survive the other source''s death.' }
        $frames = @(foreach ($n in @('removed','rejoinedOut','rejoinedIn','cleaned','death')) { Get-KmcBannerInt $b.ends.$n.frame "$n frame" })
        for ($k = 1; $k -lt $frames.Count; $k++) { if ($frames[$k] -le $frames[$k - 1]) { throw 'The ends are out of order.' } }
    }
    # Reported apart: whether the run really showed an inert leftover effect. Without one the outside measurement proves only the range.
    if ($failures.Count -eq 0) {
        $map = Get-Leftover
        $seenLeftover = @((Get-KmcBannerById $b.ends.rejoinedOut.world $s20Horse 'rejoined world').effects | Where-Object { Test-KmcBannerLeftover $map $s20Horse $_ }).Count
        $passed.Add($(if ($seenLeftover) { 'leftover effect observed inert' } else { 'leftover effect not observed (already removed natively)' }))
    }

    if ($failures.Count -ne 0) { throw ('Banner evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,($passed.ToArray()) }
}

# The Banner term of a Sprint 02 strike roll (Assert-KmcCavalierCombatFixtureEvidence calls this for every strike roll). A row written
# since the Banner carries recordVersion 2 and must carry its Banner evidence: the attacker's Banner effects with each source's Cavalier
# level and the conditions the Banner rules read (conscious, sleeping, unconscious, invisible, the attacker being the source or its
# ally), the attacker's blindness and See Invisibility, and the Banner's morale modifiers on the roll. The expectation is derived from
# them: on a charge roll that is not an attack of opportunity, one morale modifier per effect whose source is conscious and awake, an
# ally (or the attacker itself) the attacker can see (not blinded; an invisible source only by itself or with See Invisibility), valued
# at the Banner table for the source's level; nothing otherwise. A row without recordVersion predates the Banner: it must carry none of
# these fields and reads exactly as before (term 0). This checks the presence of the Banner term, not that it was the morale value
# applied: a stronger morale modifier can hide it (accepted for Sprint 02 rows; the Banner charge reader enforces the strictly highest).
# Returns the highest Banner value on the roll.
function Assert-KmcStrikeBannerTerm($Row, [string]$Label) {
    $names = @('bannerEffects','bannerBlind','bannerSeeInvisibility','banner')
    $fields = @(foreach ($name in $names) { if (Test-KmcBannerHas $Row $name) { $name } })
    if (!(Test-KmcBannerHas $Row 'recordVersion')) {
        if ($fields.Count -ne 0) { throw "$Label carries Banner evidence (" + ($fields -join ',') + ') without its record version.' }
        return 0L
    }
    if ((Get-KmcBannerInt $Row.recordVersion "$Label record version") -ne 2) { throw "$Label has an unknown record version." }
    if ($fields.Count -ne $names.Count) { throw "$Label (record version 2) lacks Banner evidence (has " + ($fields -join ',') + ')' }
    if ($Row.bannerEffects -isnot [array] -or $Row.banner -isnot [array]) { throw "$Label Banner evidence is not a list." }
    $roll = (Get-KmcBannerBool $Row.charge "$Label charge") -and !(Get-KmcBannerBool $Row.opportunity "$Label opportunity") -and !(Get-KmcBannerBool $Row.bannerBlind "$Label blind")
    $seeInvisible = Get-KmcBannerBool $Row.bannerSeeInvisibility "$Label See Invisibility"
    $expected = @(foreach ($e in @($Row.bannerEffects)) {
        if ($e.caster -isnot [string] -or [string]::IsNullOrWhiteSpace($e.caster)) { throw "$Label holds a Banner effect without a caster." }
        $value = Get-KmcBannerChargeValue (Get-KmcBannerInt $e.level "$Label Banner source level")
        $awake = (Get-KmcBannerBool $e.conscious "$Label source conscious") -and !(Get-KmcBannerBool $e.sleeping "$Label source sleeping") -and !(Get-KmcBannerBool $e.unconscious "$Label source unconscious")
        $self = Get-KmcBannerBool $e.self "$Label source is the attacker"
        $seen = $self -or !(Get-KmcBannerBool $e.invisible "$Label source invisible") -or $seeInvisible
        if ($roll -and $awake -and (Get-KmcBannerBool $e.ally "$Label source ally") -and $seen -and $value -gt 0) { "$($e.caster):$value" }
    }) | Sort-Object
    $actual = @(foreach ($m in @($Row.banner)) {
        if ([string]$m.descriptor -cne 'Morale') { throw "$Label holds a Banner modifier that is not morale." }
        "$($m.caster):$(Get-KmcBannerInt $m.value "$Label Banner value")"
    }) | Sort-Object
    if ((@($expected) -join '|') -cne (@($actual) -join '|')) { throw ("$Label Banner terms (" + (@($actual) -join ',') + ') differ from the expected (' + (@($expected) -join ',') + ').') }
    $applied = 0L; foreach ($m in @($Row.banner)) { $applied = [Math]::Max($applied, [long]$m.value) }
    return $applied
}

# cavalier-banner-charge. The Sprint 02 strike reader (Assert-KmcCavalierCombatFixtureEvidence) has already read the fixture, the
# mounted pair, the paid charge and its Pounce follow-ups. This reader attributes each recorded native charge roll's terms from their
# native sources and derives the expectations from the recorded membership and the Banner table at the source's level:
#   stock charge: the native charge buff's attack modifier, +2 on the charging unit's rolls while its charge buff lasts;
#   Cavalier's Charge: the Charge feature's native bonus source, +2 on the Cavalier's first charge roll only (level 3 and above);
#   Banner: one morale modifier from the source's Banner effect, +1 at level 6, exactly on charge rolls (never an attack of
#   opportunity) by a member who can see it; armour: 0 for the Cavalier (Cavalier's Charge), -2 for the ordinary ally.
function Get-KmcBannerChargeExpected($Row, [string]$Source, [long]$Level) {
    $member = @($Row.effects | Where-Object { [string]$_.caster -ceq $Source }).Count -eq 1
    if ((Get-KmcBannerBool $Row.charge 'roll charge') -and !(Get-KmcBannerBool $Row.opportunity 'roll opportunity') -and $member -and !(Get-KmcBannerBool $Row.blind 'roll blind')) {
        return (Get-KmcBannerChargeValue $Level)
    }
    return 0L
}

function Assert-KmcBannerChargeRoll($Row, [string]$Source, [long]$Level, [long]$Stock, [long]$Cavalier, [long]$Armor, [string]$Label) {
    foreach ($field in @('roll','attack','d20','attackBonus')) { $null = Get-KmcBannerInt $Row.$field "$Label $field" }
    if ($Row.stock -isnot [array] -or $Row.cavalier -isnot [array] -or $Row.banner -isnot [array] -or $Row.morale -isnot [array] -or $Row.bannerStats -isnot [array]) { throw "$Label lacks its recorded terms." }
    $stockSum = 0L; foreach ($v in @($Row.stock)) { $stockSum += Get-KmcBannerInt $v "$Label stock" }
    if ($Row.stock.Count -gt 1 -or $stockSum -ne $Stock) { throw "$Label stock charge term is +$stockSum, expected +$Stock." }
    $cc = 0L; foreach ($v in @($Row.cavalier)) { $cc += Get-KmcBannerInt $v "$Label Cavalier's Charge" }
    if ($Row.cavalier.Count -gt 1 -or $cc -ne $Cavalier) { throw "$Label Cavalier's Charge term is +$cc, expected +$Cavalier." }
    $expected = Get-KmcBannerChargeExpected $Row $Source $Level
    $banner = @($Row.banner)
    if ($expected -eq 0) { if ($banner.Count -ne 0) { throw "$Label carries a Banner modifier on a roll that is not a member's charge." } }
    else {
        if ($banner.Count -ne 1 -or (Get-KmcBannerInt $banner[0].value "$Label Banner value") -ne $expected -or [string]$banner[0].descriptor -cne 'Morale' -or
            [string]$banner[0].caster -cne $Source -or $banner[0].component -isnot [string] -or [string]::IsNullOrWhiteSpace($banner[0].component)) { throw "$Label Banner term differs from one morale +$expected from $Source." }
        # The Banner is the roll's strictly highest morale source, so its whole value is applied (native morale does not stack).
        $own = @($Row.morale | Where-Object { (Get-KmcBannerBool $_.banner "$Label morale origin") })
        if ($own.Count -ne 1 -or (Get-KmcBannerInt $own[0].value "$Label Banner morale") -ne $expected) { throw "$Label morale modifiers do not hold the Banner value once." }
        foreach ($m in @($Row.morale | Where-Object { !$_.banner })) {
            if ((Get-KmcBannerInt $m.value "$Label morale") -ge $expected) { throw "$Label holds another morale modifier (+$($m.value)) that absorbs the Banner." }
        }
    }
    if (@($Row.bannerStats | Where-Object { [string]$_ -cnotmatch '^AdditionalAttackBonus:Morale:\d+$' }).Count -ne 0 -or $Row.bannerStats.Count -ne $banner.Count) { throw "$Label holds a Banner modifier outside the roll's attack bonus." }
    if ((Get-KmcBannerInt $Row.ac "$Label armour") -ne $Armor) { throw "$Label charge armour is $($Row.ac), expected $Armor." }
    $n = @($Row.effects).Count
    if ((Get-KmcBannerInt $Row.listeners.save "$Label save listeners") -ne $n -or (Get-KmcBannerInt $Row.listeners.attack "$Label attack listeners") -ne $n) { throw "$Label holds a duplicate or missing Banner listener." }
    Assert-KmcBannerIcons $Row.effects $Label
    return [pscustomobject]@{ stock = $stockSum; cavalier = $cc; banner = $expected }
}

function Assert-KmcBannerChargeClean($Rows, [string]$Source, [string[]]$Ids, [string]$Label) {
    if ($Rows -isnot [array] -or (@($Rows | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne ((@($Ids) | Sort-Object) -join ',')) { throw "$Label does not cover the observed units." }
    foreach ($u in @($Rows)) {
        if ($u.bannerStats -isnot [array] -or $u.bannerStats.Count -ne 0) { throw "$Label $($u.id) keeps a Banner stat modifier (" + (@($u.bannerStats) -join ',') + ')' }
        if ((Get-KmcBannerInt $u.chargeBuff "$Label charge buff") -ne 0 -or (Get-KmcBannerInt $u.ac "$Label armour") -ne 0) { throw "$Label $($u.id) keeps a charge buff or its armour." }
        if (@($u.effects | Where-Object { [string]$_.caster -cne $Source }).Count -ne 0 -or @($u.effects).Count -gt 1) { throw "$Label $($u.id) holds a foreign or duplicate Banner effect." }
    }
    Assert-KmcBannerListeners $Rows $Label
}

function Assert-KmcCavalierBannerChargeEvidence($Request, $Cold, [switch]$PassThru) {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) {
        try { $null = & $Body; $passed.Add($Name) }
        catch { $failures.Add($Name + ': ' + $_.Exception.Message) }
    }
    $f = $Cold.combatFixture
    $c = $null; $s = $null
    try { $c = $f.bannerCharge; $s = $f.strike } catch { }
    $rider = [string]$f.rider; $horse = [string]$f.horse; $main = [string]$f.control
    $ids = [string[]]@($rider, $horse, $main)
    $level = 6L
    function Get-Part([string]$Part) { return ,@($c.rolls | Where-Object { [string]$_.part -ceq $Part }) }

    Step 'identity' {
        if ($Request.scenario -cne 'cavalier-banner-charge' -or $Request.runId -cnotin @('cav03-banner-charge-01','cav03-banner-charge-02') -or $f.runId -cne $Request.runId -or
            @($ids | Select-Object -Unique).Count -ne 3 -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Banner charge run or actors differ.' }
        if ($c.errors -isnot [array] -or $c.errors.Count -ne 0) { throw ('The Banner charge observer faulted: ' + (@($c.errors) -join ' | ')) }
    }
    Step 'source' {
        $o = $c.source
        if ([string]$o.id -cne $rider -or (Get-KmcBannerInt $o.cavalier 'source level') -ne $level -or !(Get-KmcBannerBool $o.banner 'source Banner') -or
            !(Get-KmcBannerBool $o.aura 'source aura') -or (Get-KmcBannerBool $o.greater 'source Greater Banner') -or !(Get-KmcBannerBool $o.conscious 'source conscious')) { throw 'The charging Cavalier is not a conscious level 6 Banner source.' }
        foreach ($set in @($c.areasBefore,$c.areasAfter)) {
            $live = @($set | Where-Object { $_.ended -is [bool] -and !$_.ended })
            if ($set -isnot [array] -or @($set | Where-Object { [string]$_.caster -cne $rider }).Count -ne 0 -or $live.Count -ne 1) { throw 'The Banner areas are not exactly the source''s one live area.' }
        }
    }
    Step 'before' {
        foreach ($u in @($c.before)) {
            if ($u.bannerStats -isnot [array] -or $u.bannerStats.Count -ne 0 -or (Get-KmcBannerInt $u.chargeBuff 'charge buff before') -ne 0) { throw "$($u.id) starts with a Banner stat modifier or a charge buff." }
        }
        Assert-KmcBannerListeners $c.before 'Before'
    }
    Step 'rolls' {
        $parts = @($c.rolls | ForEach-Object { [string]$_.part } | Sort-Object -Unique)
        if (@($parts | Where-Object { $_ -cnotin @('cavalier','ally') }).Count -ne 0) { throw ('Rolls outside the charges: ' + ($parts -join ',')) }
        if (@($c.rolls | Where-Object { [string]$_.target -cne [string]$f.foe.id }).Count -ne 0) { throw 'A recorded roll targets another unit.' }
    }
    Step 'Cavalier charge' {
        $rows = Get-Part 'cavalier'
        if ($rows.Count -lt 2 -or @($rows | Where-Object { [string]$_.actor -cne $rider }).Count -ne 0) { throw 'The Cavalier''s charge and its follow-ups are not the rider''s own rolls.' }
        # The strike's own rows carry the same Banner term (attributed there by Assert-KmcStrikeBannerTerm).
        for ($k = 0; $k -lt $rows.Count; $k++) {
            $strikeRow = @($s.rolls)[$k]
            if ((Assert-KmcStrikeBannerTerm $strikeRow "Strike roll $k") -ne (Get-KmcBannerChargeExpected $rows[$k] $rider $level)) { throw "Strike roll $k Banner term differs from the Banner record." }
        }
        if ((@($rows | ForEach-Object { [long]$_.roll }) -join ',') -cne (@($s.rolls | ForEach-Object { [long]$_.roll }) -join ',')) { throw 'The Banner rolls are not the strike''s own rolls.' }
        if (!(Get-KmcBannerBool $rows[0].charge 'first roll charge')) { throw 'The first roll is not a charge roll.' }
        if ((Get-KmcBannerInt $rows[0].chargeBuff 'first roll charge buff') -eq 0) { throw 'The first roll was made without the native charge buff.' }
        for ($k = 0; $k -lt $rows.Count; $k++) {
            # The stock term follows the native charge buff the roll was made under; Cavalier's Charge only on the first roll; the
            # Cavalier's charge armour is 0 throughout (Cavalier's Charge removes the stock -2, as the strike reader also requires).
            $stock = if ((Get-KmcBannerInt $rows[$k].chargeBuff "roll $k charge buff") -ne 0) { 2L } else { 0L }
            $r = Assert-KmcBannerChargeRoll $rows[$k] $rider $level $stock $(if ($k -eq 0) { 2L } else { 0L }) 0L "Cavalier roll $k"
            if ($k -eq 0 -and $r.banner -ne 1) { throw 'The Cavalier''s own Banner did not add +1 to its charge roll.' }
        }
    }
    Step 'ally charge' {
        $a = $c.ally
        $rows = Get-Part 'ally'
        if ($rows.Count -ne 1 -or [string]$rows[0].actor -cne $main -or [string]$a.result -cne 'Success' -or !(Get-KmcBannerBool $a.acted 'ally acted') -or
            $a.rolls -isnot [array] -or $a.rolls.Count -ne 1 -or [long]$a.rolls[0] -ne [long]$rows[0].roll) { throw 'The ordinary ally did not make exactly one successful charge roll.' }
        if ((Get-KmcBannerNumber $a.lane.sourceDistance 'lane source distance') -gt ($script:KmcBannerLimit - 2) -or !(Get-KmcBannerBool $a.before.range.inRange 'ally in range') -or
            !(Get-KmcBannerBool $a.before.range.los 'ally line of sight') -or !(Get-KmcBannerBool $a.before.range.ally 'ally') -or @($a.before.effects | Where-Object { [string]$_.caster -ceq $rider }).Count -ne 1) { throw 'The ordinary ally did not start inside the Banner.' }
        $r = Assert-KmcBannerChargeRoll $rows[0] $rider $level 2L 0L (-2L) 'Ally charge roll'
        if ($r.banner -ne 1 -or !(Get-KmcBannerBool $rows[0].charge 'ally roll charge')) { throw 'The ordinary ally''s charge roll did not carry the Banner.' }
        if ((Get-KmcBannerInt $a.handed 'ally charge buff') -eq 0 -or (Get-KmcBannerInt $a.terminalAC 'ally armour') -ne -2) { throw 'The ordinary ally''s charge armour was not the stock -2.' }
        Assert-KmcBannerChargeClean @($a.after) $rider @($main) 'Ally after'
        # No cancelled native charge is driven: the stock charge is an engage-unit ability the engine does not interrupt.
        if (Test-KmcBannerHas $c 'cancel') { throw 'A cancelled native charge was recorded, which this run does not drive.' }
    }
    # The roll is this command's: the stock Charge of the ordinary ally against the foe, one act of that very command, real travel, and
    # act and roll inside its click-to-terminal interval (same-frame steps allowed); the charge buff the roll was made under is the one
    # handed off at the end, gone at its expiry. A miss is a valid charge roll.
    Step 'ally command' {
        $a = $c.ally; $rows = Get-Part 'ally'; $foe = [string]$f.foe.id
        if ([string]$a.ability -cne $script:KmcStockChargeAbility) { throw "The ordinary ally used '$($a.ability)', not the stock Charge." }
        if ($a.acts -isnot [array] -or $a.acts.Count -ne 1) { throw "The charge command acted $(@($a.acts).Count) times, not once." }
        $act = $a.acts[0]
        if ([string]$act.actor -cne $main -or [string]$act.target -cne $foe) { throw 'The act is not the ordinary ally''s against the foe.' }
        if ((Get-KmcBannerInt $a.shell 'charge command') -eq 0 -or (Get-KmcBannerInt $act.command 'acting command') -ne [long]$a.shell) { throw 'The act belongs to another command.' }
        if ($rows.Count -ne 1 -or [string]$rows[0].actor -cne $main -or [string]$rows[0].target -cne $foe -or (Get-KmcBannerInt $rows[0].roll 'ally roll') -eq 0 -or (Get-KmcBannerInt $rows[0].attack 'ally attack') -eq 0) { throw 'The roll is not the ordinary ally''s own attack on the foe.' }
        if ((Get-KmcBannerNumber $a.travel 'charge travel') -lt 1 -or (Get-KmcBannerNumber $a.travel 'charge travel') -gt (Get-KmcBannerNumber $a.lane.targetDistance 'lane length')) { throw "The ordinary ally did not travel its lane ($($a.travel) m)." }
        $prior = [long]::MinValue
        foreach ($point in @(@('last Cavalier roll', (Get-Part 'cavalier')[-1].frame),@('start', $a.before.frame),@('click', $a.click),@('act', $act.frame),@('roll', $rows[0].frame),@('terminal', $a.terminal))) {
            $frame = Get-KmcBannerInt $point[1] "ally $($point[0]) frame"
            if ($frame -lt $prior) { throw "The ordinary charge's $($point[0]) (frame $frame) precedes the step before it ($prior)." }
            $prior = [Math]::Max($prior, $frame)
        }
        # The command's residual attack order is natively stopped once it is over, at no cost; nothing else was interrupted.
        $o = $a.order
        if ([string]$o.actor -cne $main -or [string]$o.target -cne $foe -or (Get-KmcBannerInt $o.command 'stopped command') -ne [long]$a.shell -or
            (Get-KmcBannerInt $o.frame 'stop frame') -lt [long]$a.terminal -or (Get-KmcBannerInt $o.frame 'stop frame') -gt (Get-KmcBannerInt $a.expiry 'buff expiry')) { throw 'The stopped order is not the finished charge''s.' }
        if ((Get-KmcBannerBool $o.stopped 'order stopped') -ne ($null -ne $o.before.manual) -or ($null -ne $o.before.manual -and [string]$o.before.manual -cne $foe) -or $null -ne $o.after.manual) { throw 'The ordinary ally kept an attack order after its charge.' }
        foreach ($state in @($o.before,$o.after)) { if (!(Get-KmcBannerBool $state.idle 'order idle') -or (Get-KmcBannerBool $state.hold 'order hold')) { throw 'The ordinary ally was not idle when its order was stopped.' } }
        foreach ($field in @('standard','move','swift','reactions')) { if ((Get-KmcBannerNumber $o.before.$field "order $field") -ne (Get-KmcBannerNumber $o.after.$field "order $field")) { throw "Stopping the order changed $field." } }
        $buff = Get-KmcBannerInt $a.handed 'ally charge buff'
        if ($buff -eq 0 -or (Get-KmcBannerInt $rows[0].chargeBuff 'roll charge buff') -ne $buff -or (Get-KmcBannerInt $a.before.chargeBuff 'buff before') -ne 0) { throw 'The roll was not made under the charge buff this command handed off.' }
        $last = @($c.cleanup | Where-Object { [string]$_.id -ceq $main })
        if ((Get-KmcBannerInt $a.expiry 'buff expiry') -le [long]$a.terminal -or (Get-KmcBannerInt $a.after.frame 'after frame') -lt [long]$a.expiry -or (Get-KmcBannerInt $a.after.chargeBuff 'buff after') -ne 0 -or
            $last.Count -ne 1 -or (Get-KmcBannerInt $last[0].frame 'cleanup frame') -lt [long]$a.after.frame) { throw 'The handed-off charge buff was not seen to expire before the cleanup.' }
    }
    # After the fixture's own native dismount: the same rider (the source, now on foot), Horse and main character, settled, all members of
    # the source's one area, one effect and one listener pair each, the rider's and Horse's saves and charge as the table says.
    Step 'dismounted' {
        if ($c.dismounted -isnot [array] -or $c.dismounted.Count -ne 1) { throw 'No observation after the dismount.' }
        $p = $c.dismounted[0]; $src = [string[]]@($rider); $m = $f.mounted
        if ([string]$p.name -cne 'dismounted' -or !(Get-KmcBannerBool $p.settle.settled 'dismounted settled') -or !(Get-KmcBannerBool $p.unpaired 'unpaired') -or !(Get-KmcBannerBool $m.dismounted 'native dismount')) { throw 'The observation is not a settled state of the dismounted pair.' }
        $prior = 0L
        foreach ($frame in @(@($c.cleanup | ForEach-Object { $_.frame }) + @($m.dismountFrame, $m.dismountedFrame, $p.frame))) { if ((Get-KmcBannerInt $frame 'dismount order') -lt $prior) { throw 'The observation does not follow the dismount.' }; $prior = [long]$frame }
        if ((@($p.units | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne (@($ids | Sort-Object) -join ',') -or (@($p.world | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne (@($ids | Sort-Object) -join ',')) { throw 'The observation does not cover the same three units.' }
        $s1 = Get-KmcBannerSource $p $rider
        if ($s1.level -ne $level -or !$s1.aura -or !$s1.conscious -or ((Get-KmcBannerMembers $p $rider) -join ',') -cne (@($ids | Sort-Object) -join ',')) { throw 'The dismounted source does not hold the rider, Horse and main character in its Banner.' }
        Assert-KmcBannerMembership $p $src
        Assert-KmcBannerAreaRange $p $src $ids
        Assert-KmcBannerForeign $p $src $ids 'Dismounted'
        Assert-KmcBannerListeners $p.world 'Dismounted'
        $live = @($c.areasAfter | Where-Object { !$_.ended })
        if ($live.Count -ne 1 -or [string]$p.areas[0].id -cne [string]$live[0].id) { throw 'The dismount replaced the source''s area.' }
        foreach ($row in @($p.units)) {
            foreach ($skipped in @('savesSkipped','attackSkipped')) { if (Test-KmcBannerHas $row $skipped) { throw "$($row.id) $skipped ($($row.$skipped))." } }
            foreach ($field in @('will','attack','hp','buffs')) { if ((Get-KmcBannerInt $row.before.$field "$field before") -ne (Get-KmcBannerInt $row.after.$field "$field after")) { throw "$($row.id) $field changed across the rules." } }
        }
        Assert-KmcBannerValues $p $src $main
        # The main character's own save bonuses are unknown; its charge term is the Banner's.
        $row = Get-KmcBannerUnitRow $p $main
        if ([long](Get-KmcBannerObserved $row).charge -ne [long](Get-KmcBannerAdjusted $row (Get-KmcBannerExpected (Get-KmcBannerActive $p $main $src))).charge) { throw 'The main character''s charge roll does not carry the dismounted source''s Banner.' }
    }
    Step 'cleanup' {
        Assert-KmcBannerChargeClean $c.cleanup $rider $ids 'Cleanup'
        foreach ($row in @($c.census)) { if ([string]$row.id -cnotin $ids -or @($row.effects | Where-Object { [string]$_.caster -cne $rider }).Count -ne 0) { throw "Census: $($row.id) holds a Banner effect outside the observed party or source." } }
    }

    if ($failures.Count -ne 0) { throw ('Banner charge evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,($passed.ToArray()) }
}
