. (Join-Path $PSScriptRoot 'CavalierControlEvidence.ps1')

# Cavalier Sprint 03A Tactician reader (cavalier-tactician-share, cavalier-tactician-swift; the life run, cavalier-tactician-life, has its own
# reader below). The runs read the same
# foundation Manual as every combat fixture, branch at fixture step 1 and finish through step 13: no foe, combat,
# Challenge cast, debit or mark. Every assertion reads the recorded evidence (combatFixture.tactician). Each check
# runs on its own and every failure is reported together, so a failed action never hides an effect or a cleanup.
# Recipients are re-derived here from the recorded native facts of each range row, independently of the product's refusal.

$script:KmcTacticianStandardParent = 'f7b00160924a01a3b4abe63e91a3b2d4'
$script:KmcTacticianSwiftParent = '69cd01dcac2541e62de735eb8ae366b0'

function Test-KmcTacticianNumber($Value) {
    return (Test-KmcManifestJsonInteger $Value) -or $Value -is [double] -or $Value -is [decimal] -or $Value -is [single]
}

function Get-KmcTacticianInt($Value, [string]$Label) {
    if (!(Test-KmcManifestJsonInteger $Value)) { throw "$Label is not an integer." }
    return [long]$Value
}

function Get-KmcTacticianFeatGuid([string]$Entry) { return $Entry.Split('/')[0] }

# The ids of the units in a snapshot (a world or an every-unit share list) holding a share whose caster is $Caster.
function Get-KmcTacticianShareSet($World, [string]$Caster) {
    if ($World -isnot [array]) { throw 'Snapshot is not an array.' }
    $ids = foreach ($unit in $World) {
        if ($unit.shares -isnot [array]) { throw 'Unit shares are not an array.' }
        if (@($unit.shares | Where-Object { [string]$_.caster -ceq $Caster }).Count -gt 0) { [string]$unit.id }
    }
    return ,([string[]]@($ids | Sort-Object -Unique))
}

# Per unit, the sorted casters of its shares (the share count and sources, independent of the remaining time).
function Get-KmcTacticianSources($Every) {
    if ($Every -isnot [array]) { throw 'Every-unit share list is not an array.' }
    return ((@($Every | Sort-Object { [string]$_.id } | ForEach-Object { [string]$_.id + '=' + (@($_.shares | ForEach-Object { [string]$_.caster } | Sort-Object) -join ',') })) -join '|')
}

# Admitted iff not the caster, an ally, conscious, not blind, the caster not hidden from it, in native range and in line of sight.
function Get-KmcTacticianDerived($Range) {
    if ($Range -isnot [array] -or $Range.Count -eq 0) { throw 'Range is not a non-empty array.' }
    $ids = foreach ($row in $Range) {
        foreach ($field in @('isCaster','ally','conscious','blind','casterHidden','inRange','los')) {
            if ($row.$field -isnot [bool]) { throw "Range row $($row.id) lacks $field." }
        }
        if (!$row.isCaster -and $row.ally -and $row.conscious -and !$row.blind -and !$row.casterHidden -and $row.inRange -and $row.los) { [string]$row.id }
    }
    return ,([string[]]@($ids | Sort-Object -Unique))
}

# The product's refusal is "None" exactly for the derived set, and the range names the caster once.
function Assert-KmcTacticianRefusals($Range, [string]$Caster) {
    $derived = Get-KmcTacticianDerived $Range
    $casterRows = @($Range | Where-Object { $_.isCaster })
    if ($casterRows.Count -ne 1 -or [string]$casterRows[0].id -cne $Caster) { throw 'Range does not name the caster exactly once.' }
    $wrong = @($Range | Where-Object { ([string]$_.refusal -ceq 'None') -ne ($derived -ccontains [string]$_.id) } | ForEach-Object { "$($_.id)=$($_.refusal)" })
    if ($wrong.Count -ne 0) { throw ('Product refusal differs from the derived admission: ' + ($wrong -join ', ')) }
}

function Assert-KmcTacticianDurations($Every, [string]$Caster, [double]$Low, [double]$High, [string]$Feat) {
    foreach ($unit in @($Every)) {
        foreach ($s in @($unit.shares | Where-Object { [string]$_.caster -ceq $Caster })) {
            if (!(Test-KmcTacticianNumber $s.remaining) -or [double]$s.remaining -lt $Low -or [double]$s.remaining -gt $High -or
                ($Feat -and [string]$s.feat -cne $Feat)) { throw "Share from $Caster on $($unit.id) is not $Low-$High s of the pick." }
        }
    }
}

function Get-KmcTacticianUnit($World, [string]$Id) {
    $match = @($World | Where-Object { [string]$_.id -ceq $Id })
    if ($match.Count -ne 1) { throw "World snapshot does not hold exactly one $Id." }
    return $match[0]
}

function Test-KmcTacticianHasFeat($Unit, [string]$Guid) {
    if ($Unit.feats -isnot [array]) { throw 'Unit feats are not an array.' }
    return @($Unit.feats | Where-Object { (Get-KmcTacticianFeatGuid ([string]$_)) -ceq $Guid }).Count -gt 0
}

function Get-KmcTacticianFeatEntry($Unit, [string]$Guid) {
    $match = @($Unit.feats | Where-Object { (Get-KmcTacticianFeatGuid ([string]$_)) -ceq $Guid })
    if ($match.Count -ne 1) { throw "Unit $($Unit.id) does not list the feat exactly once." }
    return [string]$match[0]
}

function Get-KmcTacticianCarriers($Unit) { return @($Unit.shares | Where-Object { $_.carries -is [bool] -and $_.carries }).Count }

function Test-KmcTacticianSameSet([string[]]$A, [string[]]$B) {
    return ($A -join '|') -ceq ($B -join '|')
}

# Variant entries are every visible entry other than the two parents.
function Get-KmcTacticianVariants($Record) {
    if ($Record.visible -isnot [array]) { throw 'Visible abilities are not an array.' }
    return ,@($Record.visible | Where-Object { ([string]$_).Split(':')[0] -cnotin @($script:KmcTacticianStandardParent,$script:KmcTacticianSwiftParent) })
}

# The mounted-control owners at the finish: the foundation owner and every Tactician hire (each a Cavalier with its own KMC Horse).
# Life: the second hire is retrained into Fighter at the end (its native rebuild releases the Horse), so once the recorded respec has
# started it owns no Horse and is not a mounted-control owner; the life reader checks the retrained state and the Horse's fate.
function Get-KmcTacticianControlOwners($Request, $Holder) {
    $t = $Holder.combatFixture.tactician
    $hires = if ($Request.scenario -ceq 'cavalier-tactician-share') { @($t.hire0[0].id,$t.hire1[0].id) }
        elseif ($Request.scenario -ceq 'cavalier-tactician-life') {
            $respec = $t.PSObject.Properties['respec']
            $retrained = $null -ne $respec -and $null -ne $respec.Value -and $null -ne $respec.Value.PSObject.Properties['started'] -and $respec.Value.started -is [bool] -and $respec.Value.started
            if ($retrained) { @($t.hire0[0].id) } else { @($t.hire0[0].id,$t.hire1[0].id) } }
        elseif ($Request.scenario -ceq 'cavalier-tactician-swift') { @($t.hire0[0].id) } else { throw 'Not a Tactician scenario.' }
    $ids = @([string]$Holder.owner.id) + @($hires | ForEach-Object { [string]$_ })
    if ($Holder.owner.id -cne $Holder.combatFixture.rider -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -ne 0 -or
        @($ids | Select-Object -Unique).Count -ne $ids.Count) { throw 'Tactician control owners are not distinct native identities.' }
    $ids
}

