. (Join-Path $PSScriptRoot 'CavalierControlEvidence.ps1')

# Cavalier Sprint 03A Tactician reader (cavalier-tactician-share, cavalier-tactician-swift). The runs read the same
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
function Get-KmcTacticianControlOwners($Request, $Holder) {
    $t = $Holder.combatFixture.tactician
    $hires = if ($Request.scenario -ceq 'cavalier-tactician-share') { @($t.hire0[0].id,$t.hire1[0].id) }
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
