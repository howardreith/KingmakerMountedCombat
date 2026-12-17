. (Join-Path $PSScriptRoot 'CavalierControlEvidence.ps1')

# Cavalier Sprint 03A Tactician reader (cavalier-tactician-share, cavalier-tactician-swift). The runs read the same
# foundation Manual as every combat fixture, branch at fixture step 1 and finish through step 13: no foe, combat,
# Challenge cast, debit or mark. Every assertion reads the recorded evidence (combatFixture.tactician). Each check
# runs on its own and every failure is reported together, so a failed action never hides an effect or a cleanup.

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

# The ids of the units in a world snapshot holding a share whose caster is $Caster (the caster itself excluded).
function Get-KmcTacticianShareSet($World, [string]$Caster) {
    if ($World -isnot [array]) { throw 'World snapshot is not an array.' }
    $ids = foreach ($unit in $World) {
        if ($unit.shares -isnot [array]) { throw 'Unit shares are not an array.' }
        if ([string]$unit.id -cne $Caster -and @($unit.shares | Where-Object { [string]$_.caster -ceq $Caster }).Count -gt 0) { [string]$unit.id }
    }
    return ,([string[]]@($ids | Sort-Object -Unique))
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
        $allowed = if ($share) { @('cav03-tactician-share-01','cav03-tactician-share-02') } elseif ($swift) { @('cav03-tactician-swift-01','cav03-tactician-swift-02') } else { @() }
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
    Step 'withdrawn exact' {
        if ($t.withdrawnExact -isnot [bool] -or !$t.withdrawnExact) { throw 'The private publication was not withdrawn exactly.' }
    }
    Step 'older checkpoint' {
        $o = $t.olderCheckpoint
        if ($o.id -cne $f.rider -or (Get-KmcTacticianInt $o.cavalier 'older Cavalier level') -ne 1 -or $o.tactician -isnot [bool] -or $o.tactician -or
            $o.picks -isnot [array] -or $o.picks.Count -ne 0) { throw 'The pre-Sprint-03 owner received a retroactive Tactician.' }
    }

    if ($share) {
        $a = $null; $b = $null; $guid = $null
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
        try { $a = [string]$t.hire0[0].id; $b = [string]$t.hire1[0].id; $guid = Get-KmcTacticianFeatGuid ([string]$t.feat) } catch { }
        $castSet = $null
        try { $castSet = Get-KmcTacticianShareSet $t.cast.world $a } catch { }
        function Get-CastSet { if ($null -eq $castSet -or [string]::IsNullOrEmpty($a) -or [string]::IsNullOrEmpty($guid)) { throw 'The cast world, hire or feat is unreadable.' }; return ,$castSet }
        Step 'share cast action' {
            $c = $t.cast
            if ($c.available -isnot [bool] -or !$c.available -or $c.visible -isnot [bool] -or !$c.visible -or $c.commandAction -cne 'Standard' -or
                $c.acted -isnot [bool] -or !$c.acted -or $c.finished -isnot [bool] -or !$c.finished -or $c.before.id -cne $a) { throw 'The paid standard cast did not act.' }
            $before = Get-KmcTacticianInt $c.before.pool 'pool before'
            $after = Get-KmcTacticianInt $c.after.pool 'pool after'
            if ($after -ne $before - 1 -or $after -ne 0) { throw 'The cast did not spend exactly its one use.' }
        }
        Step 'share recipients' {
            if ($t.range -isnot [array]) { throw 'Range is not an array.' }
            $world = @($t.cast.world | ForEach-Object { [string]$_.id } | Where-Object { $_ -cne $a } | Sort-Object)
            $ranged = @($t.range | ForEach-Object { [string]$_.id } | Sort-Object)
            if (!(Test-KmcTacticianSameSet $world $ranged)) { throw 'Range does not cover every other unit.' }
            $admitted = [string[]]@($t.range | Where-Object { [string]$_.refusal -ceq 'None' } | ForEach-Object { [string]$_.id } | Sort-Object -Unique)
            foreach ($row in @($t.range | Where-Object { [string]$_.refusal -ceq 'None' })) {
                if ($row.inRange -isnot [bool] -or !$row.inRange) { throw "Admitted $($row.id) is beyond range." }
            }
            if ((Get-CastSet).Count -eq 0 -or !(Test-KmcTacticianSameSet (Get-CastSet) $admitted)) { throw 'The recipients differ from the admitted units.' }
        }
        Step 'share duration' {
            $null = Get-CastSet
            foreach ($unit in @($t.cast.world)) {
                foreach ($s in @($unit.shares | Where-Object { [string]$_.caster -ceq $a })) {
                    if (!(Test-KmcTacticianNumber $s.remaining) -or [double]$s.remaining -lt 15 -or [double]$s.remaining -gt 18.5 -or [string]$s.feat -cne $guid) { throw "Share on $($unit.id) is not three rounds of the pick." }
                }
            }
        }
        Step 'share new holders' {
            foreach ($id in (Get-CastSet)) {
                $prior = Get-KmcTacticianUnit $t.beforeShare $id
                if (Test-KmcTacticianHasFeat $prior $guid) { continue }
                $now = Get-KmcTacticianUnit $t.cast.world $id
                if (!(Test-KmcTacticianHasFeat $now $guid) -or @($now.shares | Where-Object { $_.carries -is [bool] -and $_.carries }).Count -ne 1) { throw "Recipient $id does not carry the feat once." }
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
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $t.afterMovement $a) (Get-CastSet))) { throw 'Movement changed the recipients.' }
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
            $before = @($t.pause.before); $after = @($t.pause.after)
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
            if ($r.available -isnot [bool] -or $r.available -or $r.acted -isnot [bool] -or $r.acted -or $r.before.id -cne $a -or
                (Get-KmcTacticianInt $r.after.pool 'refused pool') -ne 0) { throw 'The cast without a use was not refused.' }
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $r.world $a) (Get-CastSet))) { throw 'The refused cast changed the recipients.' }
        }
        Step 'share second source' {
            $s = $t.second
            if ($s.before.id -cne $b -or $s.acted -isnot [bool] -or !$s.acted -or (Get-KmcTacticianInt $s.before.pool 'second pool before') -ne 1 -or
                (Get-KmcTacticianInt $s.after.pool 'second pool after') -ne 0) { throw 'The second source did not spend its use.' }
            foreach ($unit in @($s.world)) {
                if (@($unit.feats | Where-Object { (Get-KmcTacticianFeatGuid ([string]$_)) -ceq $guid }).Count -gt 1) { throw "$($unit.id) holds the feat twice." }
                $fromA = @($unit.shares | Where-Object { [string]$_.caster -ceq $a }).Count
                $fromB = @($unit.shares | Where-Object { [string]$_.caster -ceq $b }).Count
                if ($fromA -gt 0 -and $fromB -gt 0 -and @($unit.shares | Where-Object { $_.carries -is [bool] -and $_.carries }).Count -ne 1) { throw "$($unit.id) has two sources but not exactly one carrier." }
            }
        }
        Step 'share expiries' {
            if ($t.expiries -isnot [array] -or $t.expiries.Count -eq 0) { throw 'No expiry was observed.' }
            $previous = $null
            foreach ($e in $t.expiries) {
                if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -lt $previous)) { throw 'Expiries are not ordered by game time.' }
                $previous = [double]$e.gameSeconds
            }
        }
        Step 'share final' {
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
        Step 'swift cast' {
            $c = $t.cast; $a = [string]$records[19].id
            if ($c.commandAction -cne 'Swift' -or $c.acted -isnot [bool] -or !$c.acted -or $c.available -isnot [bool] -or !$c.available -or $c.before.id -cne $a) { throw 'The swift cast did not act.' }
            $before = Get-KmcTacticianInt $c.before.pool 'pool before'
            if ($before -ne 5 -or (Get-KmcTacticianInt $c.after.pool 'pool after') -ne $before - 1) { throw 'The swift cast did not spend one of five uses.' }
        }
        Step 'swift recipient' {
            $a = [string]$records[19].id
            $pick = @($records[19].picks | Where-Object { ([string]$_).StartsWith('17:', [StringComparison]::Ordinal) })
            if ($pick.Count -ne 1) { throw 'No level-17 pick.' }
            $guid = ([string]$pick[0]).Split(':')[1]
            $u = $t.cast.recipient
            if ($u.id -cne $f.rider) { throw 'The recipient is not the foundation owner.' }
            $shares = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
            if ($shares.Count -ne 1 -or [string]$shares[0].feat -cne $guid -or !(Test-KmcTacticianNumber $shares[0].remaining) -or
                [double]$shares[0].remaining -lt 75 -or [double]$shares[0].remaining -gt 78.5 -or !(Test-KmcTacticianHasFeat $u $guid)) { throw 'The recipient does not hold thirteen rounds of the feat.' }
        }
    }

    if (!$share -and !$swift) { $failures.Add('scenario: not a Tactician scenario') }
    if ($failures.Count -ne 0) { throw ('Tactician evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,($passed.ToArray()) }
}