function Assert-KmcCavalierTacticianEvidence($Request, $Cold, [switch]$PassThru) {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) {
        try { $null = & $Body; $passed.Add($Name) }
        catch { $failures.Add($Name + ': ' + $_.Exception.Message) }
    }
    $share = $Request.scenario -ceq 'cavalier-tactician-share'
    $swift = $Request.scenario -ceq 'cavalier-tactician-swift'
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    $t = $f.tactician

    Step 'identity' {
        $allowed = if ($share) { @('cav03-tactician-share-01','cav03-tactician-share-02','cav03-tactician-share-03','cav03-tactician-share-04') } elseif ($swift) { @('cav03-tactician-swift-01','cav03-tactician-swift-02') } else { @() }
        if ($Request.runId -cnotin $allowed -or $f.runId -cne $Request.runId -or $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or
            $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
            $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
            $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Tactician source, candidate or actor differs.' }
        $ids = @($f.rider,$f.horse,$f.control)
        if (@($ids | Select-Object -Unique).Count -ne 3 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Three distinct native identities required.' }
    }
    Step 'no combat' {
        foreach ($prop in @('foe','beforeCombat','afterCombat','beforeCommand','afterCommand','debits','events','command','markAfterRemoval','checkpoint')) {
            if ($null -ne $f.PSObject.Properties[$prop]) { throw "Tactician run recorded Challenge combat evidence ($prop)." }
        }
        if (@($f.levels).Count -ne 0) { throw 'The foundation owner was levelled.' }
        if ((Get-KmcTacticianInt $f.initialChallenge.marks 'initial marks') -ne 0 -or (Get-KmcTacticianInt $f.stage 'stage') -ne 13) { throw 'Tactician run did not finish through its own step without a mark.' }
    }
    Step 'control identity' {
        if ($f.controlBefore.feature -isnot [bool] -or $f.controlBefore.feature) { throw 'The control holds Challenge.' }
        foreach ($control in @($f.controlIdentityBefore,$f.controlIdentityAfter)) {
            if ($control.id -cne $f.control -or $control.featureIdentities -isnot [array] -or $control.features -isnot [array] -or
                $control.featureCount -ne $control.featureIdentities.Count -or $control.featureCount -ne $control.features.Count -or
                $control.hasPet -isnot [bool] -or $control.hasPet -or (Get-KmcTacticianInt $control.cavalierLevel 'control Cavalier level') -ne 0) { throw 'Ordinary control identity is incomplete.' }
        }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'Full ordinary control identity changed.' }
    }
    Step 'cleanup' {
        if ($f.cleanup.errors -isnot [array] -or $f.cleanup.errors.Count -ne 0 -or $f.cleanup.pauseRestored -isnot [bool] -or !$f.cleanup.pauseRestored) { throw 'Fixture cleanup faulted or left the pause changed.' }
    }
    Step 'restored' {
        if ($t.aiRestored -isnot [bool] -or !$t.aiRestored -or $t.autoLevelRestored -isnot [bool] -or !$t.autoLevelRestored) { throw 'AI or auto-level was not restored.' }
    }
    Step 'withdrawn exact' {
        if ($t.withdrawnExact -isnot [bool] -or !$t.withdrawnExact) { throw 'The private publication was not withdrawn exactly.' }
    }
    Step 'older checkpoint' {
        $o = $t.olderCheckpoint
        if ($o.id -cne $f.rider -or (Get-KmcTacticianInt $o.cavalier 'older Cavalier level') -ne 1 -or $o.tactician -isnot [bool] -or $o.tactician -or
            $o.picks -isnot [array] -or $o.picks.Count -ne 0) { throw 'The pre-Sprint-03 owner received a retroactive Tactician.' }
    }

    if ($share) {
        $a = $null; $b = $null; $guid = $null; $castSet = $null; $setB = $null
        try { $a = [string]$t.hire0[0].id; $b = [string]$t.hire1[0].id; $guid = Get-KmcTacticianFeatGuid ([string]$t.feat) } catch { }
        try { $castSet = Get-KmcTacticianDerived $t.range } catch { }
        try { $setB = Get-KmcTacticianDerived $t.second.range } catch { }
        # The derived recipient sets, guarded: an unreadable range or identity fails each check that needs it.
        function Get-CastSet { if ($null -eq $castSet -or [string]::IsNullOrEmpty($a) -or [string]::IsNullOrEmpty($guid)) { throw 'The range, hire or feat is unreadable.' }; return ,$castSet }
        function Get-SetB { if ($null -eq $setB -or [string]::IsNullOrEmpty($b) -or [string]::IsNullOrEmpty($guid)) { throw 'The second range, hire or feat is unreadable.' }; return ,$setB }
        Step 'share hires' {
            foreach ($levels in @($t.hire0,$t.hire1)) {
                if ($levels -isnot [array] -or $levels.Count -ne 1) { throw 'Each hire has exactly one level record.' }
                $r = $levels[0]
                if ((Get-KmcTacticianInt $r.cavalier 'hire Cavalier level') -ne 1 -or $r.tactician -isnot [bool] -or !$r.tactician -or $r.greater -isnot [bool] -or $r.greater -or
                    $r.picks -isnot [array] -or $r.picks.Count -ne 1 -or [string]$r.picks[0] -cnotmatch '^1:[0-9a-f]{32}$' -or
                    (Get-KmcTacticianInt $r.poolMax 'pool maximum') -ne 1 -or (Get-KmcTacticianInt $r.pool 'pool') -ne 1) { throw 'A hire is not an L1 Tactician with one pick and one use.' }
                if (@($r.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -ne 1) { throw 'The standard parent is not shown.' }
                $variants = Get-KmcTacticianVariants $r
                if ($variants.Count -ne 1 -or ([string]$variants[0]) -cnotlike '*:castable') { throw 'A hire does not show exactly one castable variant.' }
            }
        }
        Step 'share pick' {
            $pickA = ([string]$t.hire0[0].picks[0]).Split(':')[1]
            $pickB = ([string]$t.hire1[0].picks[0]).Split(':')[1]
            if ($pickA -cne $pickB -or !([string]$t.feat).StartsWith($pickA + '/', [StringComparison]::Ordinal)) { throw 'The hires do not share the recorded pick.' }
            $ids = @($f.rider,$f.horse,$f.control,[string]$t.hire0[0].id,[string]$t.hire1[0].id)
            if (@($ids | Select-Object -Unique).Count -ne 5 -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Hire identities are not distinct.' }
        }
        Step 'share cast action' {
            $c = $t.cast
            if ($c.available -isnot [bool] -or !$c.available -or $c.visible -isnot [bool] -or !$c.visible -or $c.commandAction -cne 'Standard' -or
                $c.acted -isnot [bool] -or !$c.acted -or $c.finished -isnot [bool] -or !$c.finished -or $c.before.id -cne $a) { throw 'The paid standard cast did not act.' }
            $before = Get-KmcTacticianInt $c.before.pool 'pool before'
            $after = Get-KmcTacticianInt $c.after.pool 'pool after'
            if ($after -ne $before - 1 -or $after -ne 0) { throw 'The cast did not spend exactly its one use.' }
        }
        Step 'share product refusal' {
            Assert-KmcTacticianRefusals $t.range $a
            $world = @($t.cast.world | ForEach-Object { [string]$_.id } | Sort-Object)
            $ranged = @($t.range | ForEach-Object { [string]$_.id } | Sort-Object)
            if (!(Test-KmcTacticianSameSet $world $ranged)) { throw 'Range does not cover every observed unit.' }
        }
        Step 'share recipients' {
            if ((Get-CastSet).Count -eq 0) { throw 'No unit is admitted.' }
            if (@($t.cast.everyBefore | Where-Object { @($_.shares | Where-Object { [string]$_.caster -ceq $a }).Count -gt 0 }).Count -ne 0) { throw 'A share from the caster existed before the cast.' }
            $actual = Get-KmcTacticianShareSet $t.cast.everyAfter $a
            if (!(Test-KmcTacticianSameSet $actual (Get-CastSet))) { throw ('Recipients in the area (' + ($actual -join ',') + ') differ from the derived set (' + ((Get-CastSet) -join ',') + ').') }
        }
        Step 'share duration' {
            $null = Get-CastSet
            Assert-KmcTacticianDurations $t.cast.everyAfter $a 15 18.5 $guid
        }
        Step 'share new holders' {
            foreach ($id in (Get-CastSet)) {
                $prior = Get-KmcTacticianUnit $t.beforeShare $id
                if (Test-KmcTacticianHasFeat $prior $guid) { continue }
                $now = Get-KmcTacticianUnit $t.cast.world $id
                if (!(Test-KmcTacticianHasFeat $now $guid) -or (Get-KmcTacticianCarriers $now) -ne 1) { throw "Recipient $id does not carry the feat once." }
            }
        }
        Step 'share permanent owner' {
            if (!(Test-KmcTacticianHasFeat (Get-KmcTacticianUnit $t.beforeShare $b) $guid)) { throw 'The second hire is not pre-trained.' }
            foreach ($id in (Get-CastSet)) {
                $prior = Get-KmcTacticianUnit $t.beforeShare $id
                if (!(Test-KmcTacticianHasFeat $prior $guid)) { continue }
                $now = Get-KmcTacticianUnit $t.cast.world $id
                if (@($now.shares | Where-Object { [string]$_.caster -ceq $a -and ($_.carries -isnot [bool] -or $_.carries) }).Count -ne 0 -or
                    (Get-KmcTacticianFeatEntry $now $guid) -cne (Get-KmcTacticianFeatEntry $prior $guid)) { throw "Permanent owner $id carries or replaced its feat." }
            }
        }
        Step 'share movement' {
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $t.everyAfterMovement $a) (Get-CastSet)) -or
                !(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $t.afterMovement $a) (Get-KmcTacticianShareSet $t.cast.world $a))) { throw 'Movement changed the recipients.' }
            $left = 0; $entered = 0
            foreach ($row in @($t.range)) {
                $next = @($t.rangeAfterMovement | Where-Object { [string]$_.id -ceq [string]$row.id })
                if ($next.Count -ne 1 -or $row.inRange -isnot [bool] -or $next[0].inRange -isnot [bool]) { throw "Range after movement lacks $($row.id)." }
                if ($row.inRange -and !$next[0].inRange) { $left++ }
                if (!$row.inRange -and $next[0].inRange) { $entered++ }
            }
            if ($left -lt 1 -or $entered -lt 1) { throw 'No leaver and entrant crossed the boundary.' }
        }
        Step 'share pause' {
            $p = $t.pause
            if ($p.held -isnot [bool] -or !$p.held -or !(Test-KmcTacticianNumber $p.gameSecondsBefore) -or !(Test-KmcTacticianNumber $p.gameSecondsAfter) -or
                [double]$p.gameSecondsAfter -ne [double]$p.gameSecondsBefore) { throw 'Game time passed or the pause was not held.' }
            $before = @($p.before); $after = @($p.after)
            if ($before.Count -eq 0 -or $before.Count -ne $after.Count) { throw 'Pause snapshots differ in size.' }
            foreach ($unit in $before) {
                $other = Get-KmcTacticianUnit $after ([string]$unit.id)
                $x = (@($unit.shares | ForEach-Object { [string]$_.caster + '=' + [double]$_.remaining }) -join '|')
                $y = (@($other.shares | ForEach-Object { [string]$_.caster + '=' + [double]$_.remaining }) -join '|')
                if ($x -cne $y) { throw "Time passed on $($unit.id) while paused." }
            }
        }
        Step 'share refused' {
            $r = $t.refused
            if ($r.available -isnot [bool] -or $r.available -or $r.before.id -cne $a -or $r.finished -isnot [bool]) { throw 'The cast without a use was available.' }
            # Native: UnitUseAbility.OnAction returns Fail for an unavailable spell and the command finishes. A command that had to be
            # interrupted shows nothing was spent, not that the game refused it, so it is inconclusive (a failure here).
            if (!$r.finished) { throw 'The refused cast never finished (interrupted: inconclusive).' }
            if ([string]$r.result -cne 'Fail') { throw "The refused cast finished with $($r.result), not the native Fail." }
            $before = Get-KmcTacticianInt $r.before.pool 'refused pool before'
            if ($before -ne 0 -or (Get-KmcTacticianInt $r.after.pool 'refused pool after') -ne $before) { throw 'The refused cast changed the pool.' }
            if ((Get-KmcTacticianSources $r.everyAfter) -cne (Get-KmcTacticianSources $r.everyBefore)) { throw 'The refused cast changed a share somewhere.' }
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $r.everyAfter $a) (Get-CastSet))) { throw 'The earlier share did not stay.' }
        }
        Step 'share second action' {
            $s = $t.second
            if ($s.before.id -cne $b -or $s.acted -isnot [bool] -or !$s.acted -or $s.finished -isnot [bool] -or !$s.finished -or
                (Get-KmcTacticianInt $s.before.pool 'second pool before') -ne 1 -or (Get-KmcTacticianInt $s.after.pool 'second pool after') -ne 0) { throw 'The second source did not spend its use.' }
        }
        Step 'share second refusal' { Assert-KmcTacticianRefusals $t.second.range $b }
        Step 'share second recipients' {
            if ((Get-SetB).Count -eq 0) { throw 'No unit is admitted to the second source.' }
            $actual = Get-KmcTacticianShareSet $t.second.everyAfter $b
            if (!(Test-KmcTacticianSameSet $actual (Get-SetB))) { throw ('Second recipients (' + ($actual -join ',') + ') differ from the derived set (' + ((Get-SetB) -join ',') + ').') }
            Assert-KmcTacticianDurations $t.second.everyAfter $b 15 18.5 $guid
        }
        Step 'share second keeps first' {
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $t.second.everyAfter $a) (Get-CastSet))) { throw "The second cast changed the first source's recipients." }
        }
        Step 'share second world' {
            foreach ($unit in @($t.second.world)) {
                if (@($unit.feats | Where-Object { (Get-KmcTacticianFeatGuid ([string]$_)) -ceq $guid }).Count -gt 1) { throw "$($unit.id) holds the feat twice." }
                $fromA = @($unit.shares | Where-Object { [string]$_.caster -ceq $a }).Count
                $fromB = @($unit.shares | Where-Object { [string]$_.caster -ceq $b }).Count
                if ($fromA -gt 0 -and $fromB -gt 0 -and (Get-KmcTacticianCarriers $unit) -ne 1) { throw "$($unit.id) has two sources but not exactly one carrier." }
            }
        }
        Step 'share expiries' {
            if ($t.expiries -isnot [array] -or $t.expiries.Count -lt 2) { throw 'Fewer than two expiry states were observed.' }
            $previous = $null
            foreach ($e in $t.expiries) {
                if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -le $previous)) { throw 'Expiries are not strictly ordered by game time.' }
                $previous = [double]$e.gameSeconds
            }
            $firstGone = @($t.expiries | Where-Object { (Get-KmcTacticianShareSet $_.world $a).Count -eq 0 } | Select-Object -First 1)
            if ($firstGone.Count -ne 1) { throw "The first source's share never expired." }
            $world = $firstGone[0].world
            foreach ($id in (Get-SetB)) {
                $unit = @($world | Where-Object { [string]$_.id -ceq $id })
                if ($unit.Count -eq 0) { continue }
                if (@($unit[0].shares | Where-Object { [string]$_.caster -ceq $b }).Count -eq 0) { throw "The second source's share on $id ended with the first." }
                if (Test-KmcTacticianHasFeat (Get-KmcTacticianUnit $t.beforeShare $id) $guid) { continue }
                if (!(Test-KmcTacticianHasFeat $unit[0] $guid) -or (Get-KmcTacticianCarriers $unit[0]) -ne 1) { throw "The carried fact on $id was lost at the first expiry." }
            }
        }
        Step 'share final' {
            if ($t.everyFinal -isnot [array] -or $t.everyFinal.Count -ne 0) { throw 'A share remains somewhere in the area.' }
            foreach ($unit in @($t.final)) {
                if ($unit.shares -isnot [array] -or $unit.shares.Count -ne 0) { throw "$($unit.id) still holds a share." }
                $prior = Get-KmcTacticianUnit $t.beforeShare ([string]$unit.id)
                if (!(Test-KmcTacticianHasFeat $prior $guid) -and (Test-KmcTacticianHasFeat $unit $guid)) { throw "$($unit.id) kept the temporary feat." }
            }
            if (@($t.final).Count -ne @($t.beforeShare).Count) { throw 'Final snapshot lost a unit.' }
            foreach ($id in @($a,$b)) {
                if ((Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $t.final $id) $guid) -cne (Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $t.beforeShare $id) $guid)) { throw "Hire $id lost or replaced its own feat." }
            }
        }
    }

    if ($swift) {
        $records = $t.hire0
        Step 'swift records' {
            if ($records -isnot [array] -or $records.Count -ne 20) { throw 'The hire does not have twenty level records.' }
        }
        $ok = $records -is [array] -and $records.Count -eq 20
        if ($ok) {
            for ($i = 0; $i -lt 20; $i++) {
                $r = $records[$i]; $L = $i + 1; $prev = if ($i -gt 0) { $records[$i - 1] } else { $null }
                Step "swift level $L" {
                    if ((Get-KmcTacticianInt $r.character 'character level') -ne $L -or (Get-KmcTacticianInt $r.cavalier 'Cavalier level') -ne $L) { throw 'Level record out of order.' }
                    if ((Get-KmcTacticianInt $r.poolMax 'pool maximum') -ne 1 + [Math]::Floor($L / 5)) { throw "Pool maximum $($r.poolMax)." }
                    foreach ($flag in @(@('tactician',$true),@('greater',($L -ge 9)),@('master',($L -ge 17)))) {
                        if ($r.($flag[0]) -isnot [bool] -or $r.($flag[0]) -ne $flag[1]) { throw "$($flag[0]) is not $($flag[1])." }
                    }
                    $expected = if ($L -lt 9) { 1 } elseif ($L -lt 17) { 2 } else { 3 }
                    if ($r.picks -isnot [array] -or $r.picks.Count -ne $expected -or @($r.picks | Where-Object { [string]$_ -cnotmatch '^\d+:[0-9a-f]{32}$' }).Count -ne 0 -or
                        @($r.picks | ForEach-Object { ([string]$_).Split(':')[1] } | Select-Object -Unique).Count -ne $expected) { throw "Expected $expected distinct picks." }
                    if ($null -ne $prev -and @($prev.picks | Where-Object { [string]$_ -cnotin @($r.picks) }).Count -ne 0) { throw 'An earlier pick was lost.' }
                    $standard = @($r.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -eq 1
                    $swiftForm = @($r.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianSwiftParent):shown" }).Count -eq 1
                    if ($standard -ne ($L -lt 9) -or $swiftForm -ne ($L -ge 9)) { throw 'The shown form is wrong.' }
                    $castable = @((Get-KmcTacticianVariants $r) | Where-Object { [string]$_ -clike '*:castable' }).Count
                    if ((Get-KmcTacticianInt $r.pool 'pool') -gt 0) { if ($castable -ne $expected) { throw "Castable variants $castable." } }
                    elseif ($castable -ne 0) { throw 'A variant is castable with an empty pool.' }
                }
            }
            foreach ($edge in @(@(4,5),@(9,10),@(14,15),@(19,20))) {
                $from = $records[$edge[0] - 1]; $to = $records[$edge[1] - 1]
                Step "swift pool $($edge[0])->$($edge[1])" {
                    if ((Get-KmcTacticianInt $to.poolMax 'to') -ne (Get-KmcTacticianInt $from.poolMax 'from') + 1) { throw 'The pool did not grow by one.' }
                }
            }
            Step 'swift form 8->9' {
                $from = $records[7]; $to = $records[8]
                if (@($from.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -ne 1 -or
                    @($to.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianSwiftParent):shown" }).Count -ne 1 -or
                    @($to.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -ne 0) { throw 'The standard form did not give way to the swift form.' }
            }
        }
        $a = $null; $guid = $null; $swiftSet = $null
        try { $a = [string]$records[19].id } catch { }
        try { $guid = ([string]@($records[19].picks | Where-Object { ([string]$_).StartsWith('17:', [StringComparison]::Ordinal) })[0]).Split(':')[1] } catch { }
        try { $swiftSet = Get-KmcTacticianDerived $t.range } catch { }
        function Get-SwiftSet { if ($null -eq $swiftSet -or [string]::IsNullOrEmpty($a) -or [string]::IsNullOrEmpty($guid)) { throw 'The range, hire or level-17 pick is unreadable.' }; return ,$swiftSet }
        # The pool before the rest is recorded in the check's own name.
        $poolBefore = '?'
        try { $poolBefore = [string](Get-KmcTacticianInt $t.rest.poolBefore 'rest pool before') } catch { }
        Step "swift rest (pool before $poolBefore)" {
            if ((Get-KmcTacticianInt $t.rest.poolBefore 'rest pool before') -lt 0 -or (Get-KmcTacticianInt $t.rest.poolAfter 'rest pool after') -ne 5) { throw 'The native rest did not fill the five uses.' }
        }
        Step 'swift cast' {
            $c = $t.cast
            if ($c.commandAction -cne 'Swift' -or $c.acted -isnot [bool] -or !$c.acted -or $c.available -isnot [bool] -or !$c.available -or $c.before.id -cne $a) { throw 'The swift cast did not act.' }
            $before = Get-KmcTacticianInt $c.before.pool 'pool before'
            if ($before -ne 5 -or (Get-KmcTacticianInt $c.after.pool 'pool after') -ne $before - 1) { throw 'The swift cast did not spend one of five uses.' }
        }
        Step 'swift product refusal' { Assert-KmcTacticianRefusals $t.range $a }
        Step 'swift recipients' {
            if ((Get-SwiftSet).Count -eq 0) { throw 'No unit is admitted.' }
            $actual = Get-KmcTacticianShareSet $t.cast.everyAfter $a
            if (!(Test-KmcTacticianSameSet $actual (Get-SwiftSet))) { throw ('Recipients in the area (' + ($actual -join ',') + ') differ from the derived set (' + ((Get-SwiftSet) -join ',') + ').') }
            Assert-KmcTacticianDurations $t.cast.everyAfter $a 75 78.5 $guid
        }
        Step 'swift recipient' {
            $null = Get-SwiftSet
            $u = $t.cast.recipient
            if ($u.id -cne $f.rider) { throw 'The recipient is not the foundation owner.' }
            $shares = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
            if ($shares.Count -ne 1 -or [string]$shares[0].feat -cne $guid -or !(Test-KmcTacticianNumber $shares[0].remaining) -or
                [double]$shares[0].remaining -lt 75 -or [double]$shares[0].remaining -gt 78.5 -or !(Test-KmcTacticianHasFeat $u $guid)) { throw 'The recipient does not hold thirteen rounds of the feat.' }
        }
        Step 'swift final' {
            $null = Get-SwiftSet
            if ($t.everyFinal -isnot [array] -or $t.everyFinal.Count -ne 0) { throw 'A share remains somewhere in the area.' }
            if (@($t.final).Count -eq 0) { throw 'No final snapshot.' }
            foreach ($unit in @($t.final)) { if ($unit.shares -isnot [array] -or $unit.shares.Count -ne 0) { throw "$($unit.id) still holds a share." } }
            if (!(Test-KmcTacticianHasFeat $t.olderCheckpoint $guid) -and (Test-KmcTacticianHasFeat (Get-KmcTacticianUnit $t.final $f.rider) $guid)) { throw 'The untrained recipient kept the feat.' }
            if ($null -eq $t.beforeShare -or @($t.beforeShare).Count -eq 0) { throw 'No pre-cast snapshot.' }
            $swiftIds = Get-SwiftSet
            foreach ($id in $swiftIds) {
                $pre = Get-KmcTacticianUnit $t.beforeShare $id
                $post = Get-KmcTacticianUnit $t.final $id
                if ($null -eq $pre -or $null -eq $post) { throw "Recipient $id is missing from the snapshots." }
                if (!(Test-KmcTacticianHasFeat $pre $guid) -and (Test-KmcTacticianHasFeat $post $guid)) { throw "Recipient $id kept the temporary feat." }
            }
            $previous = $null
            foreach ($e in @($t.expiries)) {
                if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -le $previous)) { throw 'Expiries are not strictly ordered by game time.' }
                $previous = [double]$e.gameSeconds
            }
        }
    }

    if (!$share -and !$swift) { $failures.Add('scenario: not a Tactician scenario') }
    if ($failures.Count -ne 0) { throw ('Tactician evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,($passed.ToArray()) }
}

# Cavalier Sprint 03A life reader (cavalier-tactician-life). Every expectation is derived here from recorded native facts, never
# from the product's own decisions. The native feat (2.1.7b dump, BlueprintFeature CoordinatedDefense
# 992fd59da1783de49b135ad89142c6d7: no prerequisite, one Kingmaker.Designers.Mechanics.Facts.CoordinatedDefense component,
# Radius 5, partner fact itself) adds to the holder's RuleCalculateCMD as target, for every unit GameHelper.GetTargetsAround
# returns around the target (not dead, not untargetable, within radius plus the unit's footprint, in line of sight) that holds
# the partner fact (or with the target's Solo Tactics), is not hostile to the target and is not the target: 4 when the
# initiator is larger than the target and than that unit, otherwise at least 2; 0 when there is none. The int radius binds the
# native float (metre) overload; the run is laid out so the 5-foot reading gives the same bonus, and both readings must agree.
# A dying unit's buffs without StayOnDeath are removed by the native BuffCollection.Tick.
$script:KmcTacticianLifeFeat = '992fd59da1783de49b135ad89142c6d7'
$script:KmcTacticianLifeComponent = 'Kingmaker.Designers.Mechanics.Facts.CoordinatedDefense'
# The product identities (Domain/CavalierBlueprintIds.cs) of each shared native feat's standard share variant and share buff, keyed by
# the native feat: the cast must come from the standard variant of the recorded feat.
$script:KmcTacticianLifeVariants = @{ '992fd59da1783de49b135ad89142c6d7' = @{ standard = '77bb483b8a035460eea2df1f55b65f3a'; swift = '86f47a7d1ff686f2802c2fefb48e8812'; buff = '49fa1aaa57e7c0b1364b8950c7e9d09e' } }
$script:KmcTacticianLifeRespecPath = "Sprint8Build.StartRespec: Player.RespecCompanion 0x06000DE7 and the native builder's commits (no RespecCompanion game action)"

# Game-time tolerance (seconds) from the recorded clock samples. Native granularity (decompiled 2.1.7b): TimeController.Tick adds
# DeltaTime = min(PlayerTimeScale * DebugTimeScale / 12, Time.deltaTime) to the game time once per frame, and UnitBuffsController calls
# BuffCollection.Tick every frame, removing a buff on the first tick whose game time reaches its end. A removal is therefore at most one
# frame step late and the driver observes it at most one frame step later. The tolerance is twice the largest per-frame cap
# (PlayerTimeScale * DebugTimeScale / 12) computed from the time scales sampled at the five clock points, plus 1 ms of rounding; it is
# not a measured frame length. A speed change between two samples would go unseen; a higher scale there could make a late removal
# look on time, a lower one could only fail a check (the samples bracket every timed observation).
# Every sample must be out of turn-based combat (whose buffs follow the turn start time) in the Default mode, with a step of at most 0.25 s.
function Get-KmcTacticianLifeTolerance($T) {
    if ($T.clocks -isnot [array] -or $T.clocks.Count -ne 5 -or (@($T.clocks | ForEach-Object { [string]$_.at }) -join ',') -cne 'cast,death,levelUp,expiries,final') { throw 'The five clock samples are not recorded in order.' }
    $step = 0.0
    $previous = $null
    foreach ($c in $T.clocks) {
        if ($c.turnBased -isnot [bool] -or $c.turnBased -or [string]$c.mode -cne 'Default' -or !(Test-KmcTacticianNumber $c.playerTimeScale) -or !(Test-KmcTacticianNumber $c.debugTimeScale) -or
            !(Test-KmcTacticianNumber $c.gameSeconds) -or ($null -ne $previous -and [double]$c.gameSeconds -lt $previous)) { throw "Clock sample $($c.at) is not a real-time Default-mode sample in order." }
        $previous = [double]$c.gameSeconds
        $s = [double]$c.playerTimeScale * [double]$c.debugTimeScale / 12.0
        if ($s -le 0 -or $s -gt 0.25) { throw "Clock sample $($c.at) has a native frame step of $s s." }
        $step = [Math]::Max($step, $s)
    }
    return 2.0 * $step + 0.001
}

# The remaining seconds of the one share from $Caster on unit $Id of a snapshot (a world or an every-unit list).
function Get-KmcTacticianLifeRemaining($Snapshot, [string]$Id, [string]$Caster) {
    $s = @(@((Get-KmcTacticianUnit $Snapshot $Id).shares) | Where-Object { [string]$_.caster -ceq $Caster })
    if ($s.Count -ne 1 -or !(Test-KmcTacticianNumber $s[0].remaining)) { throw "$Id does not hold exactly one timed share from $Caster." }
    return [double]$s[0].remaining
}

# The bonus the native component gives one measurement row under a radius reading (metres).
function Get-KmcTacticianLifeBonus($Row, [double]$Radius) {
    $initiator = Get-KmcTacticianInt $Row.initiatorSize 'initiator size'
    $target = Get-KmcTacticianInt $Row.targetSize 'target size'
    if ($Row.soloTactics -isnot [bool] -or $Row.near -isnot [array]) { throw 'Measurement inputs are incomplete.' }
    $bonus = 0
    foreach ($u in $Row.near) {
        foreach ($field in @('los','dead','untargetable','enemy','hasFact')) { if ($u.$field -isnot [bool]) { throw "Neighbour $($u.id) lacks $field." } }
        if (!(Test-KmcTacticianNumber $u.distance) -or !(Test-KmcTacticianNumber $u.corpulence)) { throw "Neighbour $($u.id) lacks its distance or footprint." }
        $size = Get-KmcTacticianInt $u.size 'neighbour size'
        if ([string]$u.id -ceq [string]$Row.target) { throw 'The target is listed as its own neighbour.' }
        if ($u.dead -or $u.untargetable -or $u.enemy -or !$u.los -or [double]$u.distance -gt $Radius + [double]$u.corpulence) { continue }
        if (!$u.hasFact -and !$Row.soloTactics) { continue }
        $bonus = if ($initiator -gt $target -and $initiator -gt $size) { 4 } else { [Math]::Max($bonus, 2) }
    }
    return $bonus
}

# One measurement: the rule ran, both radius readings agree, and the recorded Coordinated Defense source equals the derived bonus
# (one source from the target's one fact of the feat when it holds it, none otherwise). Returns the derived bonus.
function Assert-KmcTacticianLifeRow($Row) {
    $pair = "$($Row.initiator)->$($Row.target)"
    if ($Row.triggered -isnot [bool] -or !$Row.triggered -or $Row.flatFooted -isnot [bool] -or $Row.targetHasFeat -isnot [bool]) { throw "The rule $pair was not recorded as run." }
    $metres = Get-KmcTacticianLifeBonus $Row 5.0
    $feet = Get-KmcTacticianLifeBonus $Row 1.524
    if ($metres -ne $feet) { throw "Adjacency for $pair is ambiguous ($metres by the metre reading, $feet by the foot reading)." }
    if ($Row.sources -isnot [array]) { throw "Sources of $pair are not an array." }
    $sum = 0
    foreach ($s in $Row.sources) { $sum += Get-KmcTacticianInt $s.bonus 'source bonus' }
    if ((Get-KmcTacticianInt $Row.additional 'additional bonus') -ne $sum) { throw "The additional bonus of $pair is not the sum of its sources." }
    $null = Get-KmcTacticianInt $Row.result 'result'
    $cd = @($Row.sources | Where-Object { [string]$_.fact -ceq $script:KmcTacticianLifeFeat })
    $facts = @($Row.targetFeatFacts)
    if ($Row.targetHasFeat) {
        if ($cd.Count -ne 1 -or (Get-KmcTacticianInt $cd[0].bonus 'feat bonus') -ne $metres) { throw "$pair carries Coordinated Defense $(@($cd | ForEach-Object { $_.bonus }) -join ',') where the native rule gives $metres." }
        if ($facts.Count -ne 1 -or [long]$cd[0].identity -ne [long]$facts[0]) { throw "The bonus of $pair does not come from the target's one fact of the feat." }
    }
    elseif ($cd.Count -ne 0 -or $facts.Count -ne 0) { throw "$pair has a Coordinated Defense source or fact without the feat." }
    return $metres
}

function Get-KmcTacticianLifePhase($T, [string]$Name) {
    $match = @($T.phases | Where-Object { [string]$_.name -ceq $Name })
    if ($match.Count -ne 1) { throw "Phase $Name is not recorded exactly once." }
    $p = $match[0]
    if ($p.guard -isnot [array] -or $p.guard.Count -ne 0 -or $null -ne $p.PSObject.Properties['skipped']) { throw "Phase $Name was skipped by a lasting-effect handler: $(@($p.guard) -join ', ')." }
    if ($p.rows -isnot [array] -or $p.rows.Count -ne 4) { throw "Phase $Name lacks its four measurements." }
    return $p
}

function Get-KmcTacticianLifeRow($Phase, [string]$Initiator, [string]$Target) {
    $match = @($Phase.rows | Where-Object { [string]$_.initiator -ceq $Initiator -and [string]$_.target -ceq $Target })
    if ($match.Count -ne 1) { throw "Phase $($Phase.name) lacks $Initiator->$Target." }
    return $match[0]
}

function Test-KmcTacticianLifeOwns($Unit) { return @($Unit.picks | Where-Object { ([string]$_).EndsWith(':' + $script:KmcTacticianLifeFeat, [StringComparison]::Ordinal) }).Count -gt 0 }

# No carried fact without its share and no duplicate: a unit with a permanent pick of the feat holds exactly that one fact and
# carries none; any other unit holds exactly as many facts as carrying shares, at most one.
function Assert-KmcTacticianLifeHolders($World, [string]$Label) {
    if ($World -isnot [array] -or $World.Count -eq 0) { throw "$Label is not a snapshot." }
    foreach ($u in $World) {
        if ($u.featFacts -isnot [array] -or $u.shares -isnot [array]) { throw "$Label lacks the facts of $($u.id)." }
        $carriers = Get-KmcTacticianCarriers $u
        $facts = $u.featFacts.Count
        if (Test-KmcTacticianLifeOwns $u) { if ($facts -ne 1 -or $carriers -ne 0) { throw "$Label shows the permanent owner $($u.id) with $facts facts and $carriers carriers." } }
        elseif ($carriers -gt 1 -or $facts -ne $carriers) { throw "$Label shows $($u.id) with $facts facts of the feat and $carriers carrying shares." }
    }
}

# One paid share cast by $Caster of the recorded feat in the given form: the native Success, finished, no fault or interruption, before
# and after records of the caster, exactly one use spent, the form's variant of the feat (derived from the recorded feat) and its share buff.
function Assert-KmcTacticianLifeCast($C, [string]$Caster, [string]$Feat, [bool]$Swift) {
    foreach ($prop in @('runFault','interruptedUnfinished')) { if ($null -ne $C.PSObject.Properties[$prop]) { throw "The cast recorded $prop." } }
    $action = if ($Swift) { 'Swift' } else { 'Standard' }
    if ($C.available -isnot [bool] -or !$C.available -or [string]$C.commandAction -cne $action -or $C.acted -isnot [bool] -or !$C.acted -or $C.finished -isnot [bool] -or !$C.finished -or
        [string]$C.result -cne 'Success' -or [string]$C.before.id -cne $Caster -or [string]$C.after.id -cne $Caster) { throw "The paid $action cast by $Caster did not finish with the native Success." }
    $before = Get-KmcTacticianInt $C.before.pool 'pool before'
    $after = Get-KmcTacticianInt $C.after.pool 'pool after'
    if ($before -lt 1 -or $before - $after -ne 1) { throw "The cast spent $($before - $after) uses of $before, not exactly one." }
    $guid = Get-KmcTacticianFeatGuid $Feat
    $v = $script:KmcTacticianLifeVariants[$guid]
    if ($null -eq $v) { throw "No share variant is known for the recorded feat $guid." }
    $variant = if ($Swift) { $v.swift } else { $v.standard }
    if ([string]$C.variant -cne $variant -or [string]$C.variantFeat -cne $guid -or $C.variantSwift -isnot [bool] -or $C.variantSwift -ne $Swift -or [string]$C.variantAction -cne $action) { throw "The cast did not use the $action Coordinated Defense variant $variant." }
    $shares = @(@($C.everyAfter) | ForEach-Object { @($_.shares) } | Where-Object { [string]$_.caster -ceq $Caster })
    if ($shares.Count -eq 0 -or @($shares | Where-Object { [string]$_.buff -cne $v.buff -or [string]$_.feat -cne $guid }).Count -ne 0) { throw 'A share from the cast is not the Coordinated Defense share buff.' }
}

function Assert-KmcCavalierTacticianLifeEvidence($Request, $Cold, [switch]$PassThru) {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) {
        try { $null = & $Body; $passed.Add($Name) }
        catch { $failures.Add($Name + ': ' + $_.Exception.Message) }
    }
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    $t = $f.tactician
    $cd = $script:KmcTacticianLifeFeat
    $a = $null; $b = $null; $aHorse = $null; $pickB = $null
    try { $a = [string]$t.hires.a; $b = [string]$t.hires.b; $aHorse = [string]$t.hires.aHorse } catch { }
    try { $pickB = ([string]@($t.hire1)[-1].picks[0]).Split(':')[1] } catch { }
    function Get-Ids { if ([string]::IsNullOrEmpty($a) -or [string]::IsNullOrEmpty($b) -or [string]::IsNullOrEmpty($aHorse)) { throw 'The hire identities are unreadable.' } }

    Step 'identity' {
        if ($Request.scenario -cne 'cavalier-tactician-life' -or $Request.runId -cnotin @('cav03-tactician-life-01','cav03-tactician-life-02') -or $f.runId -cne $Request.runId -or
            $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
            $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
            $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Tactician life source, candidate or actor differs.' }
        $ids = @($f.rider,$f.horse,$f.control)
        if (@($ids | Select-Object -Unique).Count -ne 3 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Three distinct native identities required.' }
    }
    Step 'no combat' {
        foreach ($prop in @('foe','beforeCombat','afterCombat','beforeCommand','afterCommand','debits','events','command','markAfterRemoval','checkpoint')) {
            if ($null -ne $f.PSObject.Properties[$prop]) { throw "Tactician life run recorded Challenge combat evidence ($prop)." }
        }
        if (@($f.levels).Count -ne 0) { throw 'The foundation owner was levelled.' }
        if ((Get-KmcTacticianInt $f.initialChallenge.marks 'initial marks') -ne 0 -or (Get-KmcTacticianInt $f.stage 'stage') -ne 13) { throw 'Tactician life run did not finish through its own step without a mark.' }
    }
    Step 'control identity' {
        if ($f.controlBefore.feature -isnot [bool] -or $f.controlBefore.feature) { throw 'The control holds Challenge.' }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'Full ordinary control identity changed.' }
    }
    Step 'cleanup' {
        if ($f.cleanup.errors -isnot [array] -or $f.cleanup.errors.Count -ne 0 -or $f.cleanup.pauseRestored -isnot [bool] -or !$f.cleanup.pauseRestored) { throw 'Fixture cleanup faulted or left the pause changed.' }
    }
    Step 'restored' {
        if ($t.aiRestored -isnot [bool] -or !$t.aiRestored -or $t.autoLevelRestored -isnot [bool] -or !$t.autoLevelRestored -or $t.leaseRestores -isnot [array] -or
            $t.leaseRestores.Count -ne 3 -or @($t.leaseRestores | Where-Object { $_ -isnot [bool] -or !$_ }).Count -ne 0) { throw 'AI (all three leases) or auto-level was not restored.' }
    }
    Step 'withdrawn exact' { if ($t.withdrawnExact -isnot [bool] -or !$t.withdrawnExact) { throw 'The private publication was not withdrawn exactly.' } }
    Step 'older checkpoint' {
        $o = $t.olderCheckpoint
        if ($o.id -cne $f.rider -or (Get-KmcTacticianInt $o.cavalier 'older Cavalier level') -ne 1 -or $o.tactician -isnot [bool] -or $o.tactician -or
            $o.picks -isnot [array] -or $o.picks.Count -ne 0 -or (Test-KmcTacticianHasFeat $o $cd)) { throw 'The foundation owner is not an untrained pre-Sprint-03 Cavalier.' }
    }
    Step 'life feat' {
        $n = $t.native
        if (!([string]$t.feat).StartsWith($cd + '/', [StringComparison]::Ordinal) -or [string]$n.component -cne $script:KmcTacticianLifeComponent -or
            (Get-KmcTacticianInt $n.radius 'native radius') -ne 5 -or [string]$n.partnerFact -cne $cd -or $n.prerequisites -isnot [array] -or $n.prerequisites.Count -ne 0 -or
            $n.shareStaysOnDeath -isnot [bool]) { throw 'The shared feat is not the native Coordinated Defense (radius 5, its own partner fact, no prerequisite).' }
    }
    Step 'life hires' {
        $null = Get-Ids
        if ($t.hire0 -isnot [array] -or $t.hire0.Count -ne 1 -or $t.hire1 -isnot [array] -or $t.hire1.Count -ne 8) { throw 'A has one level record and B eight.' }
        $r = $t.hire0[0]
        if ($r.id -cne $a -or (Get-KmcTacticianInt $r.cavalier 'A level') -ne 1 -or $r.picks -isnot [array] -or $r.picks.Count -ne 1 -or [string]$r.picks[0] -cne "1:$cd" -or
            (Get-KmcTacticianInt $r.pool 'A pool') -ne 1 -or (Get-KmcTacticianInt $r.poolMax 'A pool maximum') -ne 1) { throw 'A is not an L1 Tactician with Coordinated Defense and one use.' }
        for ($i = 0; $i -lt 8; $i++) {
            $L = $t.hire1[$i]
            if ($L.id -cne $b -or (Get-KmcTacticianInt $L.character 'B level') -ne $i + 1 -or (Get-KmcTacticianInt $L.cavalier 'B Cavalier level') -ne $i + 1) { throw 'B level records are out of order.' }
        }
        $last = $t.hire1[7]
        if ($last.picks -isnot [array] -or $last.picks.Count -ne 1 -or [string]$last.picks[0] -cnotmatch '^1:[0-9a-f]{32}$' -or $pickB -ceq $cd -or (Test-KmcTacticianHasFeat $last $cd)) { throw 'B is not untrained in Coordinated Defense at 8.' }
        $ids = @($f.rider,$f.horse,$f.control,$a,$b,$aHorse,[string]$t.hires.bHorse)
        if (@($ids | Select-Object -Unique).Count -ne 7 -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Hire identities are not distinct.' }
    }
    Step 'life layout' {
        if ($null -ne $t.layout.PSObject.Properties['fits'] -or $t.layout.distances -isnot [array] -or $t.layout.distances.Count -ne 3) { throw 'The layout did not fit.' }
    }
    Step 'life cast action' {
        $null = Get-Ids
        $c = $t.cast
        Assert-KmcTacticianLifeCast $c $a ([string]$t.feat) $false
        if ((Get-KmcTacticianInt $c.before.pool 'pool before') -ne 1) { throw 'The first cast did not spend the one use of an L1 Tactician.' }
    }
    Step 'life recipients' {
        $null = Get-Ids
        Assert-KmcTacticianRefusals $t.range $a
        $derived = Get-KmcTacticianDerived $t.range
        $actual = Get-KmcTacticianShareSet $t.cast.everyAfter $a
        if (!(Test-KmcTacticianSameSet $actual $derived)) { throw ('Recipients (' + ($actual -join ',') + ') differ from the derived set (' + ($derived -join ',') + ').') }
        foreach ($id in @($f.rider,$b,$aHorse)) { if ($derived -cnotcontains $id) { throw "$id is not a derived recipient." } }
        foreach ($id in @($f.horse,$f.control,[string]$t.hires.bHorse)) { if ($derived -ccontains $id) { throw "$id is a derived recipient." } }
        Assert-KmcTacticianDurations $t.cast.everyAfter $a 15 18.5 $cd
        if (@($t.cast.everyBefore | Where-Object { @($_.shares).Count -gt 0 }).Count -ne 0) { throw 'A share existed before the cast.' }
    }
    Step 'life adjacency' {
        $null = Get-Ids
        $p = Get-KmcTacticianLifePhase $t 'share'
        foreach ($row in @($p.rows | Where-Object { [string]$_.target -ceq [string]$f.rider })) {
            $n = @($row.near | Where-Object { [string]$_.id -ceq $a })
            if ($n.Count -ne 1 -or $n[0].hasFact -isnot [bool] -or !$n[0].hasFact -or $n[0].los -isnot [bool] -or !$n[0].los -or
                [double]$n[0].distance -gt 1.524 + [double]$n[0].corpulence) { throw 'A, the permanent holder, is not adjacent to the owner under the 5-foot reading.' }
        }
    }
    foreach ($phaseName in @('none','share','after')) {
        Step "life effect $phaseName" {
            $p = Get-KmcTacticianLifePhase $t $phaseName
            foreach ($initiator in @([string]$f.control,[string]$f.horse)) {
                foreach ($target in @([string]$f.rider,$a)) {
                    $row = Get-KmcTacticianLifeRow $p $initiator $target
                    $bonus = Assert-KmcTacticianLifeRow $row
                    if ($target -ceq [string]$f.rider) {
                        if ($phaseName -ceq 'share') { if (!$row.targetHasFeat -or $bonus -le 0) { throw "The shared feat gave the owner no bonus against $initiator." } }
                        elseif ($row.targetHasFeat) { throw "The owner holds the feat in phase $phaseName." }
                    }
                    elseif (!$row.targetHasFeat) { throw 'A lost its own feat.' }
                    elseif ($phaseName -ceq 'share' -and $bonus -le 0) { throw "The owner's shared fact gave A no partner bonus against $initiator." }
                }
            }
        }
    }
    Step 'life size branch' {
        $null = Get-Ids
        $p = Get-KmcTacticianLifePhase $t 'share'
        $large = Get-KmcTacticianLifeRow $p ([string]$f.horse) ([string]$f.rider)
        $partner = @($large.near | Where-Object { [string]$_.id -ceq $a })
        $cdLarge = @($large.sources | Where-Object { [string]$_.fact -ceq $cd })
        if ($partner.Count -ne 1 -or (Get-KmcTacticianInt $large.initiatorSize 'initiator size') -le (Get-KmcTacticianInt $large.targetSize 'target size') -or
            (Get-KmcTacticianInt $large.initiatorSize 'initiator size') -le (Get-KmcTacticianInt $partner[0].size 'partner size') -or
            $cdLarge.Count -ne 1 -or (Get-KmcTacticianInt $cdLarge[0].bonus 'Large bonus') -ne 4) { throw 'The Large Horse, larger than the owner and its partner A, did not meet the native +4 branch.' }
        $cdMain = @((Get-KmcTacticianLifeRow $p ([string]$f.control) ([string]$f.rider)).sources | Where-Object { [string]$_.fact -ceq $cd })
        if ($cdMain.Count -ne 1 -or (Get-KmcTacticianInt $cdMain[0].bonus 'main bonus') -ne 2) { throw 'The main character did not meet the native +2 branch.' }
    }
    Step 'life guard scope' {
        foreach ($phaseName in @('none','share','after')) {
            $p = @($t.phases | Where-Object { [string]$_.name -ceq $phaseName })
            if ($p.Count -ne 1 -or $p[0].equipped -isnot [array]) { throw "Phase $phaseName does not record the equipped items it scanned." }
            $ids = @($p[0].equipped | ForEach-Object { [string]$_.id } | Sort-Object)
            $want = @(@([string]$f.rider,$a,[string]$f.control,[string]$f.horse) | Sort-Object)
            if (($ids -join '|') -cne ($want -join '|') -or @($p[0].equipped | Where-Object { (Get-KmcTacticianInt $_.items 'equipped items') -lt 0 }).Count -ne 0) { throw "Phase $phaseName did not scan every slot of each measured unit." }
        }
    }
    Step 'life effect baseline' {
        $none = Get-KmcTacticianLifePhase $t 'none'
        foreach ($phaseName in @('none','share','after')) {
            # Out of combat the native RuleCheckTargetFlatFooted is always true (UnitCombatState.CanActInCombat is false outside combat).
            foreach ($row in (Get-KmcTacticianLifePhase $t $phaseName).rows) { if ($row.flatFooted -isnot [bool] -or !$row.flatFooted) { throw "$($row.initiator)->$($row.target) is not flat-footed out of combat in phase $phaseName." } }
        }
        foreach ($phaseName in @('share','after')) {
            $p = Get-KmcTacticianLifePhase $t $phaseName
            foreach ($row in $p.rows) {
                $base = Get-KmcTacticianLifeRow $none ([string]$row.initiator) ([string]$row.target)
                if (([long]$row.result - [long]$row.additional) -ne ([long]$base.result - [long]$base.additional)) { throw "The defence of $($row.initiator)->$($row.target) changed apart from its bonus sources in phase $phaseName." }
                $other = @($row.sources | Where-Object { [string]$_.fact -cne $cd } | ForEach-Object { "$($_.fact)=$($_.bonus)" }) -join '|'
                $baseOther = @($base.sources | Where-Object { [string]$_.fact -cne $cd } | ForEach-Object { "$($_.fact)=$($_.bonus)" }) -join '|'
                if ($other -cne $baseOther) { throw "Another bonus source changed on $($row.initiator)->$($row.target) in phase $phaseName." }
            }
        }
    }
    Step 'life death recipient' {
        $null = Get-Ids
        if ([string]$t.death.unit -cne $aHorse) { throw "The dying unit is not A's Horse." }
        $u = Get-KmcTacticianUnit $t.death.before $aHorse
        if ($u.dead -isnot [bool] -or $u.dead -or @($u.shares | Where-Object { [string]$_.caster -ceq $a }).Count -ne 1 -or (Get-KmcTacticianCarriers $u) -ne 1 -or @($u.featFacts).Count -ne 1) { throw "A's Horse was not a living carrying recipient before its death." }
    }
    Step 'life death native' {
        $null = Get-Ids
        $u = Get-KmcTacticianUnit $t.death.after $aHorse
        if ($u.dead -isnot [bool] -or !$u.dead -or [string]$u.lifeState -cne 'Dead' -or (Get-KmcTacticianInt $t.death.deadAtFrame 'death frame') -lt 1) { throw "A's Horse did not die natively." }
    }
    Step 'life death buff rule' {
        $null = Get-Ids
        $stay = $t.native.shareStaysOnDeath
        if ($stay -isnot [bool]) { throw 'The share blueprint StayOnDeath flag is missing.' }
        $u = Get-KmcTacticianUnit $t.death.after $aHorse
        if (!$stay) { if (@($u.shares).Count -ne 0 -or @($u.featFacts).Count -ne 0) { throw 'A share without StayOnDeath or its carried fact remained on the dead Horse.' } }
        elseif (@($u.shares).Count -ne 1 -or (Get-KmcTacticianCarriers $u) -ne 1 -or @($u.featFacts).Count -ne 1) { throw 'A StayOnDeath share was not kept with its one carried fact.' }
    }
    Step 'life death before expiry' {
        $null = Get-Ids
        $tol = Get-KmcTacticianLifeTolerance $t
        $d = $t.death
        $left = Get-KmcTacticianLifeRemaining $d.before $aHorse $a
        if (!(Test-KmcTacticianNumber $d.gameSecondsBefore) -or !(Test-KmcTacticianNumber $d.gameSecondsGone) -or !(Test-KmcTacticianNumber $d.gameSecondsAfter) -or
            (Get-KmcTacticianInt $d.shareGoneFrame 'share gone frame') -lt 1 -or [double]$d.gameSecondsGone -lt [double]$d.gameSecondsBefore -or [double]$d.gameSecondsGone -gt [double]$d.gameSecondsAfter) { throw 'The game time at which the Horse lost its share is not recorded within the death.' }
        $elapsed = [double]$d.gameSecondsGone - [double]$d.gameSecondsBefore
        if ($elapsed + $tol -ge $left) { throw "The Horse lost its share after $elapsed s with $left s remaining: not distinguishable from expiry." }
    }
    Step 'life death no leak' {
        $null = Get-Ids
        $before = @((Get-KmcTacticianShareSet $t.death.everyBefore $a) | Where-Object { $_ -cne $aHorse -or $t.native.shareStaysOnDeath })
        $after = Get-KmcTacticianShareSet $t.death.everyAfter $a
        if (!(Test-KmcTacticianSameSet $after ([string[]]$before))) { throw 'The death changed the shares of other units.' }
        Assert-KmcTacticianLifeHolders $t.death.after 'After the death'
        if ((Get-KmcTacticianSources $t.death.everyAfter) -cne (Get-KmcTacticianSources @($t.death.everyBefore | Where-Object { [string]$_.id -cne $aHorse -or $t.native.shareStaysOnDeath }))) { throw 'A share appeared or vanished elsewhere at the death.' }
    }
    Step 'life death caster' {
        $null = Get-Ids
        $x = Get-KmcTacticianUnit $t.death.before $a; $y = Get-KmcTacticianUnit $t.death.after $a
        if ((Get-KmcTacticianFeatEntry $x $cd) -cne (Get-KmcTacticianFeatEntry $y $cd) -or (@($x.feats) -join '|') -cne (@($y.feats) -join '|') -or (@($x.picks) -join '|') -cne (@($y.picks) -join '|')) { throw "The caster's own feats changed at the death." }
    }
    Step 'life level-up before' {
        $null = Get-Ids
        $u = $t.levelUp.before
        $s = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
        if ($u.id -cne $b -or (Get-KmcTacticianInt $u.character 'B level') -ne 8 -or (Get-KmcTacticianInt $u.cavalier 'B Cavalier level') -ne 8 -or (@($u.picks) -join '|') -cne "1:$pickB" -or
            $s.Count -ne 1 -or $s[0].carries -isnot [bool] -or !$s[0].carries -or !(Test-KmcTacticianNumber $s[0].remaining) -or [double]$s[0].remaining -le 0 -or @($u.featFacts).Count -ne 1) { throw "B was not an L8 untrained recipient carrying A's share." }
    }
    Step 'life level-up pick' {
        $null = Get-Ids
        if ($null -ne $t.levelUp.PSObject.Properties['fault']) { throw "The level-up faulted: $($t.levelUp.PSObject.Properties['fault'].Value)" }
        if ($t.levelUp.rows -isnot [array] -or $t.levelUp.rows.Count -ne 1 -or (Get-KmcTacticianInt $t.levelUp.rows[0].level 'row level') -ne 9 -or (Get-KmcTacticianInt $t.levelUp.rows[0].classLevel 'row class level') -ne 9) { throw 'B did not gain exactly level 9.' }
        $u = $t.levelUp.after
        if ((Get-KmcTacticianInt $u.character 'B level') -ne 9 -or (Get-KmcTacticianInt $u.cavalier 'B Cavalier level') -ne 9 -or $u.greater -isnot [bool] -or !$u.greater -or
            (@($u.picks | Sort-Object) -join '|') -cne (@("1:$pickB","9:$cd" | Sort-Object) -join '|')) { throw 'B did not take Coordinated Defense permanently at its level-9 Tactician selection.' }
    }
    Step 'life level-up fact' {
        $u = $t.levelUp.after
        if (@($u.featFacts).Count -ne 1 -or @($u.feats | Where-Object { (Get-KmcTacticianFeatGuid ([string]$_)) -ceq $cd }).Count -ne 1) { throw 'The level-up duplicated or lost the fact of the feat.' }
    }
    Step 'life level-up share' {
        $null = Get-Ids
        $u = $t.levelUp.after
        $s = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
        if ($s.Count -ne 1 -or !(Test-KmcTacticianNumber $s[0].remaining) -or [double]$s[0].remaining -le 0 -or $s[0].carries -isnot [bool] -or $s[0].carries) { throw "A's share did not stay active and stop carrying once B owns the feat." }
        Assert-KmcTacticianLifeHolders $t.levelUp.world 'After the level-up'
    }
    Step 'life level-up time' {
        $null = Get-Ids
        $tol = Get-KmcTacticianLifeTolerance $t
        $l = $t.levelUp
        if (!(Test-KmcTacticianNumber $l.gameSecondsBefore) -or !(Test-KmcTacticianNumber $l.gameSecondsAfter)) { throw 'The level-up game times are not recorded.' }
        $elapsed = [double]$l.gameSecondsAfter - [double]$l.gameSecondsBefore
        $drop = (Get-KmcTacticianLifeRemaining @($l.before) $b $a) - (Get-KmcTacticianLifeRemaining @($l.after) $b $a)
        if ($elapsed -lt 0 -or [Math]::Abs($drop - $elapsed) -gt $tol) { throw "B's share lost $drop s over $elapsed s of game time during the level-up (tolerance $tol s)." }
    }
    Step 'life clock' { $null = Get-KmcTacticianLifeTolerance $t }
    Step 'life expiry time' {
        $null = Get-Ids
        $tol = Get-KmcTacticianLifeTolerance $t
        if ($t.expiries -isnot [array] -or $t.expiries.Count -ne 1) { throw "$(@($t.expiries).Count) expiry records where the one share end gives exactly one." }
        $ends = @(foreach ($id in @([string]$f.rider,$b)) { [double]$t.cast.gameSecondsAfter + (Get-KmcTacticianLifeRemaining $t.cast.everyAfter $id $a) })
        if (!(Test-KmcTacticianNumber $t.cast.gameSecondsAfter) -or [Math]::Abs($ends[0] - $ends[1]) -gt 0.001) { throw 'The recipients do not share one end time.' }
        $g = $t.expiries[0].gameSeconds
        if (!(Test-KmcTacticianNumber $g) -or [double]$g -lt $ends[0] - 0.001 -or [double]$g -gt $ends[0] + $tol) { throw "The share ended at $g s, not at the cast end $($ends[0]) s within $tol s." }
    }
    Step 'life expiry recipients' {
        $null = Get-Ids
        $world = @($t.expiries)[0].world
        foreach ($id in @([string]$f.rider,$b)) {
            if (@((Get-KmcTacticianUnit $t.levelUp.world $id).shares | Where-Object { [string]$_.caster -ceq $a }).Count -ne 1) { throw "$id did not hold A's share before the expiry." }
            if (@((Get-KmcTacticianUnit $world $id).shares | Where-Object { [string]$_.caster -ceq $a }).Count -ne 0) { throw "$id kept A's share at the expiry." }
        }
        if ((Get-KmcTacticianShareSet $world $a).Count -ne 0) { throw "A share from A remained at the expiry." }
    }
    # Retraining (charter C03A): B, holding A's fresh share, its own swift share on others and its permanent Coordinated Defense, retrained
    # into Fighter through the direct native respec. Expectations come from the recorded native inputs: the respec restores only buffs
    # without a parent context, copies a fact of the feat only when the native copy rule admits it, and the product's RevokeUnearned ends
    # every share whose caster no longer earns its feat.
    $rec = $null
    try { $rec = $t.respec } catch { }
    function Get-Respec {
        if ($null -eq $rec) { throw 'No retraining record.' }
        if ($rec.started -isnot [bool] -or !$rec.started -or $null -ne $rec.PSObject.Properties['fault']) { throw 'The retraining did not complete.' }
        return $rec
    }
    Step 'life respec start' {
        $null = Get-Ids
        if ($null -eq $rec) { throw 'No retraining record.' }
        $fault = $rec.PSObject.Properties['fault']
        if ($rec.started -isnot [bool] -or !$rec.started) { throw "The native respec could not start: $(if ($null -ne $fault) { $fault.Value } else { 'no reason recorded' })" }
        if ($null -ne $fault) { throw "The native respec started but faulted: $($fault.Value)" }
        if ($rec.admitted -isnot [bool] -or !$rec.admitted) { throw 'The respec ran without the fixture and hire admission guards.' }
        $limit = Get-KmcTacticianInt $rec.classLevelLimit 'class level limit'
        if ([string]$rec.path -cne $script:KmcTacticianLifeRespecPath -or [string]$rec.unit -cne $b -or $rec.respecAllowed -isnot [bool] -or $rec.nativeCanRespec -isnot [bool] -or
            $rec.nativeCanRespec -ne ((Get-KmcTacticianInt $rec.before.character 'respec level') -gt $limit)) { throw 'The respec path, unit or native CanRespec inputs are not the declared ones.' }
    }
    Step 'life respec shares before' {
        $null = Get-Ids
        $r = Get-Respec
        foreach ($pair in @(@($r.restA,$a),@($r.restB,$b))) {
            if ([string]$pair[0].id -cne $pair[1] -or (Get-KmcTacticianInt $pair[0].poolAfter 'rested pool') -lt 1 -or (Get-KmcTacticianInt $pair[0].poolAfter 'rested pool') -gt (Get-KmcTacticianInt $pair[0].poolMax 'pool maximum')) { throw "The recorded rest of $($pair[1]) did not give a use." }
        }
        Assert-KmcTacticianLifeCast $r.castA $a ([string]$t.feat) $false
        Assert-KmcTacticianLifeCast $r.castB $b ([string]$t.feat) $true
        foreach ($pair in @(@($r.castA,$a),@($r.castB,$b))) {
            Assert-KmcTacticianRefusals $pair[0].range $pair[1]
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $pair[0].everyAfter $pair[1]) (Get-KmcTacticianDerived $pair[0].range))) { throw "The recipients of $($pair[1])'s fresh share differ from the derived set." }
        }
        $u = Get-KmcTacticianUnit $r.worldBefore $b
        $s = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
        if ($s.Count -ne 1 -or $s[0].carries -isnot [bool] -or $s[0].carries -or !(Test-KmcTacticianLifeOwns $u) -or @($u.featFacts).Count -ne 1) { throw "B did not hold A's share beside its own permanent Coordinated Defense." }
        if ((Get-KmcTacticianShareSet $r.everyBefore $b).Count -eq 0) { throw 'No unit held a share from B before the respec.' }
        Assert-KmcTacticianLifeHolders $r.worldBefore 'Before the respec'
    }
    Step 'life respec build' {
        $null = Get-Ids
        $r = Get-Respec
        $level = Get-KmcTacticianInt $r.before.character 'level before'
        $u = $r.after
        if ([string]$u.id -cne $b -or (Get-KmcTacticianInt $u.character 'level after') -ne $level -or (Get-KmcTacticianInt $u.cavalier 'Cavalier level after') -ne 0 -or
            $u.tactician -isnot [bool] -or $u.tactician -or $u.greater -isnot [bool] -or $u.greater -or @($u.picks).Count -ne 0) { throw 'B is not a former Cavalier without Tactician picks at its own level.' }
        if (@($r.levels).Count -ne $level -or (@($r.classesAfter) -join '|') -cne "FighterClass:$level") { throw "The native builder did not rebuild B as Fighter $level." }
    }
    Step 'life respec revoke' {
        $null = Get-Ids
        $r = Get-Respec
        if ((Get-KmcTacticianShareSet $r.everyAfter $b).Count -ne 0) { throw 'A share from B, which no longer earns the feat, remained.' }
        $want = @((Get-KmcTacticianShareSet $r.everyBefore $a) | Where-Object { $_ -cne $b })
        if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $r.everyAfter $a) ([string[]]$want))) { throw "The respec changed A's shares on other units." }
    }
    Step 'life respec own share' {
        $null = Get-Ids
        $r = Get-Respec
        # A share's context is cloned from the cast (MechanicsContext.CloneFor sets the parent), so the native restore, which re-adds
        # only parentless buffs (with no context, making B the caster), never keeps it.
        $fromA = @(@($r.shareContexts) | Where-Object { [string]$_.caster -ceq $a })
        if ($r.shareContexts -isnot [array] -or $fromA.Count -lt 1 -or @($fromA | Where-Object { $_.parentContext -isnot [bool] -or !$_.parentContext }).Count -ne 0) { throw "A's share on B was not recorded with its parent context." }
        $now = @(@($r.after.shares) | Where-Object { [string]$_.caster -ceq $a }).Count
        if ($now -ne 0 -or @(@($r.after.shares)).Count -ne 0) { throw "B holds $now of A's shares (or another share) after the respec, where the native restore keeps none." }
    }
    Step 'life respec facts' {
        $null = Get-Ids
        $r = Get-Respec
        # Every native teamwork feat is a class feature (IsClassFeature true in the 2.1.7b dump), which the native copy rule never copies.
        if ($r.featSources -isnot [array] -or @($r.featSources).Count -lt 1 -or @($r.featSources | Where-Object { $_.copyable -isnot [bool] -or $_.classFeature -isnot [bool] -or !$_.classFeature }).Count -ne 0) { throw 'The native copy inputs of B''s facts are not recorded as a class feature.' }
        $copied = @($r.featSources | Where-Object { $_.copyable }).Count
        if (@($r.after.featFacts).Count -ne $copied -or (Get-KmcTacticianCarriers $r.after) -ne 0) { throw "B holds $(@($r.after.featFacts).Count) facts of the feat where the native copy rule gives $copied, or carries one." }
        $others = @($r.worldAfter | Where-Object { [string]$_.id -cne $b })
        Assert-KmcTacticianLifeHolders $others 'After the respec'
    }
    # Session-only (no save) native side effects of Player.RespecCompanion's rebuild: AI as before, no respec counted (only the game
    # action counts), money changed only by the scroll refund of spellbooks, every equipment slot emptied.
    Step 'life respec session' {
        $null = Get-Ids
        $r = Get-Respec
        if ($r.aiBefore -isnot [bool] -or $r.aiAfter -isnot [bool] -or $r.aiAfter -ne $r.aiBefore) { throw "B's AI flag was not restored by the rebuild ($($r.aiBefore) to $($r.aiAfter))." }
        if ((Get-KmcTacticianInt $r.respecsAfter 'respecs after') -ne (Get-KmcTacticianInt $r.respecsBefore 'respecs before')) { throw 'The direct respec counted a paid respec.' }
        if ((Get-KmcTacticianInt $r.spellbooks 'spellbooks') -eq 0 -and (Get-KmcTacticianInt $r.moneyAfter 'money after') -ne (Get-KmcTacticianInt $r.moneyBefore 'money before')) { throw 'Money changed without a spellbook to refund.' }
        if ($r.equipmentAfter -isnot [array] -or $r.equipmentAfter.Count -ne 0 -or $r.equipmentMoved -isnot [array] -or @($r.equipmentMoved | Where-Object { $_.equipped -isnot [bool] -or $_.equipped }).Count -ne 0) { throw 'An item stayed equipped through the native rebuild.' }
    }
    Step 'life respec pet' {
        $null = Get-Ids
        $r = Get-Respec
        $p = $r.pet
        if ([string]$p.id -cne [string]$r.petBefore -or [string]$p.id -cne [string]$t.hires.bHorse -or $p.destroyed -isnot [bool] -or $null -ne $p.ownerPet -or
            (!$p.destroyed -and $null -ne $p.master)) { throw "B's Horse was not released (destroyed or masterless) by the rebuild." }
        if ($p.destroyed -and @($r.worldAfter | Where-Object { [string]$_.id -ceq [string]$p.id }).Count -ne 0) { throw 'A destroyed Horse is still observed.' }
    }
    Step 'life respec expiry' {
        $null = Get-Ids
        $r = Get-Respec
        $previous = $null
        foreach ($e in @($r.expiries)) {
            if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -le $previous)) { throw 'Retraining expiries are not strictly ordered by game time.' }
            $previous = [double]$e.gameSeconds
            Assert-KmcTacticianLifeHolders @($e.world | Where-Object { [string]$_.id -cne $b }) 'A retraining expiry snapshot'
        }
        if ($r.everyFinal -isnot [array] -or $r.everyFinal.Count -ne 0 -or @($r.final | Where-Object { @($_.shares).Count -ne 0 }).Count -ne 0) { throw 'A fresh share remains in the area.' }
    }
    Step 'life expiries' {
        $previous = $null
        foreach ($e in @($t.expiries)) {
            if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -le $previous)) { throw 'Expiries are not strictly ordered by game time.' }
            $previous = [double]$e.gameSeconds
            Assert-KmcTacticianLifeHolders $e.world 'An expiry snapshot'
        }
        if ($t.everyFinal -isnot [array] -or $t.everyFinal.Count -ne 0) { throw 'A share remains somewhere in the area.' }
    }
    Step 'life final' {
        $null = Get-Ids
        foreach ($u in @($t.final)) { if ($u.shares -isnot [array] -or $u.shares.Count -ne 0) { throw "$($u.id) still holds a share." } }
        Assert-KmcTacticianLifeHolders $t.final 'The final snapshot'
        foreach ($id in @([string]$f.rider,$aHorse)) { if (@((Get-KmcTacticianUnit $t.final $id).featFacts).Count -ne 0) { throw "$id kept the temporary feat." } }
        if ((Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $t.final $a) $cd) -cne (Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $t.beforeShare $a) $cd)) { throw 'A lost or replaced its own feat.' }
        $u = Get-KmcTacticianUnit $t.final $b
        if ((@($u.featFacts) -join '|') -cne (@($t.levelUp.after.featFacts) -join '|') -or (@($u.picks) -join '|') -cne (@($t.levelUp.after.picks) -join '|')) { throw "B's permanent feat did not outlast the share." }
    }

    if ($failures.Count -ne 0) { throw ('Tactician life evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,($passed.ToArray()) }
}
