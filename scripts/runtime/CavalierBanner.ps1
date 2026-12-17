. (Join-Path $PSScriptRoot 'CavalierControlEvidence.ps1')

# Cavalier Sprint 03B Banner reader (cavalier-banner-aura). The run reads the same foundation Manual as every combat fixture,
# branches at fixture step 1 and finishes through step 13: no foe, combat, Challenge cast, debit or mark. Every assertion reads
# the recorded evidence (combatFixture.banner). Each check runs on its own and every failure is reported together.
# Expectations are derived here from the recorded native facts (range, line of sight, ally, footprint, the sources' levels,
# features, aura and consciousness, the member's blindness) and the Banner tables, never from the product's code:
#   Banner (level 5): morale +2 on saves against fear and +1 on charge attack rolls, +1 each at 10, 15 and 20.
#   Greater Banner (level 14): morale +2 on saves against charm and compulsion.
#   Morale bonuses do not stack: a save or roll takes the single highest morale value among the active Banners.
#   A Banner benefits an ally in its area while the source is conscious (not asleep), the ally is not blinded and the source is
#   not invisible to it; never an attack of opportunity.

$script:KmcBannerPhaseNames = @('P1','P2','P3','P4','P4restored','P5','P5restored','P6out','P6back','P7')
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

function Get-KmcBannerBool($Value, [string]$Label) {
    if ($Value -isnot [bool]) { throw "$Label is not a boolean." }
    return $Value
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

# The members of a source's area: its allies in native range and line of sight while its aura exists.
function Get-KmcBannerMembers($Phase, [string]$Source) {
    $src = Get-KmcBannerSource $Phase $Source
    $rows = @($Phase.range | Where-Object { [string]$_.source -ceq $Source })
    if ($rows.Count -eq 0) { throw "Phase $($Phase.name) has no range rows from $Source." }
    $ids = foreach ($row in $rows) {
        $r = Get-KmcBannerRow $Phase $Source ([string]$row.id)
        if ($src.aura -and $r.ally -and $r.inRange -and $r.los) { [string]$r.id }
    }
    return ,([string[]]@($ids | Sort-Object -Unique))
}

# The sources whose Banner benefits the unit.
function Get-KmcBannerActive($Phase, [string]$Unit, [string[]]$Sources) {
    $active = foreach ($id in $Sources) {
        $src = Get-KmcBannerSource $Phase $id
        if ((Get-KmcBannerMembers $Phase $id) -cnotcontains $Unit) { continue }
        $row = Get-KmcBannerRow $Phase $id $Unit
        $self = $Unit -ceq $id
        if (!$src.conscious -or (!$self -and $row.blind) -or (!$self -and $src.invisible -and !$row.seeInvisibility)) { continue }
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

# Every unit but the main character, whose own descriptor bonuses (race, class) are unknown here: it is never in a Banner
# ('main outside') and its differences must stay the same in every phase ('main unchanged').
# The native area's own unit list against the native range helper: per source with an aura exactly one live area, holding exactly
# the observed units in range and line of sight, and every effect from that source naming that area.
function Assert-KmcBannerAreaRange($Phase, [string[]]$Sources, [string[]]$Observed) {
    if ($Phase.areas -isnot [array]) { throw 'The native areas are not recorded.' }
    foreach ($s in $Sources) {
        $src = Get-KmcBannerSource $Phase $s
        $areas = @($Phase.areas | Where-Object { [string]$_.caster -ceq $s -and $_.ended -is [bool] -and !$_.ended })
        if (!$src.aura) { if ($areas.Count -ne 0) { throw "$s has an area without its aura." }; continue }
        if ($areas.Count -ne 1) { throw "$s does not have exactly one live area." }
        $inside = @($areas[0].units | ForEach-Object { [string]$_ } | Where-Object { $Observed -ccontains $_ } | Sort-Object -Unique)
        $ranged = @($Phase.range | Where-Object { [string]$_.source -ceq $s -and $_.inRange -eq $true -and $_.los -eq $true } | ForEach-Object { [string]$_.id } | Sort-Object -Unique)
        if (($inside -join '|') -cne ($ranged -join '|')) { throw ("Area of $s holds (" + ($inside -join ',') + ') but the range helper gives (' + ($ranged -join ',') + ').') }
        foreach ($u in @($Phase.world)) {
            foreach ($e in @($u.effects | Where-Object { [string]$_.caster -ceq $s })) { if ([string]$e.area -cne [string]$areas[0].id) { throw "$($u.id) holds an effect from $s naming another area." } }
        }
    }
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

    Step 'identity' {
        if ($Request.scenario -cne 'cavalier-banner-aura' -or $Request.runId -cnotin @('cav03-banner-aura-01','cav03-banner-aura-02') -or $f.runId -cne $Request.runId -or
            $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
            $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
            $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Banner source, candidate or actor differs.' }
        $ids = @($f.rider,$f.horse,$f.control)
        if (@($ids | Select-Object -Unique).Count -ne 3 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Three distinct native identities required.' }
    }
    Step 'no combat' {
        foreach ($prop in @('foe','beforeCombat','afterCombat','beforeCommand','afterCommand','debits','events','command','markAfterRemoval','checkpoint','tactician')) {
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
    }
    Step 'guard' {
        foreach ($kind in @('save','attack','sleep')) {
            if ($b.guard.$kind -isnot [array] -or $b.guard.$kind.Count -ne 0) { throw ("A native handler with a lasting $kind effect blocked the measurement: " + (@($b.guard.$kind) -join ', ')) }
        }
        foreach ($p in @($b.phases)) {
            foreach ($row in @($p.units)) {
                foreach ($skipped in @('savesSkipped','attackSkipped')) { if ($null -ne $row.PSObject.Properties[$skipped]) { throw "Phase $($p.name): $($row.id) $skipped ($($row.$skipped))." } }
            }
        }
    }
    Step 'phases' {
        $names = @($b.phases | ForEach-Object { [string]$_.name })
        if (($names -join ',') -cne ($script:KmcBannerPhaseNames -join ',')) { throw "Phases are $($names -join ',')." }
        $observed = @($f.rider,$f.horse,$s5,$s5Horse,$s20,$s20Horse,$f.control) | Sort-Object
        foreach ($p in @($b.phases)) {
            if ($p.settle.settled -isnot [bool] -or !$p.settle.settled) { throw "Phase $($p.name) did not settle." }
            foreach ($set in @($p.world,$p.units)) {
                if ((@($set | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne ($observed -join ',')) { throw "Phase $($p.name) does not cover the seven observed units." }
            }
            foreach ($id in (Get-Sources)) { $null = Get-KmcBannerMembers $p $id }
        }
    }
    Step 'side effects' {
        foreach ($p in @($b.phases)) {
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
        foreach ($p in @($b.phases)) {
            foreach ($row in @($p.units)) {
                if ((Get-KmcBannerInt $row.saves.none.value 'unrelated save') -ne (Get-KmcBannerInt $row.will 'Will')) { throw "Phase $($p.name): $($row.id) gained a bonus on a save without a descriptor." }
            }
        }
    }
    Step 'placement P1' {
        $p = Get-KmcBannerPhase $b 'P1'
        $limit = $b.placement.limit
        if (!(Test-KmcBannerNumber $limit) -or [Math]::Abs([double]$limit - 18.288) -gt 0.01) { throw 'The recorded 60-foot limit is not 18.288 m.' }
        $members5 = Get-KmcBannerMembers $p $s5
        $members20 = Get-KmcBannerMembers $p $s20
        foreach ($edge in @(@($f.rider,1.5),@($f.horse,0.6))) {
            $row = Get-KmcBannerRow $p $s5 $edge[0]
            if (!(Test-KmcBannerNumber $row.distance) -or !(Test-KmcBannerNumber $row.corpulence)) { throw "Range of $($edge[0]) is unreadable." }
            $margin = [double]$limit + [double]$row.corpulence - [double]$row.distance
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
        Step "area range $phaseName" { Assert-KmcBannerAreaRange (Get-KmcBannerPhase $b $phaseName) (Get-Sources) ([string[]]@($f.rider,$f.horse,$s5,$s5Horse,$s20,$s20Horse,$f.control)) }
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
        if ([string[]]@($final.party) -cnotcontains $s5 -or [string[]]@($final.party) -cnotcontains $s20) { throw 'A hire left the party.' }
    }

    if ($failures.Count -ne 0) { throw ('Banner evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,($passed.ToArray()) }
}
