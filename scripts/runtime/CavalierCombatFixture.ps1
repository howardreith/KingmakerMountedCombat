. (Join-Path $PSScriptRoot 'CavalierStrikeAttempts.ps1')
. (Join-Path $PSScriptRoot 'CavalierControlEvidence.ps1')
. (Join-Path $PSScriptRoot 'CavalierTactician.ps1')
. (Join-Path $PSScriptRoot 'CavalierTacticianCombat.ps1')
. (Join-Path $PSScriptRoot 'CavalierBanner.ps1')
. (Join-Path $PSScriptRoot 'CavalierParty.ps1')
. (Join-Path $PSScriptRoot 'CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'CavalierOwn.ps1')

# Native relationship abilities increment the same process counters the schema-v1 final reader checks.
function Assert-KmcMountedChallengeCounters($Receipt, [int]$Expected, [int]$Charges=0, [ValidateRange(0,1)][int]$Refusals=0) {
    foreach ($field in @('requests','accepted','shells','bindings','refused','rejected')) {
        $value = $Receipt.$field
        if (!(Test-KmcManifestJsonInteger $value) -or $value -ne $(if ($field -cin @('requests','accepted','shells','bindings')) { $Expected + $(if ($field -cin @('requests','accepted')) { $Charges } else { 0 }) } elseif ($field -ceq 'refused') { $Refusals } else { 0 })) {
            throw "Mounted Challenge has an unexpected $field count."
        }
    }
}

# Extra holder only in the isolated Ranger comparison. The caller has already
# reconciled the combat receipt. Return both exact IDs to the common fact checks.
function Get-KmcStrikeControlOwners($Request,$Holder) {
    $f=$Holder.combatFixture
    $second=if ($Request.scenario -ceq 'cavalier-strike-dual') {$f.overlap.b} else {$f.strike.ranger.rider}
    $mounted=if ($Request.scenario -ceq 'cavalier-strike-ranger') {$second} else {$f.rider}
    if ($Request.scenario -cnotin @('cavalier-strike-ranger','cavalier-strike-dual','cavalier-strike-company') -or
        ($Request.runId -cne ($Request.scenario.Replace('cavalier-','cav02-')+'-01') -and
            !($Request.scenario -ceq 'cavalier-strike-ranger' -and $Request.runId -cin (Get-KmcStrikeAttempts Registered))) -or
        $f.runId -cne $Request.runId -or $Holder.owner.id -cne $f.rider -or $second -ceq $f.rider -or
        $mounted -cne $f.mounted.atMount.rider -or $Holder.controlOwners -isnot [array]) {throw 'Unexpected second control owner.'}
    foreach ($id in @($Holder.owner.id,$second)) {
        $match=@($Holder.controlOwners | Where-Object {$_.unit -ceq $id})
        if ([string]::IsNullOrWhiteSpace($id) -or $match.Count -ne 1 -or $match[0].facts -isnot [array] -or
            $match[0].facts.Count -ne 2) {throw 'Two independent control rows required.'}
        foreach ($fact in $match[0].facts) {
            $guid=switch -CaseSensitive ($fact.kind) {
                MountCompanion {'f053faad986631688defa003cd7bda0e'}
                MountState {'26151090ad4744ea96dbb7e0537a4a7f'}
                default {throw 'Foreign Ranger control.'}
            }
            if ($fact.guid -cne $guid -or $fact.desired -isnot [bool] -or !$fact.desired) {throw 'Wrong unmounted control.'}
        }
        $id
    }
}

function Assert-KmcMountedChallengeFinalControls($Game) {
    if ($Game.scenario -ceq 'cavalier-strike-cold') {
        $last = $Game.cavalierIsolatedCold.chargeCold.after.controls
        Assert-KmcMountedChallengeCounters $last 1
    } else {
        $last = $Game.cavalierIsolatedCold.combatFixture.mounted.controlsAfterDismount
        Assert-KmcMountedChallengeCounters $last 2 ([int]($Game.scenario -cin @('cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-banner-charge'))) ([int]($Game.scenario -ceq 'cavalier-strike-stop'))
    }
    foreach ($field in @('nativeCastRequestCount','dispatchAcceptedCount','dispatchRejectedCount','registeredRelationshipShellCount','relationshipProcessBindingCount')) {
        $expected = switch ($field) {
            nativeCastRequestCount { $last.requests }
            dispatchAcceptedCount { $last.accepted }
            dispatchRejectedCount { $last.rejected }
            registeredRelationshipShellCount { $last.shells }
            relationshipProcessBindingCount { $last.bindings }
        }
        if (!(Test-KmcManifestJsonInteger $Game.$field) -or $Game.$field -ne $expected) {
            throw "Mounted Challenge final $field differs from its native dismount boundary."
        }
    }
}

function Assert-KmcStrikeArmor($facts,$owner,$root,$expected,$frame) {
    if ($facts.actor -cne $owner -or $facts.entries -isnot [array]) {throw 'Missing charge AC inventory.'}
    if (!(Test-KmcManifestJsonInteger $facts.frame) -or $facts.frame -ne $frame -or
        !(Test-KmcManifestJsonInteger $facts.buff) -or $facts.buff -ne $root -or
        $facts.active -isnot [bool] -or $facts.active -ne [bool]$root) {throw 'Charge armor boundary differs.'}
    $stock=0
    $context=0
    foreach ($entry in $facts.entries) {
        if ($entry -isnot [array] -or $entry.Count -ne 4 -or !(Test-KmcManifestJsonInteger $entry[0]) -or !$entry[0] -or
            !(Test-KmcManifestJsonInteger $entry[2]) -or !(Test-KmcManifestJsonInteger $entry[3])) { throw 'Malformed charge modifier.' }
        if ($entry[1] -cin @('9fbfdc4497a6bfc289c20381bf90dd31','70ed298ac35cf7ea1aab9a0f9a3d4816')) {
            if ($entry[0] -eq $root) {throw 'Charge source disguised as Challenge.'}
            continue
        }
        if ($entry[1] -cne 'f36da144a379d534cad8e21667079066' -or $entry[0] -ne $root) { throw 'Foreign charge AC source.' }
        if ($entry[2] -eq 25) { $context++ }
        elseif ($entry[2] -eq 0 -and $entry[3] -eq -2) { $stock++ }
        else { throw 'Unknown charge modifier.' }
    }
    if ($stock -ne [int]($expected -eq -2) -or $context -gt 1) {throw 'Wrong stock charge penalty count.'}
}

# Raw evidence from the exact L1 producer through an on-foot native L5 Challenge and target removal.
function Assert-KmcCavalierCombatFixtureEvidence($Request, $Cold) {
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    $strikeCase=$Request.scenario -cin @('cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-banner-charge')
    $dual=$Request.scenario -ceq 'cavalier-strike-dual'
    $company=$Request.scenario -ceq 'cavalier-strike-company'
    $ordinary=$Request.scenario -ceq 'cavalier-strike-ranger'
    $miss=$Request.scenario -ceq 'cavalier-strike-miss'
    $chargeSave=$Request.scenario -ceq 'cavalier-strike-save'
    $modernStrike=$Request.runId -cin (Get-KmcStrikeAttempts Modern)
    $foot=$Request.scenario -ceq 'cavalier-strike-foot'
    $strikeTurns=$Request.scenario -cin @('cavalier-strike-rider','cavalier-strike-horse')
    $level = switch -CaseSensitive ($Request.scenario) {
        'cavalier-strike-low' { 2 }
        'cavalier-strike-base' { 3 }
        'cavalier-strike-save' { 3 }
        'cavalier-strike-high' { 12 }
        'cavalier-strike-rider' { 3 }
        'cavalier-strike-horse' { 3 }
        'cavalier-strike-stop' { 3 }
        'cavalier-strike-pounce' { 6 }
        'cavalier-banner-charge' { 6 }
        'cavalier-strike-miss' { 6 }
        'cavalier-strike-dual' { 12 }
        'cavalier-strike-company' { 3 }
        'cavalier-strike-ranger' { 3 }
        'cavalier-strike-foot' { 3 }
        'cavalier-demanding-eleven' { 11 }
        'cavalier-demanding-twelve' { 12 }
        'cavalier-demanding-overlap' { 12 }
        default { 5 }
    }
    $high = $level -ge 11
    $overlapCase = $Request.scenario -ceq 'cavalier-demanding-overlap'
    $mountedCase = $strikeCase -or $Request.scenario -ceq 'cavalier-challenge-mounted'
    $typedCase = $Request.scenario -ceq 'cavalier-challenge-types'
    $rules = $Request.scenario -ceq 'cavalier-challenge-rules'
    $life = $Request.scenario -ceq 'cavalier-challenge-life'
    $spent = $Request.scenario -ceq 'cavalier-challenge-spent'
    $allowedIds = if ($ordinary) { (Get-KmcStrikeAttempts Ranger) } elseif ($foot) { @('cav02-strike-foot-01','cav02-strike-foot-02') } elseif ($Request.scenario -ceq 'cavalier-strike-rider') { @('cav02-strike-rider-01','cav02-strike-rider-02') } elseif ($Request.scenario -ceq 'cavalier-strike-save') { (Get-KmcStrikeAttempts Save) } elseif ($Request.scenario -ceq 'cavalier-banner-charge') { @('cav03-banner-charge-01','cav03-banner-charge-02') } elseif ($Request.scenario -ceq 'cavalier-strike-low') { (Get-KmcStrikeAttempts Low) } elseif ($Request.scenario -ceq 'cavalier-strike-stop') { (Get-KmcStrikeAttempts Stop) } elseif ($strikeCase) { @($Request.scenario.Replace('cavalier-','cav02-') + '-01') } elseif ($typedCase) { @('cav02-challenge-types-01','cav02-challenge-types-02','cav02-challenge-types-03','cav02-challenge-types-04','cav02-challenge-types-05','cav02-challenge-types-06','cav02-challenge-types-07') } elseif ($mountedCase) { @('cav02-challenge-mounted-01','cav02-challenge-mounted-02','cav02-challenge-mounted-03','cav02-challenge-mounted-04') } elseif ($overlapCase) { @('cav02-demanding-overlap-01','cav02-demanding-overlap-02','cav02-demanding-overlap-03','cav02-demanding-overlap-04') } elseif ($high) { @("cav02-demanding-l$level-01","cav02-demanding-l$level-02") } elseif ($life) { @('cav02-challenge-life-01','cav02-challenge-life-02','cav02-challenge-life-03','cav02-challenge-life-04') } elseif ($spent) { @('cav02-challenge-spent-01','cav02-challenge-spent-02') } elseif ($rules) { @('cav02-challenge-rules-01','cav02-challenge-rules-02') } else { @('cav02-challenge-fixture-01','cav02-challenge-fixture-02') }
    if ((!$high -and !$rules -and !$spent -and !$life -and !$mountedCase -and !$typedCase -and $Request.scenario -cne 'cavalier-challenge-fixture') -or $Request.runId -cnotin $allowedIds -or
        $f.runId -cne $Request.runId -or $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or
        $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
        $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
        $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Challenge fixture source, candidate or actor differs.' }
    $ids = @($f.rider,$f.horse,$f.control,$f.foe.id)
    if (@($ids | Select-Object -Unique).Count -ne 4 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) {
        throw 'Challenge fixture requires four distinct native identities.'
    }
    function Assert-FixtureInteger($Value, [long]$Expected, [string]$Label) {
        if (-not (Test-KmcManifestJsonInteger $Value) -or [long]$Value -ne $Expected) { throw "Challenge fixture $Label differs." }
    }
    function Assert-FixtureFlags($Record, [string[]]$Names, [bool]$Expected) {
        foreach ($name in $Names) {
            if ($Record.$name -isnot [bool] -or $Record.$name -ne $Expected) { throw "Challenge fixture $name differs." }
        }
    }
    function Assert-FixtureGrant($Record, [int]$Maximum) {
        Assert-FixtureFlags $Record @('feature') $true
        Assert-FixtureInteger $Record.featureCount 1 'feature count'
        Assert-FixtureInteger $Record.abilities 1 'ability count'
        Assert-FixtureInteger $Record.resourceMax $Maximum 'resource maximum'
        if (-not (Test-KmcManifestJsonInteger $Record.resourceLeft) -or $Record.resourceLeft -lt 0 -or $Record.resourceLeft -gt $Maximum) { throw 'Challenge fixture resource left is invalid.' }
    }
    function Test-FixtureNumber($Value) {
        return (Test-KmcManifestJsonInteger $Value) -or $Value -is [double] -or $Value -is [decimal] -or $Value -is [single]
    }
    function Compare-FixtureReceipt($Before, $After) {
        return (ConvertTo-Json -InputObject $Before -Compress -Depth 12) -ceq (ConvertTo-Json -InputObject $After -Compress -Depth 12)
    }
    # Compare native frames without coercion. Several callbacks can share a Unity tick.
    function Assert-FixtureChronology([string]$Phase, [object[]]$Frames) {
        $previous = -1
        foreach ($frame in $Frames) {
            if (!(Test-KmcManifestJsonInteger $frame) -or $frame -lt 0 -or $frame -lt $previous) {
                throw "Invalid $Phase chronology at frame '$frame' after '$previous'."
            }
            $previous = $frame
        }
    }
    function Assert-CompletedOrder($Attack) {
        $o=$Attack.order
        $roll=$Attack.rolls[0]
        if ($o.actor -cne $roll.actor -or $o.target -cne $roll.target -or
            !(Test-KmcManifestJsonInteger $o.frame) -or !(Test-KmcManifestJsonInteger $roll.frame) -or $o.frame -lt $roll.frame -or
            $o.stopped -isnot [bool] -or $o.stopped -ne ($null -ne $o.before.manual) -or
            ($o.stopped -and ($o.before.manual -cne $roll.target -or $null -ne $o.after.last)) -or
            ($null -ne $o.before.last -and $o.before.last -cne $roll.target) -or
            (!$o.stopped -and $o.before.last -cne $o.after.last) -or $null -ne $o.after.manual) {
            throw 'Completed order actor, target or native stop differs.'
        }
        Assert-FixtureInteger $o.command $Attack.command 'finished order command'
        foreach ($state in @($o.before,$o.after)) {
            Assert-FixtureFlags $state @('idle') $true
            Assert-FixtureFlags $state @('hold') $false
        }
        foreach ($field in @('standard','move','swift','reactions')) {
            if (!(Test-FixtureNumber $o.before.$field) -or !(Test-FixtureNumber $o.after.$field) -or
                $o.before.$field -ne $o.after.$field) { throw "Ending a single attack changed $field." }
        }
    }
    Assert-FixtureGrant $f.initialChallenge 1
    Assert-FixtureInteger $f.initialChallenge.resourceLeft 1 'initial use'
    Assert-FixtureInteger $f.initialChallenge.marks 0 'initial marks'
    Assert-FixtureFlags $f.controlBefore @('feature') $false
    Assert-FixtureInteger $f.controlBefore.abilities 0 'ordinary control ability'
    Assert-FixtureInteger $f.controlBefore.featureCount 0 'ordinary control feature'
    if (-not (Compare-FixtureReceipt $f.controlBefore $f.controlAfter)) { throw 'Challenge fixture ordinary control changed.' }
    $legacy = !$typedCase -and !$mountedCase -and !$high -and !$life -and !$spent -and !$rules -and $Request.commit -cin @('81db0f709055616dcf42fdcf4573db7ef36df009','ed42327e2f8d723dd7fe1d25e7216928eb698d7e')
    if ($rules -or $life -or $high -or $mountedCase) {
        if ($f.weaponObserverErrors -isnot [array] -or $f.weaponObserverErrors.Count -ne 0) { throw 'Challenge weapon observation reported an error.' }
    }
    if (!$legacy -or $null -ne $f.PSObject.Properties['controlIdentityBefore'] -or $null -ne $f.PSObject.Properties['controlIdentityAfter']) {
        foreach ($control in @($f.controlIdentityBefore,$f.controlIdentityAfter)) {
            if ($control.id -cne $f.control -or $control.featureIdentities -isnot [array] -or $control.features -isnot [array] -or
                $control.featureCount -ne $control.featureIdentities.Count -or $control.featureCount -ne $control.features.Count) { throw 'Challenge ordinary control identity is incomplete.' }
            Assert-FixtureFlags $control @('hasPet') $false
            Assert-FixtureInteger $control.cavalierLevel 0 'ordinary control Cavalier level'
        }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'Full ordinary control identity changed.' }
    }
    function Assert-CavalierLevels($Levels,[int]$First=2,[int]$Last=$level,$StartXp=$null,[bool]$CheckDemand=$high) {
        if ($Levels -isnot [array] -or $Levels.Count -ne ($Last - $First + 1)) { throw 'Challenge fixture has the wrong number of native Cavalier levels.' }
        $previousXp = $StartXp
        foreach ($next in $First..$Last) {
            $row = $Levels[$next - $First]
            Assert-FixtureInteger $row.level $next 'level'
            Assert-FixtureInteger $row.classLevel $next 'class level'
            if ($CheckDemand) { Assert-FixtureFlags $row @('demanding') ($next -ge 12) }
            Assert-FixtureInteger $row.builder.nextLevel $next 'builder level'
            if ($row.builder.mode -cne 'LevelUp' -or $row.builder.class -cne 'CavalierClass') { throw 'Challenge fixture builder did not select Cavalier.' }
            Assert-FixtureInteger $row.rate 100 'XP rate'
            if (-not (Test-KmcManifestJsonInteger $row.threshold) -or -not (Test-KmcManifestJsonInteger $row.xpBefore) -or
                $row.xpBefore -lt 0 -or $row.threshold -le $row.xpBefore -or ($null -ne $previousXp -and $row.xpBefore -ne $previousXp)) { throw 'Challenge fixture XP chain differs.' }
            Assert-FixtureInteger $row.xpAfter $row.threshold 'native XP threshold'
            $previousXp = $row.xpAfter
            Assert-FixtureGrant $row.challenge (1 + [int][Math]::Floor(($next - 1) / 3))
            Assert-FixtureInteger $row.challenge.marks 0 'pre-combat marks'
        }
        return $previousXp
    }
    function Assert-FixtureSwiftWrite($Edge) {
        if ($legacy -or $Request.commit -cin @('7c0bc37cfe0d831cbc4b8138e7f5332bc6d29622','83b5653a340eb2f76d953af22ca15fd330c7f73c')) { return }
        if ($Edge.writer -cnotin @('06009120','0600838f') -or !(Test-FixtureNumber $Edge.after) -or
            !(Test-FixtureNumber $Edge.value) -or $Edge.after -ne $Edge.value) {
            throw 'The observed swift write must return from the native setter inside the bound command cooldown method.'
        }
    }
    function Assert-ExtraCavalierCast($cast,$caster,$victim,[int]$uses,[int]$max,[int]$marksBefore) {
        Assert-FixtureGrant $cast.before $max
        Assert-FixtureGrant $cast.after $max
        Assert-FixtureInteger $cast.before.marks $marksBefore 'previous independent mark'
        Assert-FixtureInteger $cast.after.marks ($marksBefore+1) 'second independent mark'
        Assert-FixtureInteger $cast.before.resourceLeft $uses 'pool before independent use'
        Assert-FixtureInteger $cast.after.resourceLeft ($uses-1) 'pool after independent use'
        foreach ($field in @('command','dispatchFrame','finishedFrame')) {
            if (!(Test-KmcManifestJsonInteger $cast.$field)) { throw "Missing second Challenge $field." }
        }
        if ($cast.finishedFrame -lt $cast.dispatchFrame -or $cast.events -isnot [array] -or $cast.events.Count -ne 1 -or
            $cast.events[0].actionType -cne 'Swift' -or $cast.debits -isnot [array] -or $cast.debits.Count -ne 2 -or
            $cast.errors -isnot [array] -or $cast.errors.Count) { throw 'The second Challenge lacks its native command and debits.' }
        foreach ($edge in @($cast.events)+@($cast.debits)) {
            if ($edge.actor -cne $caster -or $edge.target -cne $victim -or !(Test-KmcManifestJsonInteger $edge.frame) -or
                $edge.frame -lt $cast.dispatchFrame -or $edge.frame -gt $cast.finishedFrame) { throw 'Unrelated second cast event.' }
            Assert-FixtureInteger $edge.command $cast.command 'second cast command'
        }
        $swift=@($cast.debits | Where-Object kind -ceq 'swift')
        $daily=@($cast.debits | Where-Object kind -ceq 'resource')
        if ($swift.Count -ne 1 -or $swift[0].token -cne '0600c3bb' -or !(Test-FixtureNumber $swift[0].before) -or
            $swift[0].before -ne 0 -or !(Test-FixtureNumber $swift[0].value) -or $swift[0].value -le 0 -or
            $daily.Count -ne 1 -or $daily[0].token -cne '06001eb1' -or $daily[0].resource -cne '41793a4d36279bbceeca0b2d0a3eaa6f') {
            throw 'Wrong native debit for independent Challenge.'
        }
        Assert-FixtureSwiftWrite $swift[0]
        Assert-FixtureInteger $daily[0].before $uses 'native second cast balance'
        Assert-FixtureInteger $daily[0].amount 1 'native second cast debit'
    }
    $previousXp = Assert-CavalierLevels $f.levels
    $foeBlueprint = if ($typedCase -or $life) { '63276a7a516ffbf4abc8b94d0874200a' } else { 'e7aa96d15a45238438ae4cfb476f6bb9' }
    if ($f.foe.blueprint -cne $foeBlueprint -or $f.foe.group -cne ('KMC.RuntimeHostile.' + $Request.runId) -or
        -not (Test-FixtureNumber $f.foe.distance) -or $f.foe.distance -lt 7 -or $f.foe.distance -gt 10) { throw 'Challenge fixture foe or placement differs.' }
    if ($dual -or $modernStrike -or $Request.runId -cin @('cav02-strike-foot-02','cav02-strike-ranger-02')) {
        $spot=$f.strike.placement
        if ($spot.caster -cne $f.rider -or $spot.target -cne $f.foe.id) {throw 'Charge placement has foreign participants.'}
        Assert-FixtureChronology 'charge setup' @($spot.frame,$f.dispatchFrame)
        foreach ($v in @('before','proposed','atSpawn','actual')) {
            if ($spot.$v -isnot [array] -or $spot.$v.Count -ne 3 -or @($spot.$v|Where-Object {!(Test-FixtureNumber $_)}).Count) {
                throw 'Invalid charge point.'
            }
        }
        function Get-RecordedDistance($a,$b) {
            $sum=0.0
            foreach ($axis in 0,1,2) { $sum+=[Math]::Pow(([double]$a[$axis]-[double]$b[$axis]),2) }
            [Math]::Sqrt($sum)
        }
        $proposed=Get-RecordedDistance $spot.before $spot.proposed
        if ([Math]::Abs((Get-RecordedDistance $spot.atSpawn $spot.actual)-$f.foe.distance) -gt .001 -or
            ($foot -and ($proposed -lt 7.249 -or $proposed -gt 8.101)) -or
            ($ordinary -and ($proposed -lt 7.499 -or $proposed -gt 9.001))) {throw 'Charge placement or origin mismatch.'}
        if ($Request.runId -cin (Get-KmcStrikeAttempts Corridor)) {
            function Assert-LanePoint($value) {
                if ($value -isnot [array] -or $value.Count -ne 3 -or @($value|Where-Object {!(Test-FixtureNumber $_)}).Count) {
                    throw 'Malformed Ranger position.'
                }
            }
            $rg=$f.strike.ranger
            $reg=$f.strike.registration
            Assert-LanePoint $reg.hireAt
            Assert-LanePoint $reg.enteredAt
            foreach ($k in 'initialArea','initialParty') {
                if (!(Test-KmcManifestJsonInteger $reg.$k) -or $reg.$k -notin 0,1) {throw 'Invalid hire registration.'}
            }
            if ($reg.initialState -isnot [bool] -or $reg.initialActive -isnot [bool] -or $reg.fresh -isnot [bool] -or
                $reg.fresh -ne (!$reg.initialArea -and !$reg.initialParty -and !$reg.initialState -and !$reg.initialActive)) {throw 'Ambiguous initial placement.'}
            Assert-LanePoint $reg.activeAt
            Assert-LanePoint $reg.settledAt
            Assert-FixtureChronology 'hire field entry' @($reg.field,$reg.activeFrame,$reg.settledFrame,$reg.stages[0].frame)
            if ($reg.fresh) {Assert-LanePoint $reg.initialPlacement}
            elseif ($reg.PSObject.Properties['initialPlacement']) {throw 'Registered hire was relocated.'}
            if ($reg.PSObject.Properties['move']) {
                Assert-LanePoint $reg.moveTo
                if ($reg.fresh -or !(Test-KmcManifestJsonInteger $reg.move) -or !$reg.move) {throw 'Wrong hire movement.'}
                Assert-FixtureChronology 'hire command' @($reg.activeFrame,$reg.moveFinished,$reg.settledFrame)
            } elseif ((Get-RecordedDistance $reg.activeAt $reg.settledAt) -gt .001) {throw 'Unattributed hire movement.'}
            $flanks=$Request.runId -cin (Get-KmcStrikeAttempts Flanks)
            $phases=@('approach','spawnCheck')
            if ($flanks) {
                $phases+='targetCheck'
                Assert-FixtureFlags $f.strike @('allowed','clicked') $true
                Assert-FixtureChronology 'Ranger targeting' @($spot.frame,$rg.ready,$f.strike.policyFrame,$f.strike.click)
                if ($f.strike.policy -cne 'Mounted Charge is available.') {throw 'Ranger policy refusal.'}
            }
            foreach ($key in $phases) {
                $lane=$f.strike.$key
                $post=$key -cne 'approach'
                $aim=$key -ceq 'targetCheck'
                if ($lane.mover -cne $rg.horse -or $lane.rider -cne $rg.rider -or $lane.caster -cne $f.rider -or
                    !(Test-FixtureNumber $lane.radius) -or $lane.radius -le 0 -or $lane.bodies -isnot [array] -or
                    $lane.points -isnot [array] -or $lane.points.Count -lt 1 -or $lane.points.Count -gt 72 -or
                    ($post -and ($lane.target -cne $f.foe.id -or $lane.points.Count -ne 1))) {throw 'Wrong corridor participants.'}
                Assert-FixtureInteger $lane.frame $(if($aim){$f.strike.policyFrame}else{$spot.frame}) 'charge corridor frame'
                if ($flanks) {
                    Assert-FixtureFlags $lane @('horseView','targetView','riderView') $true
                    Assert-FixtureFlags $lane @('prefab') (!$post)
                    if ($lane.blueprint -cne $f.foe.blueprint -or $lane.weapon -cne $rg.weapon -or $lane.PSObject.Properties['changed']) {
                        throw 'Changed Ranger geometry.'
                    }
                    foreach ($k in 'reach','targetRadius','radius','minimum','maximum') {
                        if (!(Test-FixtureNumber $lane.$k) -or !($lane.$k -gt 0) -or
                            ($k -ne 'maximum' -and $lane.$k -ne $f.strike.approach.$k)) {throw "Missing or changed Ranger $k."}
                    }
                    if ($lane.turnSetting -isnot [bool] -or $lane.turnSetting -ne $f.strike.approach.turnSetting -or
                        !(Test-FixtureNumber $lane.baseRange) -or $lane.baseRange -le 0 -or
                        (!$lane.turnSetting -and [Math]::Abs($lane.baseRange-3.048) -gt .001) -or
                        [Math]::Abs($lane.minimum-$lane.radius-$lane.targetRadius-$lane.baseRange) -gt .001) {throw 'Wrong Ranger minimum.'}
                    if ($post) {
                        Assert-LanePoint $lane.targetAt
                        if (!$aim -and (Get-RecordedDistance $lane.targetAt $spot.actual) -gt .001) {throw 'Ranger spawn position differs.'}
                    }
                }
                Assert-LanePoint $lane.origin
                Assert-LanePoint $lane.casterAt
                Assert-LanePoint $lane.riderAt
                $at=if ($post) {$spot.atSpawn} else {$spot.before}
                $to=if ($aim) {$lane.targetAt} elseif ($post) {$spot.actual} else {$spot.proposed}
                if (!$aim -and (Get-RecordedDistance $lane.casterAt $at) -gt .001) {throw 'Charge origin differs.'}
                $p=$lane.points[-1]
                foreach ($v in 'wanted','clamped','point') {Assert-LanePoint $p.$v}
                foreach ($v in 'range','travel','clearance') {if (!(Test-FixtureNumber $p.$v)) {throw 'Missing clearance.'}}
                Assert-FixtureFlags $p @('walk','projected','trace') $true
                $x=$to[0]-$lane.origin[0]
                $z=$to[2]-$lane.origin[2]
                $length=[Math]::Sqrt($x*$x+$z*$z)
                $chosen=if ($post) {$p.wanted} else {$p.clamped}
                if (!$post -and $Request.runId -cin (Get-KmcStrikeAttempts Ground)) {
                    Assert-LanePoint $p.radial
                    $ring=Get-RecordedDistance $lane.origin $p.radial
                    if (!(Test-FixtureNumber $p.surfaceRange) -or $p.surfaceRange -lt 7.5 -or $p.surfaceRange -gt 9 -or
                        [Math]::Abs($p.surfaceRange-(Get-RecordedDistance $lane.casterAt $p.wanted)) -gt .001 -or
                        [Math]::Abs($p.radial[1]-$lane.origin[1]) -gt .001 -or
                        [Math]::Abs($p.radial[0]-$p.wanted[0]) -gt .001 -or [Math]::Abs($p.radial[2]-$p.wanted[2]) -gt .001 -or
                        !(@(7.5,8.0,9.0) | Where-Object {[Math]::Abs($ring-$_) -le .001})) {throw 'Grounded Ranger proposal differs.'}
                }
                if ($p.reason -cne 'clear' -or $p.range -lt 7.5 -or $p.range -gt 9 -or $p.travel -lt 7 -or $p.clearance -le .1 -or
                    (Get-RecordedDistance $p.point $to) -gt .001 -or (Get-RecordedDistance $chosen $to) -gt .001 -or
                    (Get-RecordedDistance $p.wanted $p.clamped) -gt .3001 -or [Math]::Abs($length-$p.travel) -gt .001 -or
                    [Math]::Abs((Get-RecordedDistance $lane.casterAt $to)-$p.range) -gt .001) {throw 'Charge lane rejected.'}
                $reasons=@('caster','node','projection','trace','travel','body','clear')
                if ($flanks) {$reasons+=@('flank','range')}
                $tally=@{}
                foreach ($proposal in $lane.points) {
                    $why=$proposal.reason
                    if ($why -cnotin $reasons) {throw 'Unknown lane result.'}
                    if ($flanks) {
                        foreach ($v in 'point','endpoint','ground') { Assert-LanePoint $proposal.$v }
                        foreach ($k in 'distance','travel') {if (!(Test-FixtureNumber $proposal.$k)) {throw "Missing proposal $k."}}
                        foreach ($axis in 0,2) {
                            if ([Math]::Abs($proposal.ground[$axis]-$proposal.point[$axis]) -gt .001) {throw 'Changed terrain projection.'}
                        }
                        $dx=$proposal.point[0]-$lane.origin[0]
                        $dz=$proposal.point[2]-$lane.origin[2]
                        if (!$post) {
                            Assert-LanePoint $proposal.radial
                            Assert-LanePoint $proposal.wanted
                            $ring=Get-RecordedDistance $lane.origin $proposal.radial
                            if ([Math]::Abs($proposal.radial[0]-$proposal.wanted[0]) -gt .001 -or
                                [Math]::Abs($proposal.radial[2]-$proposal.wanted[2]) -gt .001 -or
                                [Math]::Abs($proposal.radial[1]-$lane.origin[1]) -gt .001 -or
                                !(@(7.5,8.0,9.0) | Where-Object {[Math]::Abs($ring-$_) -le .001})) {throw 'Missing arc projection.'}
                        }
                        if ([Math]::Abs([Math]::Sqrt($dx*$dx+$dz*$dz)-$proposal.travel) -gt .001 -or $proposal.trace -isnot [bool] -or
                            [Math]::Abs($proposal.distance-(Get-RecordedDistance $lane.origin $proposal.point)) -gt .001 -or
                            ($proposal.trace -and (Get-RecordedDistance $proposal.endpoint $proposal.point) -gt .001)) {throw 'Wrong route endpoint.'}
                        if (!$proposal.trace) {
                            if ($why -cin 'flank','clear' -or $proposal.PSObject.Properties['flanks']) {throw 'Missing centre line.'}
                        } else {
                            $stop=$proposal.travel-$lane.radius-$lane.targetRadius-$lane.reach
                            $offset=$lane.radius*.8
                            $step=[Math]::Max($lane.radius*.5,.25)
                            Assert-LanePoint $proposal.landing
                            foreach ($k in 'stop','lastAlong','lastOffset') {if (!(Test-FixtureNumber $proposal.$k)) {throw "Missing flank $k."}}
                            if ($proposal.flanks -isnot [bool] -or !(Test-KmcManifestJsonInteger $proposal.samples) -or
                                [Math]::Abs($stop-$proposal.stop) -gt .001 -or $proposal.travel -le 0) {throw 'Missing Ranger footprint.'}
                            foreach ($axis in 0,1,2) {
                                $expected=$lane.origin[$axis]+($proposal.point[$axis]-$lane.origin[$axis])*[Math]::Max(0.0,$stop)/$proposal.travel
                                if ([Math]::Abs($proposal.landing[$axis]-$expected) -gt .001) {throw 'Wrong Ranger landing.'}
                            }
                            if ($proposal.flanks) {
                                if ($why -ceq 'flank' -or $proposal.PSObject.Properties['blocked']) {throw 'Blocked clear corridor.'}
                                if ($stop -gt $lane.radius) {
                                    # Floating accumulation can place one pre-landing pair exactly on the boundary.
                                    $last=$lane.radius+($proposal.samples/2-2)*$step
                                    if ($proposal.samples -lt 4 -or $proposal.samples%2 -or $last -gt $stop+.001 -or $last+$step -lt $stop-.001 -or
                                        [Math]::Abs($proposal.lastAlong-$stop) -gt .001 -or [Math]::Abs($proposal.lastOffset+$offset) -gt .001) {
                                        throw 'Incomplete flank sampling.'
                                    }
                                } elseif ($proposal.samples -ne 0) {throw 'Unexpected short flank.'}
                            } else {
                                $hit=$proposal.blocked
                                Assert-LanePoint $hit.wanted
                                Assert-LanePoint $hit.actual
                                if ($why -ceq 'clear' -or $proposal.samples -lt 1 -or !(Test-FixtureNumber $hit.along) -or
                                    !(Test-FixtureNumber $hit.offset) -or $hit.along -ne $proposal.lastAlong -or $hit.offset -ne $proposal.lastOffset -or
                                    $hit.along -gt $stop+.001 -or $hit.along -lt $lane.radius-.001 -or
                                    [Math]::Abs($hit.offset-$(if ($proposal.samples%2){$offset}else{-$offset})) -gt .001 -or
                                    [Math]::Pow($hit.actual[0]-$hit.wanted[0],2)+[Math]::Pow($hit.actual[2]-$hit.wanted[2],2) -lt .00249) {
                                    throw 'Invalid flank obstruction.'
                                }
                                $stepAt=$lane.radius+[Math]::Floor(($proposal.samples-1)/2)*$step
                                $expectedAlong=[Math]::Min([double]$stop,$stepAt)
                                if ($stop -le $lane.radius -or $stepAt-$step -gt $stop+.001 -or
                                    [Math]::Abs($expectedAlong-$hit.along) -gt .001) {throw 'Wrong first blocked sample.'}
                                foreach ($axis in 0,1,2) {
                                    $center=$lane.origin[$axis]+($proposal.point[$axis]-$lane.origin[$axis])*$hit.along/$proposal.travel
                                    $side=@((-$dz),0,$dx)[$axis]*$hit.offset/$proposal.travel
                                    if ([Math]::Abs($hit.wanted[$axis]-$center-$side) -gt .001) {throw 'Wrong blocked flank position.'}
                                }
                            }
                            if ($why -ceq 'clear' -and ($stop -le $lane.radius -or $proposal.distance -lt $lane.minimum -or $proposal.distance -gt $lane.maximum)) {
                                throw 'Outside Ranger reach.'
                            }
                        }
                    }
                    $tally[$why]++
                }
                if ($tally.clear -ne 1 -or $tally.Count -ne @($lane.reasons.PSObject.Properties).Count) {throw 'Corridor tally.'}
                foreach($why in $tally.Keys){Assert-FixtureInteger $lane.reasons.$why $tally[$why] 'proposal count'}
                if ($lane.party -isnot [array] -or $f.rider -cnotin $lane.party -or $f.control -cnotin $lane.party -or
                    @($lane.party|Sort-Object -Unique).Count -ne $lane.party.Count) {throw 'Missing party membership.'}
                $gaps=@{}
                foreach ($body in $lane.bodies) {
                    Assert-LanePoint $body.at
                    if (!$body.id -or $gaps.ContainsKey($body.id) -or $body.id -cin @($rg.rider,$rg.horse,$f.foe.id) -or
                        !(Test-FixtureNumber $body.radius) -or $body.radius -lt 0 -or $body.party -isnot [bool]) {throw 'Charge body mismatch.'}
                    if ($body.party -ne ($body.id -cin $lane.party) -or
                        ($body.id -ceq $f.rider -and (Get-RecordedDistance $body.at $lane.casterAt) -gt .001)) {throw 'Body attribution.'}
                    $u=$body.at[0]-$lane.origin[0]
                    $v=$body.at[2]-$lane.origin[2]
                    $limit=$body.radius+$lane.radius
                    $project=($u*$x+$v*$z)/($length*$length)
                    $factor=[Math]::Max(0.0,[Math]::Min(1.0,$project))
                    if ($project -le 0 -and [Math]::Sqrt($u*$u+$v*$v) -gt $limit) {$factor=.5/$length}
                    $gap=[Math]::Sqrt([Math]::Pow($u-$factor*$x,2)+[Math]::Pow($v-$factor*$z,2))-$limit
                    if ($gap -le .1 -or $gap -lt $p.clearance-.001) {throw 'Obstructed Ranger corridor.'}
                    $gaps[$body.id]=$gap
                }
                if (@($lane.party|Where-Object {!$gaps.ContainsKey($_)}).Count -or !$gaps.ContainsKey($f.rider) -or !$gaps.ContainsKey($f.horse) -or !$gaps.ContainsKey($p.nearest) -or
                    [Math]::Abs($gaps[$p.nearest]-$p.clearance) -gt .001) {throw 'Unattributed minimum gap.'}
            }
        }
    }
    Assert-FixtureFlags $f.foe @('noLoot','noXp','hostile') $true
    Assert-FixtureInteger $f.foe.durability $(if ($high) { 4096 } elseif (!$chargeSave -and ($rules -or $mountedCase)) { 128 } else { 0 }) 'temporary durability'
    $maximum = 1 + [int][Math]::Floor(($level - 1) / 3)
    Assert-FixtureGrant $f.beforeCommand $maximum
    Assert-FixtureGrant $f.afterCommand $maximum
    Assert-FixtureFlags $f.beforeCommand @('visible','canTarget','available') $true
    Assert-FixtureFlags $f.beforeCommand @('onFoot') (!$mountedCase -or $ordinary -or $foot)
    Assert-FixtureFlags $f.beforeCommand @('turnBased') $strikeTurns
    if ($legacy -or $Request.commit -ceq '7c0bc37cfe0d831cbc4b8138e7f5332bc6d29622') {
        Assert-FixtureFlags $f.beforeCommand @('saveAllowedInCombat') $false
    } else {
        Assert-FixtureFlags $f.beforeCommand @('saveAllowedInCombat') $true
        $scope=$f.beforeCommand.combatSaveScope
        Assert-FixtureFlags $scope @('partyInCombat','riderInCombat','targetInCombat') $true
        Assert-FixtureFlags $scope @('pairedCombatBlocksSave') $false
        Assert-FixtureInteger $scope.entries 1 'isolated entry count during combat'
        Assert-FixtureInteger $scope.writableEntries 0 'isolated writable entries during combat'
        Assert-FixtureInteger $scope.admittedLoads 1 'single loaded Manual'
        Assert-FixtureInteger $scope.admittedWrites 0 'admitted writes during combat'
        Assert-FixtureInteger $scope.saveRequests 0 'save requests before the cast'
    }
    Assert-FixtureFlags $f.afterCommand @('acted','finished') $true
    Assert-FixtureInteger $f.beforeCommand.marks 0 'prior mark count'
    if ($spent -or $chargeSave) {
        $cp = $f.checkpoint
        $cap=if ($chargeSave) {1} else {2}
        $slot=if ($chargeSave) {'KMC_CAV_CHARGE'} else {'KMC_CAV_SPENT'}
        foreach ($record in @($f.dailyAfterSetup,$cp.before,$cp.after)) { Assert-FixtureGrant $record $cap }
        Assert-FixtureInteger $f.dailyAfterSetup.resourceLeft $cap 'daily allowance before combat'
        Assert-FixtureInteger $f.afterCommand.resourceLeft ($cap-1) 'spent use before combat ended'
        Assert-FixtureInteger $cp.before.resourceLeft ($cap-1) 'spent use at save'
        Assert-FixtureInteger $cp.before.marks ([int]$chargeSave) 'marks at save'
        if ($chargeSave) { Assert-KmcChargeSave $f $src }
        Assert-FixtureFlags $cp @('saveAllowed') $true
        Assert-FixtureFlags $cp @('inCombat') $chargeSave
        foreach ($key in @('callbacks','loads','writes')) { Assert-FixtureInteger $cp.$key 1 "checkpoint $key" }
        Assert-FixtureInteger $cp.nativeNumber 2 'native Manual slot'
        if (!(Compare-FixtureReceipt $cp.before $cp.after) -or $cp.inputSha256 -cne $src.manual.sha256 -or
            $cp.manual.fileName -cne "Manual_2_$slot.zks" -or $cp.manual.internalName -cne $slot -or
            $cp.manual.gameId -cne $src.manual.gameId -or $cp.manual.gameName -cne $src.manual.gameName -or $cp.manual.area -cne $src.manual.area -or
            $cp.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or $cp.manual.sha256 -ceq $src.manual.sha256 -or
            !(Test-KmcManifestJsonInteger $cp.manual.length) -or $cp.manual.length -le 0 -or
            !(Test-KmcManifestJsonInteger $cp.requestedFrame) -or !(Test-KmcManifestJsonInteger $cp.completedFrame) -or
            $cp.requestedFrame -lt $f.afterCommand.frame -or $cp.completedFrame -le $cp.requestedFrame -or
            $cp.owner.id -cne $src.ownerId -or $cp.pet.id -cne $src.petId -or $cp.pet.master -cne $src.ownerId -or
            $cp.pet.blueprint -cne '4016c7db400ab721ff125aef9e65e202' -or $cp.owner.ownedPets -ne 1 -or
            @($cp.owner.classes).Count -ne 1 -or $cp.owner.classes[0] -cne "CavalierClass:$level" -or $cp.benefits -isnot [array]) {
            throw 'Challenge checkpoint archive, actor identity, or spent resource differs.'
        }
    }
    Assert-FixtureInteger $f.afterCommand.marks 1 'delivered mark count'
    if ($f.beforeCommand.resourceLeft -lt 1 -or $f.afterCommand.resourceLeft -ne ($f.beforeCommand.resourceLeft - 1) -or
        $f.afterCommand.caster -cne $f.rider -or $f.afterCommand.markedTarget -cne $f.foe.id -or
        -not (Test-FixtureNumber $f.beforeCommand.swift) -or $f.beforeCommand.swift -ne 0 -or
        -not (Test-FixtureNumber $f.peakSwift) -or $f.peakSwift -le 0 -or
        $f.events -isnot [array] -or $f.events.Count -ne 1 -or $f.events[0].actionType -cne 'Swift' -or
        $f.debits -isnot [array] -or $f.debits.Count -ne 2 -or $f.observerErrors -isnot [array] -or $f.observerErrors.Count -ne 0) {
        throw 'Challenge fixture requires one acted native swift and one daily use on the owned target.'
    }
    if (-not (Test-KmcManifestJsonInteger $f.command) -or -not (Test-KmcManifestJsonInteger $f.dispatchFrame) -or
        -not (Test-KmcManifestJsonInteger $f.afterCommand.frame)) { throw 'Challenge fixture command identity or frames missing.' }
    foreach ($boundary in @($f.events) + @($f.debits)) {
        if ($boundary.actor -cne $f.rider -or $boundary.target -cne $f.foe.id -or -not (Test-KmcManifestJsonInteger $boundary.command) -or
            $boundary.command -ne $f.command -or -not (Test-KmcManifestJsonInteger $boundary.frame) -or
            $boundary.frame -lt $f.dispatchFrame -or $boundary.frame -gt $f.afterCommand.frame) { throw 'Challenge fixture command boundary differs.' }
    }
    $swift = @($f.debits | Where-Object kind -ceq 'swift')
    $use = @($f.debits | Where-Object kind -ceq 'resource')
    if ($swift.Count -ne 1 -or $use.Count -ne 1 -or $swift[0].token -cne '0600c3bb' -or $use[0].token -cne '06001eb1' -or
        -not (Test-FixtureNumber $swift[0].before) -or $swift[0].before -ne 0 -or -not (Test-FixtureNumber $swift[0].value) -or
        $swift[0].value -le 0 -or $f.peakSwift -gt $swift[0].value -or $use[0].resource -cne '41793a4d36279bbceeca0b2d0a3eaa6f') { throw 'Challenge fixture native debit boundary differs.' }
    Assert-FixtureSwiftWrite $swift[0]
    Assert-FixtureInteger $use[0].amount 1 'native resource debit'
    Assert-FixtureInteger $use[0].before $f.beforeCommand.resourceLeft 'resource at native Spend'
    Assert-FixtureInteger $f.beforeCombat.riderXp $previousXp 'post-level XP'
    if ($f.beforeCombat.inventory -isnot [array] -or -not (Test-KmcManifestJsonInteger $f.beforeCombat.mainXp) -or
        -not (Test-KmcManifestJsonInteger $f.beforeCombat.money) -or -not (Compare-FixtureReceipt $f.beforeCombat $f.afterCombat) -or
        $null -ne $f.markAfterRemoval) { throw 'Challenge fixture left reward or mark residue.' }
    if ($f.cleanup.errors -isnot [array] -or $f.cleanup.errors.Count -ne 0) { throw 'Challenge fixture cleanup faulted.' }
    Assert-FixtureFlags $f.cleanup @('targetRemoved','groupRemoved','factionRemoved','memoryRemoved','brainReleased','sleeplessReleased','aiRestored','pairAiRestored','pauseRestored') $true
    if ($typedCase) {
        $t=$f.types
        $deliveryCase=$f.runId -cnotin @('cav02-challenge-types-01','cav02-challenge-types-02','cav02-challenge-types-03',
            'cav02-challenge-types-04','cav02-challenge-types-05','cav02-challenge-types-06')
        Assert-FixtureGrant $f.dailyBeforeSetup 2
        Assert-FixtureGrant $f.dailyAfterSetup 2
        Assert-FixtureInteger $f.dailyBeforeSetup.resourceLeft $f.levels[-1].challenge.resourceLeft 'provisioning start'
        Assert-FixtureInteger $f.dailyBeforeSetup.marks 0 'marks before provisioning'
        Assert-FixtureInteger $f.dailyAfterSetup.marks 0 'marks after provisioning'
        Assert-FixtureInteger $f.dailyAfterSetup.resourceLeft 2 'full L5 setup'
        Assert-FixtureInteger $f.beforeCommand.resourceLeft 2 'pool after setup'
        Assert-FixtureInteger $f.afterCommand.resourceLeft 1 'pool after skeleton'
        if ($t.secondCast.command -eq $f.command) { throw 'Construct reused the first paid command.' }
        $first=$f.foe.id
        $second=$t.construct.id
        if ($second -isnot [string] -or [string]::IsNullOrWhiteSpace($second) -or $second -cin $ids) { throw 'Duplicate typed opponent identity.' }
        foreach ($set in @(@($t.undead,$first,$foeBlueprint,'19a2d9e58d916d04db4cd7ad2c7a3ee2','734a29b693e9ec346ba2951b27987e33','118fdd03e569a66459ab01a20af6811a',$true,''),
            @($t.construct,$second,'19a8d635157d1814fb55fe270e1b5ccc','fd66bdea5c33e5f458e929022322e6bf','fd389783027d63343b4a5634bd81645f','10687d9b0cc29d54cb86a06c07f1400e',$false,'-bystander'))) {
            $subject,$id,$bp,$cls,$fact,$weapon,$undead,$suffix=$set
            if ($subject.id -cne $id -or $subject.blueprint -cne $bp -or $subject.class -cne $cls -or $subject.fact -cne $fact -or
                $subject.weapon -cne $weapon -or $subject.group -cne ('KMC.RuntimeHostile.'+$Request.runId+$suffix) -or
                !(Test-KmcManifestJsonInteger $subject.hp) -or $subject.hp -le 1 -or
                !(Test-KmcManifestJsonInteger $subject.level) -or $subject.level -lt 1) { throw 'Stock hostile class, weapon or native identity differs.' }
            Assert-FixtureFlags $subject @('undead') $undead
            Assert-FixtureFlags $subject @('hasFact','conscious','hostile','noLoot','noXp') $true
            Assert-FixtureInteger $subject.durability 0 'typed temporary HP'
        }
        $area=$t.area
        $flask='fd56596e273d1ff49a8c29cc9802ae6e'
        $spell='ccecb2d7053d7d149bb1f295f54d1f30'
        if ($area.actor -cne $f.rider -or $area.main -cne $second -or $area.nativeSelector -cne 'Kingmaker.UnitLogic.Abilities.Components.AbilityTargetsAround' -or
            !(Test-FixtureNumber $area.radius) -or [Math]::Abs($area.radius-1.524) -gt .01 -or !(Test-FixtureNumber $area.distance) -or
            $area.distance -le 0 -or $area.distance -gt $area.radius -or $area.events -isnot [array] -or $area.errors -isnot [array] -or $area.errors.Count) {
            throw 'The marked secondary victim is outside the observed stock area.'
        }
        foreach ($field in @('context','process','command','item')) {
            if (!(Test-KmcManifestJsonInteger $area.$field) -or $area.$field -eq 0) { throw "The area control lacks $field." }
        }
        Assert-FixtureFlags $area @('acted') $true
        # Run IDs already passed the exact selection list. Keep only historical omissions.
        if ($f.runId -cnotin @('cav02-challenge-types-01','cav02-challenge-types-02')) {
            if ($f.runId -cne 'cav02-challenge-types-03') {
                if ($f.runId -cne 'cav02-challenge-types-04') {
                    Assert-FixtureFlags $t @('combatBetween') $true
                    if ($t.markedBetween -cne $second) { throw 'Lost construct mark between withdrawals.' }
                    if ($t.withdrawals -isnot [array] -or $t.withdrawals.Count -ne 2) { throw 'Missing typed withdrawals.' }
                    foreach ($i in 0,1) {
                        $row=$t.withdrawals[$i]
                        $subject=@($t.undead,$t.construct)[$i]
                        if ($row.rider -cne $f.rider -or $row.target -cne $subject.id -or $row.group -cne $subject.group -or
                            $row.faction -cne '6e3318c9f3f1b044c8e72823ba2f9000') { throw 'Wrong withdrawal identity or neutral faction.' }
                        Assert-FixtureInteger $row.frame $t.withdrawFrame 'native withdrawal'
                        Assert-FixtureFlags $row @('memoryRemoved','conscious','registered') $true
                        Assert-FixtureFlags $row @('hostile') $false
                        if ($f.runId -cne 'cav02-challenge-types-05') {
                            Assert-FixtureFlags $row @('unitAttacksPlayer') $false
                            # One cached membership cannot predict both directions of IsEnemy.
                            if ($row.cachedPlayer -isnot [bool] -or $row.immediateHostile -isnot [bool]) {
                                throw 'Missing native withdrawal cache observation.'
                            }
                            Assert-FixtureInteger $row.cachedCount 0 'settled attack factions'
                            Assert-FixtureInteger $row.observedFrame $t.endFrame 'withdrawal recheck'
                            if ($row.observedFrame -le $row.frame) { throw 'Withdrawal lacks a later native update.' }
                        }
                    }
                }
                if (!(Test-FixtureNumber $t.projectedBodies) -or $t.projectedBodies -le 0 -or
                    $t.projectedBodies -ge $area.distance) { throw 'Missing projected body clearance.' }
                Assert-FixtureChronology 'isolated flask' @($area.endFrame,$t.itemSettledFrame,$t.closures[0].frame)
                foreach ($sample in @($area.beforeSelector,$area.afterSelector)) {
                    Assert-FixtureInteger $sample.count 2 'native area count'
                    if ($sample.targets -isnot [array] -or $sample.targets.Count -ne 2 -or
                        $first -cnotin $sample.targets -or $second -cnotin $sample.targets -or
                        !(Test-FixtureNumber $sample.bodyRadius) -or !(Test-FixtureNumber $sample.horizontal) -or
                        $sample.bodyRadius -le 0 -or $sample.horizontal -le $sample.bodyRadius -or $sample.horizontal -gt $area.radius) {
                        throw 'Missing native two-target query or clearance.'
                    }
                }
                Assert-FixtureInteger $area.beforeSelector.frame $area.startFrame 'flask aim frame'
                Assert-FixtureInteger $area.afterSelector.frame $area.endFrame 'flask settlement frame'
            }
            $ready=$f.types.readiness
            $boundaries=$area.boundaries
            if ($ready -isnot [array] -or $ready.Count -ne 2 -or $ready[1] -le $ready[0] -or
                $boundaries -isnot [array] -or $boundaries.Count -lt 2 -or $boundaries.Count -gt 32 -or
                $area.endEvents -isnot [array] -or $area.endEvents.Count -ne 1) { throw 'Missing item command boundaries.' }
            $end=$area.endEvents[0]
            Assert-FixtureChronology 'ready and ended flask' @($ready[0],$ready[1],$area.startFrame,$end.frame,$area.endFrame)
            $previous=$area.startFrame
            foreach ($point in $boundaries) {
                Assert-FixtureChronology 'flask command samples' @($previous,$point.frame,$area.endFrame)
                $previous=$point.frame
                Assert-FixtureFlags $point @('exact') $true
                if ($point.actor -cne $f.rider -or $point.command -ne $area.command -or $point.target -cne $second -or
                    $point.item -ne $area.item -or !(Test-FixtureNumber $point.distance) -or $point.distance -le 0 -or
                    !(Test-KmcManifestJsonInteger $point.animation) -or $point.handsBusy -isnot [bool] -or
                    $point.canAct -isnot [bool]) { throw 'Wrong observed item command.' }
            }
            Assert-FixtureFlags $boundaries[0] @('acted','finished') $false
            Assert-FixtureFlags $boundaries[-1] @('acted','finished','processEnded') $true
            Assert-FixtureInteger $boundaries[0].frame $area.startFrame 'item command click'
            Assert-FixtureInteger $boundaries[-1].frame $area.endFrame 'item terminal frame'
            Assert-FixtureInteger $boundaries[0].itemCount $area.before 'initial flask stack'
            Assert-FixtureInteger $boundaries[-1].itemCount $area.after 'terminal flask stack'
            Assert-FixtureInteger $boundaries[-1].process $area.process 'observed cast process'
            Assert-FixtureFlags $end @('acted') $true
            if ($end.command -ne $area.command -or $end.actor -cne $f.rider -or $end.target -cne $second -or
                $end.process -ne $area.process -or $end.result -ceq 'Interrupt' -or $end.result -cne $boundaries[-1].result) {
                throw 'Flask command ended without exact delivery.'
            }
        }
        if ($area.resolved -cne $second -or $area.selectionBefore -isnot [array] -or $area.selectionAfter -isnot [array] -or
            !(Compare-FixtureReceipt $area.selectionBefore $area.selectionAfter) -or $area.shell.executor -cne $f.rider -or
            $area.shell.spell.blueprint -cne $spell -or $area.shell.spell.sourceItem -ne $area.item) {
            throw 'Stock flask click, exact shell or restored selection differs.'
        }
        Assert-FixtureFlags $area.shell @('started','acted','finished','processEnded') $true
        Assert-FixtureFlags $area.shell @('ignoreCooldown') $false
        Assert-FixtureInteger $area.shell.identity $area.command 'stock flask command identity'
        Assert-FixtureInteger $area.shell.process $area.process 'stock flask process identity'
        Assert-FixtureInteger $area.before 2 'equipped area consumables'
        Assert-FixtureInteger $area.after 1 'remaining area consumable'
        Assert-FixtureInteger $area.otherUnitsInArea 0 'unrelated area targets'
        Assert-FixtureFlags $t @('traceComplete','otherRemoved','livingConstruct') $true
        $item=$t.item
        if ($item.blueprint -cne $flask -or $item.rider -cne $f.rider -or $item.quickSlotsBefore -isnot [array] -or
            !$item.quickSlotsBefore.Count -or !(Compare-FixtureReceipt $item.quickSlotsBefore $item.quickSlotsAfter)) { throw 'The area item or original quick slots changed.' }
        Assert-FixtureFlags $item @('ownedItemReleased','noOwnedItemResident','slotOriginallyEmpty','slotRestored','disposed') $true
        Assert-FixtureInteger $item.requestedCount 2 'requested area stack'
        foreach ($entry in @(@($item.stacked,2),@($item.beforeCleanup,1))) {
            $inventory,$count=$entry
            Assert-FixtureInteger $inventory.item $area.item 'exact equipped native item'
            Assert-FixtureInteger $inventory.count $count 'exact native stack'
            Assert-FixtureFlags $inventory @('exactSlot','exactInventoryResident','exactRiderCollection') $true
        }
        foreach ($kind in @('action-before','cast-after','item-spend-before','item-spend-after')) {
            $events=@($area.events | Where-Object kind -ceq $kind)
            if ($events.Count -ne 1 -or $events[0].caseId -cne 'marked-splash' -or $events[0].actor -cne $f.rider) { throw "Missing or repeated area event $kind." }
            $ev=$events[0]
            if (!(Test-KmcManifestJsonInteger $ev.frame) -or $ev.frame -lt $area.startFrame -or $ev.frame -gt $area.endFrame) { throw 'Area event outside the cast.' }
            switch ($kind) {
                'action-before' {
                    Assert-FixtureInteger $ev.identity $area.command 'native flask command'
                    if ($ev.shell.spell.blueprint -cne $spell -or $ev.shell.spell.sourceItem -ne $area.item) { throw 'Wrong native flask shell.' }
                }
                'cast-after' {
                    if ($ev.ability.blueprint -cne $spell -or $ev.target -cne $second -or $ev.ability.sourceItem -ne $area.item) { throw 'Wrong native area cast.' }
                    Assert-FixtureFlags $ev @('spellFailed','arcaneFailed') $false
                    Assert-FixtureInteger $ev.process $area.process 'area execution process'
                    Assert-FixtureInteger $ev.context $area.context 'area execution context'
                }
                default {
                    if ($ev.blueprint -cne $flask) { throw 'Wrong spent item.' }
                    Assert-FixtureInteger $ev.identity $area.item 'spent item instance'
                    Assert-FixtureInteger $ev.count $(if ($kind -ceq 'item-spend-before') { 2 } else { 1 }) 'native flask count'
                    if ($kind -ceq 'item-spend-after') { Assert-FixtureFlags $ev @('result') $true }
                }
            }
        }
        if ($area.damage -isnot [array] -or $area.damage.Count -gt 16 -or @($area.damage | Where-Object { $_.victim -cnotin @($first,$second) }).Count) {
            throw 'Foreign or unbounded area damage.'
        }
        $deferred=$null -ne $t.PSObject.Properties['missingSplash']
        if ($deferred -and !$deliveryCase) { throw 'Historical evidence cannot establish a displaced miss.' }
        if ($deliveryCase) {
            $d=$area.delivery
            if ($area.shell.result -cne 'Success' -or $end.result -cne 'Success' -or
                !(Test-KmcManifestJsonInteger $area.hpBefore) -or $area.hpBefore -le 1) { throw 'Unsettled flask or invalid skeleton HP.' }
            foreach ($k in 'command','process','context','item') {
                Assert-FixtureInteger $d.$k $area.$k "delivery $k"
            }
            if ($d.actor -cne $f.rider -or $d.target -cne $second -or
                !(Test-KmcManifestJsonInteger $d.roll) -or $d.roll -eq 0 -or
                !(Test-KmcManifestJsonInteger $d.projectile) -or $d.projectile -eq 0 -or
                !(Test-KmcManifestJsonInteger $d.d20) -or $d.d20 -lt 1 -or $d.d20 -gt 20 -or
                $d.hit -isnot [bool] -or $d.missTarget -isnot [bool] -or $d.branch -isnot [string] -or $d.result -isnot [string]) {
                throw 'Missing bound native projectile or roll.'
            }
            $action=@($area.events | Where-Object kind -ceq 'action-before')[0]
            $castEvent=@($area.events | Where-Object kind -ceq 'cast-after')[0]
            $pay=@($area.events | Where-Object kind -ceq 'item-spend-before')[0]
            $paid=@($area.events | Where-Object kind -ceq 'item-spend-after')[0]
            Assert-FixtureChronology 'flask payment' @($castEvent.frame,$pay.frame,$paid.frame,$d.frame)
            Assert-FixtureChronology 'flask delivery' @($area.startFrame,$action.frame,$castEvent.frame,$d.rollFrame,
                $d.frame,$d.selectFrame,$d.completedFrame,$area.endFrame)
            Assert-FixtureInteger $d.selectFrame $d.frame 'synchronous selector'
            Assert-FixtureInteger $d.completedFrame $d.frame 'synchronous enumeration'
            foreach ($key in 'aim','eye','center','impact') {
                $v=$d.$key
                if ($v -isnot [array] -or $v.Count -ne 3) { throw 'Missing delivery coordinate.' }
                foreach ($x in $v) {
                    if (!(Test-FixtureNumber $x) -or [double]::IsNaN($x) -or [double]::IsInfinity($x)) { throw 'Invalid delivery coordinate.' }
                }
            }
            $moved=[Math]::Abs($d.aim[0]-$d.impact[0]) -gt 0.001 -or [Math]::Abs($d.aim[2]-$d.impact[2]) -gt 0.001
            if (!$d.missTarget -and !(Compare-FixtureReceipt $d.center $d.eye)) { throw 'Unexpected unit selector center.' }
            if ($d.hit) {
                if ($d.result -cnotin 'Hit','CriticalHit' -or $d.d20 -eq 1 -or $d.branch -cne 'hit' -or $d.unit -cne $second -or
                    $d.missTarget -or !(Compare-FixtureReceipt $d.aim $d.impact)) { throw 'Hit and delivery point disagree.' }
            } elseif ($d.branch -cne 'miss' -or $d.result -cnotin 'Miss','DodgeAC','ArmorAC','ShieldAC','Concealment' -or
                    ($d.missTarget -and ($null -ne $d.unit -or !(Compare-FixtureReceipt $d.center $d.impact))) -or
                    (!$d.missTarget -and ($d.unit -cne $second -or !(Compare-FixtureReceipt $d.aim $d.impact)))) {
                throw 'Miss and delivery point disagree.'
            }
            if ($d.recipients -isnot [array] -or $d.recipients.Count -lt 1 -or $d.recipients.Count -gt 2) { throw 'Missing actual selector victims.' }
            $victims=@()
            foreach ($r in $d.recipients) {
                Assert-FixtureInteger $r.frame $d.frame 'actual selector frame'
                if ($r.target -isnot [string] -or $r.target -cnotin $first,$second -or $r.target -cin $victims) { throw 'Foreign or duplicate selector victim.' }
                $victims+=$r.target
            }
            $damageEvents=@($area.events | Where-Object kind -ceq 'damage')
            if ($damageEvents.Count -ne $area.damage.Count) { throw 'Flask damage event count differs.' }
            $damaged=@()
            $rulesSeen=@()
            foreach ($damage in $area.damage) {
                if ($damage.victim -cnotin $victims -or $damage.victim -cin $damaged -or $damage.actor -cne $f.rider -or
                    $damage.main -cne $second -or $damage.marked -cne $first -or $damage.spell -cne $spell -or
                    $damage.challengeModifiers -isnot [array] -or $damage.challengeModifiers.Count -or
                    !(Test-KmcManifestJsonInteger $damage.rule) -or $damage.rule -eq 0 -or
                    !(Test-KmcManifestJsonInteger $damage.damage) -or $damage.damage -lt 1) { throw 'Unattributed flask damage.' }
                Assert-FixtureFlags $damage @('fake','weaponAttack') $false
                Assert-FixtureInteger $damage.item $d.item 'projectile damage item'
                Assert-FixtureInteger $damage.context $d.context 'projectile damage context'
                Assert-FixtureChronology 'delivered damage' @($d.selectFrame,$damage.frame,$area.endFrame)
                $pair=@($damageEvents | Where-Object identity -eq $damage.rule)
                if ($damage.rule -in $rulesSeen -or $pair.Count -ne 1 -or $pair[0].actor -cne $damage.actor -or
                    $pair[0].target -cne $damage.victim -or $pair[0].caseId -cne 'marked-splash' -or $pair[0].sourceAbility -cne $spell) {
                    throw 'Damage trace differs from the original flask rule.'
                }
                Assert-FixtureInteger $pair[0].identity $damage.rule 'damage rule'
                Assert-FixtureInteger $pair[0].frame $damage.frame 'damage callback'
                Assert-FixtureInteger $pair[0].damage $damage.damage 'damage amount'
                $rulesSeen+=$damage.rule
                $damaged+=$damage.victim
            }
            if ($damaged.Count -ne $victims.Count) { throw 'Selector and damage recipients differ.' }
            if ($deferred) {
                Assert-FixtureFlags $t @('missingSplash') $true
                if ($d.hit -or !$d.missTarget -or !$moved -or $d.result -cnotin 'Miss','DodgeAC' -or $d.d20 -eq 20 -or
                    $first -cin $victims -or $victims.Count -ne 1 -or $victims[0] -cne $second) {
                    throw 'Missing splash without an ordinary displaced miss excluding the skeleton.'
                }
                Assert-FixtureInteger $area.hpAfter $area.hpBefore 'untouched skeleton'
                Assert-FixtureInteger $area.damage[0].damage 1 'ordinary miss splash on construct'
                Assert-FixtureInteger $area.damage[0].beforeDifficulty 1 'unmodified miss splash'
                $damageFrame=$area.damage[0].frame
            } elseif ($d.hit -and ($second -cnotin $victims -or $first -cnotin $victims)) { throw 'Hit omitted a required recipient.' }
        }
        if (!$deferred) {
            $hits=@($area.damage | Where-Object victim -ceq $first)
            if ($hits.Count -ne 1) { throw 'Missing exact secondary splash damage.' }
            $hit=$hits[0]
            if ($hit.actor -cne $f.rider -or $hit.main -cne $second -or $hit.spell -cne $spell -or $hit.marked -cne $first -or
                $hit.challengeModifiers -isnot [array] -or $hit.challengeModifiers.Count -ne 0 -or !(Test-KmcManifestJsonInteger $hit.rule) -or
                $hit.rule -eq 0 -or !(Test-KmcManifestJsonInteger $area.hpBefore) -or $area.hpBefore -le 1) { throw 'Secondary damage was not from the marking rider and exact stock ability.' }
            Assert-FixtureFlags $hit @('fake','weaponAttack') $false
            Assert-FixtureInteger $hit.item $area.item 'splash item'
            Assert-FixtureInteger $hit.context $area.context 'splash context'
            Assert-FixtureInteger $hit.beforeDifficulty 1 'unmodified native splash'
            Assert-FixtureInteger $hit.damage 1 'actual splash damage'
            Assert-FixtureInteger $area.hpAfter ($area.hpBefore-1) 'native splash HP'
            $damageFrame=$hit.frame
        }
        Assert-ExtraCavalierCast $t.secondCast $f.rider $second 1 2 0
        Assert-FixtureGrant $t.afterCombatEnd 2
        Assert-FixtureInteger $t.afterCombatEnd.marks 0 'marks after native combat end'
        Assert-FixtureInteger $t.afterCombatEnd.resourceLeft 0 'daily pool after native combat end'
        if ($t.closures -isnot [array] -or $t.closures.Count -ne 2 -or $t.closures[0].reason -cne 'Invalidated' -or
            $t.closures[0].target -cne $first -or $t.closures[1].reason -cne 'CombatEnded' -or $t.closures[1].target -cne $second -or
            @($t.closures | Where-Object caster -cne $f.rider).Count) { throw 'Wrong native invalidation or combat-end events.' }
        $last=$f.afterCommand.frame
        foreach ($edge in @($area.startFrame,$damageFrame,$area.endFrame,$t.closures[0].frame,$t.secondCast.dispatchFrame,
            $t.secondCast.finishedFrame,$t.withdrawFrame,$t.closures[1].frame,$t.endFrame)) {
            if (!(Test-KmcManifestJsonInteger $edge) -or $edge -lt $last) { throw 'Typed combat events are out of order.' }
            $last=$edge
        }
        $null=Assert-CavalierLevels $t.terminalLevels 6 19 $previousXp $true
        $owner = $t.finalOwner
        if ($owner.id -cne $f.rider -or $owner.classes -isnot [array] -or $owner.classes.Count -ne 1 -or
            $owner.classes[0] -cne 'CavalierClass:19' -or $owner.pet.id -cne $f.horse -or $owner.pet.master -cne $f.rider -or
            $owner.pet.blueprint -cne '4016c7db400ab721ff125aef9e65e202') { throw 'Terminal bonded owner or Horse differs.' }
        Assert-FixtureInteger $owner.rank 19 'terminal bond rank'
        Assert-FixtureInteger $owner.ownedPets 1 'terminal owned pet count'
        Assert-FixtureInteger $owner.characterLevel 19 'terminal Cavalier level'
        Assert-FixtureInteger $owner.pet.characterLevel 15 'terminal Horse HD'
        Assert-FixtureInteger $owner.pet.classLevel 15 'terminal Horse class level'
        Assert-FixtureFlags $owner.pet @('canLevelUp') $false
        foreach ($row in $t.terminalLevels) {
            Assert-FixtureInteger $row.challenge.resourceLeft 0 "no-rest balance at L$($row.level)"
        }
        Assert-FixtureGrant $t.final 7
        Assert-FixtureInteger $t.final.resourceLeft 0 'no-rest balance at L19'
        Assert-FixtureInteger $t.final.marks 0 'marks on the final Cavalier'
    }
    function Assert-SecondHire($o,$b) {
        $hire=$o.bAtHire
        if ($hire.id -cne $b -or $hire.classes -isnot [array] -or $hire.classes.Count -ne 1 -or
            $hire.classes[0] -cne 'CavalierClass:1' -or $hire.pet.id -cne $o.bHorse -or $hire.pet.master -cne $b -or
            $hire.pet.blueprint -cne '4016c7db400ab721ff125aef9e65e202' -or $o.hireLevels -isnot [array] -or
            $o.hireLevels.Count -ne 1 -or $o.hireLevels[0].mode -cne 'CharGen' -or
            $o.hireLevels[0].class -cne 'CavalierClass') { throw 'Overlap requires a fresh Cavalier and its reciprocal Horse.' }
        foreach ($field in @('characterLevel','rank','ownedPets')) { Assert-FixtureInteger $hire.$field 1 "second hire $field" }
        Assert-FixtureInteger $o.hireLevels[0].nextLevel 1 'second hire level'
        $bXp = Assert-CavalierLevels $o.bLevels
        if ($bXp -ne $previousXp) { throw 'The two native level chains do not end at the same threshold.' }
        Assert-FixtureGrant $o.bBeforeCombat 4
        Assert-FixtureInteger $o.bBeforeCombat.marks 0 'B pre-combat marks'
        Assert-FixtureInteger $o.bBeforeCombat.resourceLeft 4 'B pre-combat uses'
        Assert-FixtureInteger $f.beforeCommand.resourceLeft 4 'A pre-combat uses'
    }


    function Assert-StrikeTotal($r) {
        $calc=$r.calculation
        foreach ($field in 'innerResult','result','bab','flanking','shootIntoCombat','concealment') {
            if (!(Test-KmcManifestJsonInteger $calc.$field)) {throw 'Incomplete strike calculation.'}
        }
        if ($calc.playerFaction -isnot [bool] -or !$calc.playerFaction -or $calc.trueDeath -isnot [bool]) {throw 'Charge difficulty context.'}
        $total=[long]$calc.innerResult+$calc.flanking+$calc.shootIntoCombat+$calc.concealment
        if ($modernStrike -or !$calc.trueDeath) {
            if (!(Test-KmcManifestJsonInteger $r.penalty) -or $r.penalty -lt 0) {throw 'Missing iterative attack penalty.'}
            if (!$calc.trueDeath) { $total=[Math]::Max([long]$total,([long]$calc.bab-$r.penalty-2)) }
        }
        Assert-FixtureInteger $calc.result $total 'target and difficulty calculation'
        Assert-FixtureInteger $r.attackBonus $total 'actual attack bonus'
        if (!$modernStrike) { return }
        Assert-KmcStrikeArmor $r.armor $r.actor $r.buff $expectedAC $r.frame
        if (!(Test-KmcManifestJsonInteger $r.defenseRule) -or !$r.defenseRule -or !(Test-KmcManifestJsonInteger $r.defense) -or
            [string]::IsNullOrWhiteSpace($r.result) -or $r.autoHit -isnot [bool] -or $r.autoMiss -isnot [bool]) {throw 'Target defense missing.'}
        Assert-FixtureInteger $r.calculatedAC $r.defense 'attack against calculated AC'
        if ($miss) {
            Assert-FixtureInteger $r.adjustment $s.defense.modifier 'target AC lease'
            if (!$k -and ($r.hit -or $r.confirmed -or $r.result -cnotin @('Miss','DodgeAC','ArmorAC','ShieldAC') -or $r.autoHit -or $r.autoMiss -or
                $r.d20 -eq 20 -or $r.d20+$total -ge $r.defense -or $r.defense -lt 80)) {throw 'First qualifying roll did not miss against the disclosed defense.'}
        } else {Assert-FixtureInteger $r.adjustment 0 'no target AC setup'}
    }

    function Assert-StrikeCollateral($s,$unit) {
        $withGear=$Request.runId -cin (Get-KmcStrikeAttempts Equipment)
        $trace=$s.collateral
        $steps=@('before','hire','field','level2','level3','level4','settled')
        if ($trace -isnot [array] -or $trace.Count -ne $steps.Count) {throw 'Incomplete hire stages.'}
        $first=$trace[0]
        if ($withGear) {
            # The native hire adds these six individual, bound items. The original rows must survive intact.
            $kit=@(
                '201f6150321e09048bd59e9b7f558cb0/HandSlot'
                '238ac092fad27144c9514f82917fbec9/HandSlot'
                'a85d51d0fb905f940b951eec60388bac/HandSlot'
                'afbe88d27a0eb544583e00fa78ffb2c7/ArmorSlot'
                'bc93a78d71bef084fa155e529660ed0d/UsableSlot'
                'd52566ae8cbe8dc4dae977ef51c27d91/UsableSlot'
            )
            $hire=$trace[1]
            foreach ($k in 'money','riderXp','mainXp') {Assert-FixtureInteger $first.rewards.$k $f.beforeCombat.$k "pre-hire $k"}
            if ($first.items -isnot [array] -or !$first.items.Count -or $hire.items.Count -ne $first.items.Count+$kit.Count -or
                @($first.items|Where-Object actor -ceq $unit.rider).Count -or
                !(Compare-FixtureReceipt $first.items @($hire.items|Where-Object actor -cne $unit.rider)) -or
                !(Compare-FixtureReceipt $hire.items $unit.restoredItems)) {throw 'Original or restored Ranger inventory differs.'}
            $added=@($hire.items|Where-Object actor -ceq $unit.rider)
            if ($added.Count -ne $kit.Count) {throw 'Unexpected hire items.'}
            for ($i=0;$i -lt $kit.Count;$i++) {
                $v=$added[$i]
                if (!$v.bound -or $v.count -ne 1 -or "$($v.blueprint)/$($v.type)" -cne $kit[$i]) {throw 'Ranger starter equipment differs.'}
            }
        }
        $prior=0
        for ($index=0;$index -lt $steps.Count;$index++) {
            $sample=$trace[$index]
            if ($sample.phase -cne $steps[$index] -or $sample.owner -cne $f.rider -or !$sample.main -or
                $sample.main -cne $f.control) {throw "Hire owner at $index."}
            if (($index -gt 0 -and $sample.actor -cne $unit.rider) -or (!$index -and $null -ne $sample.actor)) {throw "Hire actor at $index."}
            $reference=if ($withGear -and $index) {$hire} else {$first}
            if ($sample.items -isnot [array] -or $sample.rewards.inventory -isnot [array] -or
                $sample.items.Count -ne $sample.rewards.inventory.Count -or
                !(Compare-FixtureReceipt $sample.items $reference.items)) {throw "Hire inventory at $index."}
            if ((!$withGear -or $index) -and !(Compare-FixtureReceipt $sample.rewards $f.beforeCombat)) {throw "Hire rewards at $index."}
            Assert-FixtureFlags $sample @('private') $false
            Assert-FixtureInteger $sample.auto $first.auto 'auto level'
            Assert-FixtureInteger $sample.levels @(0,1,1,2,3,4,4)[$index] 'actual level count'
            Assert-FixtureChronology 'hire timeline' @($prior,$sample.frame,$f.mounted.mountFrame)
            $prior=$sample.frame
            if ($index -eq 1) {Assert-FixtureInteger $sample.frame $s.registration.commit 'commit phase'}
            if ($index -eq 2) {Assert-FixtureInteger $sample.frame $s.registration.field 'field phase'}
            if ($index -in 3,4,5 -and $sample.frame -le $s.registration.stages[$index-3].frame) {throw 'Premature level receipt.'}
            $seen=@{}
            $slots=@{}
            for ($it=0;$it -lt $sample.items.Count;$it++) {
                $item=$sample.items[$it]
                if (!(Test-KmcManifestJsonInteger $item.item) -or !$item.item -or $seen.ContainsKey($item.item) -or
                    !(Test-KmcManifestJsonInteger $item.count) -or $item.count -lt 1 -or $item.blueprint -cnotmatch '^[a-f0-9]{32}$' -or
                    "$($item.blueprint)/$($item.count)" -cne $sample.rewards.inventory[$it] -or
                    !(Test-KmcManifestJsonInteger $item.slot) -or $item.bound -isnot [bool] -or $item.bound -ne [bool]$item.slot -or
                    [bool]$item.actor -ne $item.bound -or [bool]$item.type -ne $item.bound -or
                    ($item.bound -and $slots.ContainsKey($item.slot))) {throw 'Unattributed equipment change.'}
                if ($item.bound) { $slots[$item.slot]=$true }
                $seen[$item.item]=$true
            }
        }
    }

    function Assert-ObservedStrikeRoll($s,$r,$act,$chargingRider,$eligible,$expectedAC,$k,$multi) {
        foreach($identity in @($s.order,$s.shell,$r.attack,$r.roll,$r.buff)) {
            if (!(Test-KmcManifestJsonInteger $identity) -or $identity -eq 0) { throw 'Missing strike identity.' }
        }
        Assert-FixtureInteger $r.order $s.order 'charge command'
        Assert-FixtureInteger $r.last $r.attack 'weapon attack'
        if (!$foot) { Assert-FixtureInteger $s.handed $r.buff 'specific charge fact' }
        Assert-FixtureInteger $r.feature $s.feature 'charge source'
        Assert-FixtureInteger $act.command $s.shell 'paid charge command'
        Assert-FixtureInteger $r.ac $expectedAC 'armor at strike'
        Assert-FixtureFlags $r @('melee') $true
        if (!$k) { Assert-FixtureFlags $r @('charge') $true }
        Assert-FixtureFlags $r @('opportunity') $false
        if ($s.shell -eq $s.order -or $act.actor -cne $chargingRider -or $r.actor -cne $chargingRider -or
            $act.target -cne $f.foe.id -or $r.target -cne $f.foe.id -or $r.weapon -cnotmatch '^[a-f0-9]{32}$' -or
            !(Test-KmcManifestJsonInteger $r.d20) -or $r.d20 -lt 1 -or $r.d20 -gt 20 -or
            $r.hit -isnot [bool] -or $r.confirmed -isnot [bool] -or ($r.confirmed -and !$r.hit) -or
            !(Test-KmcManifestJsonInteger $s.feature) -or ($s.feature -ne 0) -ne ($eligible -or $foot) -or $r.sources -isnot [array]) {
            throw 'Wrong charge participants or result.'
        }
        Assert-StrikeTotal $r
        $null = Assert-KmcStrikeBannerTerm $r "Strike roll $k"
        if ($ordinary -or $foot -or $dual -or $company -or $miss) {
            $packet=$r.PSObject.Properties['packet']
            if ($r.hit) {
                if (!$packet -or $r.packet.actor -cne $chargingRider -or $r.packet.target -cne $r.target -or
                    !(Test-KmcManifestJsonInteger $r.packet.rule) -or !$r.packet.rule -or
                    !(Test-KmcManifestJsonInteger $r.packet.damage) -or $r.packet.damage -lt 0 -or
                    !(Test-FixtureNumber $r.packet.beforeDifficulty) -or $r.packet.beforeDifficulty -lt 0) {throw 'Charge damage attribution.'}
                Assert-FixtureInteger $r.packet.attack $r.attack 'damage attack'
                Assert-FixtureInteger $r.packet.roll $r.roll 'damage roll'
                Assert-FixtureChronology 'charge damage' @($r.frame,$r.packet.frame,$s.terminal)
            } elseif ($packet) {throw 'Charge miss has a packet.'}
        }
        $stock=$r.stock
        if ($stock -isnot [array] -or $stock.Count -ne 1 -or $stock[0].blueprint -cne 'f36da144a379d534cad8e21667079066' -or
            @($r.sources|Where-Object {$_.blueprint -ceq 'f36da144a379d534cad8e21667079066'}).Count) {
            throw 'Missing stock attack stat or duplicate in bonus rule.'
        }
        $extra=@($r.sources | Where-Object { $_.blueprint -ceq '41015fdb0353c510c32210b0f3c52db9' })
        if ($stock.Count -ne 1 -or $extra.Count -ne [int]($eligible -and !$k)) { throw 'Charge source count.' }
        Assert-FixtureInteger $stock[0].id $r.buff 'stock charge buff'
        Assert-FixtureInteger $stock[0].value 2 'stock bonus'
        if ($eligible -and !$k) {
            Assert-FixtureInteger $extra[0].id $s.feature 'actual charge feature'
            Assert-FixtureInteger $extra[0].value 2 'Cavalier bonus'
        }
        if ($ordinary) {
            if ($r.damage -isnot [array] -or $r.damage.Count) { throw 'Other rider borrowed Challenge.' }
        } elseif ($multi) {
            Assert-FixtureInteger $r.marks 0 'Pounce source ledger'
            Assert-FixtureInteger $r.targetMarks 0 'Pounce target'
            if ($r.damage -isnot [array] -or $r.damage.Count) { throw 'Unmarked roll added damage.' }
        } else {
            if ($r.damage -isnot [array] -or $r.damage.Count -ne 1 -or
                $r.damage[0].source -cne '9fbfdc4497a6bfc289c20381bf90dd31' -or $r.damage[0].descriptor -cne 'UntypedStackable') {
                throw 'Missing or duplicated typed Challenge damage source.'
            }
            Assert-FixtureInteger $r.damage[0].value $level 'Challenge damage modifier'
        }
    }
    if ($foot) {
        $s=$f.strike
        Assert-FixtureFlags $s @('success','unpaired','orderSettled') $true
        Assert-FixtureInteger $f.dailyAfterSetup.resourceLeft $maximum 'foot full pool'
        Assert-FixtureInteger $f.beforeCommand.resourceLeft $maximum 'foot mark payment origin'
        if ($s.ability -cne 'c78506dd0e14f7c45a599990e4e65038' -or $s.rolls -isnot [array] -or $s.rolls.Count -ne 1 -or
            $s.acts -isnot [array] -or $s.acts.Count -ne 1 -or $s.acts[0].actionType -cne 'Standard' -or
            $null -ne $s.rolls[0].pair -or !(Test-FixtureNumber $s.travel) -or $s.travel -le 0) {throw 'Wrong native on-foot charge.'}
        Assert-FixtureChronology 'foot charge' @($f.afterCommand.frame,$s.click,$s.acts[0].frame,$s.rolls[0].frame,$s.terminal,$s.expiry)
        Assert-FixtureInteger $s.expiredAC 0 'on-foot charge expiry'
        Assert-KmcMountedChallengeCounters $s.controls 0
        Assert-ObservedStrikeRoll $s $s.rolls[0] $s.acts[0] $f.rider $false -2 0 $false
    } elseif ($mountedCase) {
        $m=$f.mounted
        if ($f.runId -cin @('cav02-challenge-mounted-03','cav02-challenge-mounted-04')) {
            $route=$m.returnRoute
            if ($f.runId -ceq 'cav02-challenge-mounted-04') {
                Assert-FixtureFlags $route @('sweptClear') $true
                $trail=$m.markedOrder.travelSamples
                if ($route.basis -cnotin @('traversed','radial') -or !(Test-FixtureNumber $route.travel) -or $route.travel -le 0 -or
                    $trail -isnot [array] -or $trail.Count -lt 2 -or $trail.Count -gt 48 -or
                    !(Test-KmcManifestJsonInteger $route.candidates) -or $route.candidates -lt 1 -or
                    $route.candidates -gt 192+$trail.Count -or $null -ne $route.PSObject.Properties['rejected']) {
                    throw 'Missing settled mounted travel or clear approach.'
                }
                $lastSample=$m.markedOrder.clickFrame
                foreach ($sample in $trail) {
                    if ($sample -isnot [array] -or $sample.Count -ne 4 -or !(Test-FixtureNumber $sample[0]) -or
                        !(Test-FixtureNumber $sample[1]) -or !(Test-FixtureNumber $sample[2])) { throw 'Invalid mounted position.' }
                    Assert-FixtureChronology 'Horse travel' @($lastSample,$sample[3],$m.markedOrder.stopFrame)
                    $lastSample=$sample[3]
                }
            }
            Assert-FixtureChronology 'second approach' @($m.markedOrder.settledFrame,$route.frame,$route.checkedFrame,$m.otherOrder.clickFrame)
            Assert-FixtureInteger $route.checkedFrame $m.otherOrder.clickFrame 'endpoint recheck'
            Assert-FixtureFlags $route @('connected') $true
            foreach ($key in @('reach','bodyRadius','endpointDistance','separation','firstDisplacement')) {
                if (!(Test-FixtureNumber $route.$key) -or !($route.$key -gt 0)) { throw "Missing mounted measurement $key." }
            }
            if ($route.target -cne $m.other.id -or $route.firstDisplacement -lt 1 -or $route.separation -lt 6 -or
                !(Test-KmcManifestJsonInteger $route.clearSteps) -or $route.clearSteps -lt 1 -or $route.clearSteps -gt 40 -or
                $route.endpointDistance -le $route.bodyRadius -or $route.endpointDistance -gt $route.reach) { throw 'Invalid mounted approach.' }
        }
        $chargingRider=$f.rider
        $chargingHorse=$f.horse
        if ($ordinary -or $company) {
            $unit=$f.strike.ranger
        if ($modernStrike) { Assert-StrikeCollateral $f.strike $unit }
            $chargingRider=$unit.rider
            $chargingHorse=$unit.horse
            $rewardFlag=if ($Request.runId -cin (Get-KmcStrikeAttempts Equipment)) {'otherRewardsUnchanged'} else {'unchangedRewards'}
        Assert-FixtureFlags $unit @('ordinary','private','autoRestored',$rewardFlag,'handsRestored','bothUnmounted') $true
            if (($ordinary -and $unit.weapon -cne $f.strike.rolls[0].weapon) -or !(Test-FixtureNumber $f.strike.seconds) -or $f.strike.seconds -le 0) {
                throw 'Ranger weapon or duration mismatch.'
            }
            if ($unit.class -cne 'cda0615668a6df14eb36ba19ee881af6' -or $unit.horseBlueprint -cne '4016c7db400ab721ff125aef9e65e202' -or
                $unit.master -cne $chargingRider -or $chargingRider -ceq $chargingHorse -or $chargingHorse -cin $ids -or $chargingRider -cin $ids -or
                $f.strike.markOwner -cne $f.rider -or $unit.levels -isnot [array] -or $unit.levels.Count -ne 4) {throw 'Expected an independent Ranger and Horse.'}
            if ($company -or $Request.runId -cin (Get-KmcStrikeAttempts Registered)) {
                $registration=$f.strike.registration
                if ($registration.rider -cne $unit.rider -or $registration.stages -isnot [array] -or $registration.stages.Count -ne 3 -or
                    $registration.commit -ge $registration.field) {throw 'No distinct Ranger field registration.'}
                Assert-FixtureChronology 'Ranger hire' @($registration.commit,$registration.field)
                $boundary=$registration.field
                for ($levelIndex=0;$levelIndex -lt 3;$levelIndex++) {
                    $stage=$registration.stages[$levelIndex]
                    Assert-FixtureFlags $stage @('state','active','view') $true
                    Assert-FixtureInteger $stage.registered 1 'fresh actor registered'
                    Assert-FixtureInteger $stage.rate 100 'Ranger XP rate'
                    Assert-FixtureInteger $stage.level ($levelIndex+1) 'Ranger before level'
                    Assert-FixtureInteger $stage.next ($levelIndex+2) 'Ranger next level'
                    Assert-FixtureChronology 'Ranger ready before level' @($boundary,$stage.frame,$f.mounted.mountFrame)
                    if ($stage.frame -le $boundary -or !(Test-KmcManifestJsonInteger $stage.xp) -or $stage.xp -lt 0 -or
                        !(Test-KmcManifestJsonInteger $stage.threshold) -or $stage.threshold -le 0 -or $stage.xp -ge $stage.threshold -or
                        ($levelIndex -and $stage.xp -ne $registration.stages[$levelIndex-1].xpAfter)) {throw 'Ranger level sequence'}
                    Assert-FixtureInteger $stage.xpAfter $stage.threshold 'Ranger earned threshold'
                    $boundary=$stage.frame
                }
            }
            foreach ($actor in @($chargingRider,$chargingHorse)) {
                if ($actor -isnot [string] -or $actor -cnotmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$') {throw 'Wrong Ranger actor identity.'}
            }
            if ($ordinary) { Assert-FixtureChronology 'Ranger initiative' @($f.afterCommand.frame,$unit.ready,$f.strike.click) }
            if ($company) {
                Assert-FixtureFlags $unit @('noGrant') $true
                $chargingRider=$f.rider
                $chargingHorse=$f.horse
            }
            Assert-FixtureInteger $unit.level 4 'Ranger level'
            for ($index=0;$index -lt 4;$index++) {
                $entry=$unit.levels[$index]
                Assert-FixtureInteger $entry.nextLevel ($index+1) 'Ranger progression'
                if ($entry.class -cne 'RangerClass' -or $entry.mode -cne $(if ($index) {'LevelUp'} else {'CharGen'})) {throw 'Wrong Ranger class or mode.'}
            }
        }
        $pair=$m.atMount
        function Assert-MountedChallengePair($At) {
            if ($At.riderKey -cne $chargingRider.Replace('-','') -or $At.horseKey -cne $chargingHorse.Replace('-','') -or
                $At.rider -cne $chargingRider -or $At.horse -cne $chargingHorse -or $At.state -cne 'Mounted' -or
                $At.id -cnotmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' -or
                $At.id -cne $pair.id -or !(Test-KmcManifestJsonInteger $At.generation) -or $At.generation -lt 0 -or
                $At.generation -ne $pair.generation) { throw 'Mounted Challenge lost its exact pair or generation.' }
        }
        foreach ($name in @('atMount','atCast','atDelivery','beforeDismount')) { Assert-MountedChallengePair $m.$name }
        if ($m.mountAbility -cne 'f053faad986631688defa003cd7bda0e' -or $m.dismountAbility -cne '3af2b81f4d72bbb30501fa730fcdf36e' -or
            $m.challengeAbility -cne 'baafaf605cf7ae6d09d4f054690406c5' -or (!$strikeCase -and ($m.other.id -isnot [string] -or
            [string]::IsNullOrWhiteSpace($m.other.id) -or $m.other.id -cin $ids -or $m.other.group -cne ('KMC.RuntimeHostile.'+$Request.runId+'-bystander'))) -or
            $m.selectionBefore -isnot [array] -or $m.selectionAfter -isnot [array] -or !(Compare-FixtureReceipt $m.selectionBefore $m.selectionAfter)) {
            throw 'Wrong mounted controls, opponent or selection restoration.'
        }
        Assert-KmcMountedChallengeCounters $m.controlsBeforeMount 0
        Assert-KmcMountedChallengeCounters $m.controlsAfterMount 1
        $refusals=0
        if ($Request.scenario -ceq 'cavalier-strike-stop') {
            $refusals=$f.strike.refused.events
            if (!(Test-KmcManifestJsonInteger $refusals) -or $refusals -ne 1) { throw 'Unexpected refusal count.' }
        }
        Assert-KmcMountedChallengeCounters $m.controlsBeforeDismount 1 ([int]$strikeCase) $refusals
        Assert-KmcMountedChallengeCounters $m.controlsAfterDismount 2 ([int]$strikeCase) $refusals
        if ($m.controlEvents -isnot [array] -or $m.controlEvents.Count -ne (4+2*[int]$strikeCase)) { throw 'Wrong control request or delivery count.' }
        $lastSequence = 0
        foreach ($index in 0..($m.controlEvents.Count-1)) {
            $event = $m.controlEvents[$index]
            $charging = $strikeCase -and $index -in 2,3
            $mount = $index -lt 2
            $delivery = $index % 2 -eq 1
            $start = if ($mount) { $m.mountFrame } elseif ($charging) { $f.strike.click } else { $m.dismountFrame }
            $end = if ($mount) { $m.mountedFrame } elseif ($charging) { $f.strike.terminal } else { $m.dismountedFrame }
            if ($event.kind -cne $(if ($mount) { 'MountCompanion' } elseif ($charging) { 'MountedCharge' } else { 'Dismount' }) -or
                $event.ability -cne $(if ($mount) { $m.mountAbility } elseif ($charging) { $f.strike.ability } else { $m.dismountAbility }) -or
                $event.target -cne $(if ($mount) { $chargingHorse } elseif ($charging) { $f.foe.id } else { $chargingRider }) -or $event.caster -cne $chargingRider -or
                $event.phase -cne $(if ($delivery) { 'DispatchCompleted' } else { 'CastRequested' }) -or
                !(Test-KmcManifestJsonInteger $event.sequence) -or $event.sequence -le $lastSequence -or
                !(Test-KmcManifestJsonInteger $event.activation) -or $event.activation -le 0 -or
                !(Test-KmcManifestJsonInteger $event.frame) -or $event.frame -lt $start -or $event.frame -gt $end -or
                ($delivery -and ($event.accepted -isnot [bool] -or !$event.accepted -or $event.frame -lt $m.controlEvents[$index-1].frame)) -or
                (!$delivery -and ($null -eq $event.PSObject.Properties['accepted'] -or $null -ne $event.accepted))) { throw ("Mounted Challenge control event $index differs in frames $start through $end after sequence $lastSequence. " + (ConvertTo-Json $event -Compress)) }
            $lastSequence = $event.sequence
        }
        Assert-FixtureInteger $m.castCommand $f.command 'mounted native ability command'
        Assert-FixtureFlags $m @('dismounted') $true
        Assert-FixtureFlags $m @('unsettledShell','unsettledTransition','retiredHelpers') $false
        $prior=-1
        foreach ($edge in @($m.mountFrame,$m.mountedFrame,$f.dispatchFrame,$f.afterCommand.frame,$m.dismountFrame,$m.dismountedFrame)) {
            if (!(Test-KmcManifestJsonInteger $edge) -or $edge -lt $prior) { throw 'Mounted command and relationship frames differ.' }
            $prior=$edge
        }
        if ($strikeCase) {
            $s=$f.strike
            $eligible=$level -ge 3 -and !$ordinary
            $cancel=$Request.scenario -ceq 'cavalier-strike-stop'
            $multi=$miss -or $Request.scenario -cin @('cavalier-strike-pounce','cavalier-banner-charge')
            $expectedAC=if ($eligible) {0} else {-2}
            Assert-FixtureFlags $s @('turns') $strikeTurns
            Assert-FixtureFlags $s @('clicked','closed','foe') $true
            Assert-FixtureFlags $s @('riderMoveCommand','self','ally') $false
            Assert-FixtureInteger $s.admissions 1 'only one admission'
            Assert-FixtureInteger $s.beforeAC 0 'pre-charge armor'
            Assert-FixtureInteger $s.afterAC $expectedAC 'handed-off armor'
            if ($modernStrike) {
                Assert-KmcStrikeArmor $s.armor $chargingRider $s.handed $expectedAC $s.terminal
                Assert-KmcStrikeArmor $s.expiryArmor $chargingRider 0 0 $s.expiry
                if ($miss) {
                    $proof=$s.defense
                    if ($proof.target -cne $f.foe.id -or !(Test-KmcManifestJsonInteger $proof.modifier) -or !$proof.modifier -or
                        !(Test-KmcManifestJsonInteger $proof.before) -or !(Test-KmcManifestJsonInteger $proof.after)) {throw 'Missing reversible defense setup.'}
                    Assert-FixtureFlags $proof @('removed') $true
                    Assert-FixtureInteger $proof.during ($proof.before+80) 'isolated defense adjustment'
                    Assert-FixtureInteger $proof.atRelease ($proof.after+80) 'remove exact adjustment'
                    Assert-FixtureChronology 'defense lifetime' @($s.click,$proof.frame,$s.acts[0].frame,$s.terminal,$proof.release,$s.expiry)
                }
            }
            Assert-FixtureInteger $f.dailyAfterSetup.resourceLeft $maximum 'full pool'
            Assert-FixtureInteger $f.beforeCommand.resourceLeft $maximum 'mark payment origin'
            Assert-MountedChallengePair $s.pair
            if ($s.ability -cne 'd79eaec224a7a832e738eb81baef9d49' -or $s.result -cne $(if($cancel){'Interrupt'}else{'Success'}) -or
                !(Test-FixtureNumber $s.peakStandard) -or $s.peakStandard -le 0 -or
                $s.acts -isnot [array] -or $s.acts.Count -ne 1 -or $s.rolls -isnot [array] -or $(if ($multi) { $s.rolls.Count -lt 2 -or $s.rolls.Count -gt 16 } else { $s.rolls.Count -ne [int](!$cancel) })) {
                throw 'Paid charge or selection-specific roll count differs.'
            }
            $act=$s.acts[0]
            if ($cancel) {
                $stop=$s.stop
                $ref=$s.refused
                Assert-FixtureFlags $ref @('allowed','clicked','shell') $false
                Assert-FixtureInteger $ref.casts 0 'no illegal requests'
                Assert-FixtureChronology 'spent refusal' @($stop.frame,$ref.frame,$s.terminal)
                if ($ref.actor -cne $chargingRider -or $ref.target -cne $f.foe.id -or $ref.ability -cne $s.ability -or
                    $ref.reason -cne "Mounted Charge requires the rider's standard action." -or $ref.code -cne 'WrongActionState') {throw 'Wrong denied charge.'}
                if ($ref.evidence.actor -cne $ref.actor -or $ref.evidence.target -cne $ref.target -or $ref.evidence.ability -cne $ref.ability) {throw 'Foreign refusal event.'}
                Assert-FixtureInteger $ref.evidence.frame $ref.frame 'bound refusal event'
                foreach ($actor in 'horse','rider') {
                    $before=$ref.$actor
                    $post=$s.($actor+'After')
                    if ($before.actor -cne $post.actor) {throw 'Wrong actor at refusal.'}
                    foreach ($action in 'standard','move','swift') {
                        if (!(Test-FixtureNumber $before.$action) -or !(Test-FixtureNumber $post.$action) -or
                            $before.$action -ne $post.$action) {throw 'An illegal charge changed action costs.'}
                    }
                }
                Assert-MountedChallengePair $stop.pair
                Assert-FixtureFlags $s @('revoked','withoutAttack') $true
                Assert-FixtureFlags $stop @('moving','charging','armed') $true
                Assert-FixtureInteger $act.command $s.shell 'only charge payment'
                Assert-FixtureInteger $stop.order $s.order 'stopped order'
                Assert-FixtureInteger $stop.ac 0 'armor during approach'
                Assert-FixtureInteger $s.handed 0 'no buff handoff'
                Assert-FixtureChronology 'interrupted charge' @($f.afterCommand.frame,$s.click,$act.frame,$stop.frame,$s.terminal,$m.dismountFrame)
                foreach ($id in @($s.feature,$s.shell,$s.order,$stop.buff)) {
                    if (!(Test-KmcManifestJsonInteger $id) -or !$id) { throw 'Missing interrupted charge identity.' }
                }
                if ($s.shell -eq $s.order -or $act.actor -cne $chargingRider -or $act.target -cne $f.foe.id -or
                    !(Test-FixtureNumber $stop.standard) -or $stop.standard -le 0) { throw 'No paid approach before Stop.' }
            } else {
                if ($multi) {
                    Assert-FixtureFlags $s @('fullAttack') $true
                    Assert-FixtureFlags $s @('horsePounce') $false
                    if (!(Test-KmcManifestJsonInteger $s.paid) -or !$s.paid) {throw 'Pounce missing paid mark.'}
                    Assert-FixtureChronology 'removed paid mark' @($f.afterCommand.frame,$s.removed,$s.click)
                    Assert-FixtureGrant $s.unmarked 2
                    Assert-FixtureInteger $s.unmarked.marks 0 'no mark before Pounce'
                    Assert-FixtureInteger $s.unmarked.resourceLeft 1 'no mark refund'
                    Assert-FixtureInteger $s.pounceBefore 0 'Pounce baseline'
                    Assert-FixtureInteger $s.pounceAtEnd 1 'one Pounce lease'
                    Assert-FixtureInteger $s.pounceAfter 0 'Pounce released'
                    Assert-FixtureInteger $s.planned $s.rolls.Count 'complete native attack plan'
                    foreach ($field in 'roll','attack') {
                        if (@($s.rolls | ForEach-Object { $_.$field } | Select-Object -Unique).Count -ne $s.rolls.Count) {throw 'Reused Pounce attack.'}
                    }
                }
                for ($k=0; $k -lt $s.rolls.Count; $k++) {
                    $r=$s.rolls[$k]
                    if($k -gt 0) {
                        Assert-FixtureChronology 'Pounce follow-up' @($s.rolls[$k-1].frame,$r.frame)
                        if ($r.charge -isnot [bool]) {throw 'Missing follow-up classification.'}
                    }
                    Assert-MountedChallengePair $r.pair
                    Assert-FixtureChronology 'charge' @($f.afterCommand.frame,$s.click,$act.frame,$r.frame,$s.terminal,$m.dismountFrame)
                    Assert-ObservedStrikeRoll $s $r $act $chargingRider $eligible $expectedAC $k $multi
                }
            }
            Assert-FixtureFlags $s @('allocationComplete','fullRound') $true
            Assert-FixtureInteger $s.riderPrepares 0 'no rider preparation'
            Assert-FixtureInteger $s.horsePrepares 0 'no mount preparation'
            $own=$s.ownership
            Assert-FixtureInteger $own.shellIdentity $s.shell 'charge owner shell'
            Assert-FixtureInteger $own.generation $pair.generation 'charge owner generation'
            Assert-FixtureFlags $own @('committed','commandTerminal','riderSlotReleased','riderContainerReleased','schedulerAbsent',
                'carrierDrained','leaseDrained','shellTerminal','shellContainerReleased','processObserved','manualTargetReleased') $true
            Assert-FixtureFlags $own @('admittedTurnBased') $strikeTurns
            Assert-FixtureFlags $own @('nativeActionFailed','processObservationPending') $false
            if ($own.rider -cne $chargingRider -or $own.mount -cne $chargingHorse -or $own.target -cne $f.foe.id -or
                $s.shellType -cne 'Standard' -or $act.actionType -cne $s.shellType) {throw 'Wrong native owner or action.'}
            foreach($key in 'riderBefore','riderAfter','horseBefore','horseAfter') {
                $samp=$s.$key
                if ($samp.actor -cne $(if($key.StartsWith('horse')){$chargingHorse}else{$chargingRider}) -or
                    !(Test-FixtureNumber $samp.standard) -or !(Test-FixtureNumber $samp.move) -or $samp.standard -lt 0 -or $samp.move -lt 0) {
                    throw 'Wrong allocation actor or cooldown.'
                }
                Assert-FixtureInteger $samp.grantSequence 0 'native preparation count'
            }
            if ($s.riderBefore.standard -ne 0 -or $s.riderBefore.move -ne 0 -or $s.riderAfter.standard -le 0 -or
                $s.horseAfter.standard -gt $s.horseBefore.standard -or
                ($strikeTurns -and ($s.riderAfter.standard -lt 5.9 -or $s.riderAfter.move -lt 2.9))) { throw 'Charge cost differs.' }
            Assert-FixtureFlags $s.lease @('applied','buffApplied','restored','chargingRestoredExactly',
                'speedOverrideRestoredExactly','riderChargingRestoredExactly') $true
            Assert-FixtureFlags $s.lease @('buffHandedToNative') (!$cancel)
            if ($cancel) { Assert-FixtureFlags $s.lease @('buffOutstanding') $false }
            Assert-FixtureFlags $s.lease @('riderAgentTouched','forcedPathOutstanding') $false
            Assert-FixtureInteger $s.lease.forcedPathCount 1 'one mount path'
            if ($s.travel -isnot [array] -or $s.travel.Count -lt 2 -or $s.travel.Count -gt 96) { throw 'Missing mounted travel.' }
            $previous=$s.click
            $charging=$false
            foreach($sample in $s.travel) {
                if ($sample -isnot [array] -or $sample.Count -ne 3 -or $sample[2] -isnot [bool] -or
                    !(Test-FixtureNumber $sample[1]) -or $sample[1] -lt 0) {throw 'Wrong travel sample.'}
                Assert-FixtureChronology 'travel' @($previous,$sample[0],$s.terminal)
                $previous=$sample[0]
                $charging=$charging -or $sample[2]
            }
            if ($cancel -and !@($s.travel | Where-Object { $_[0] -le $s.stop.frame -and $_[2] -and $_[1] -ge 1 }).Count) {throw 'No moving sample before Stop.'}
            if (!$charging -or $s.travel[0][1] -ne 0 -or $s.travel[-1][1] -lt 1) {throw 'No actual charge movement.'}
            if ($strikeTurns) {
                if ($Request.runId -cne 'cav02-strike-rider-01') { Assert-FixtureFlags $m @('dismountReady') $true }
                Assert-FixtureFlags $s @('sameTurn','restored','preferencesSame','endCacheRestored','modeCacheRestored') $true
                if ($s.modeChanged -isnot [bool]) {throw 'Mode transition evidence missing.'}
                Assert-FixtureFlags $s @('callbackRestored') $s.modeChanged
                if ($s.turn -cne $chargingRider -or !(Test-FixtureNumber $s.riderInit) -or !(Test-FixtureNumber $s.horseInit) -or
                    $s.riderInit -eq $s.horseInit -or ($s.riderInit -gt $s.horseInit) -ne ($Request.scenario -ceq 'cavalier-strike-rider')) {
                    throw 'Wrong native initiative order or turn.'
                }
            } else {
                Assert-FixtureChronology 'charge expiry' @($s.terminal,$s.expiry,$m.dismountFrame)
                Assert-FixtureInteger $s.expiredAC 0 'no charge armor after expiry'
            }
            if ($dual) {
                $o=$f.overlap
                $b=$o.b
                Assert-SecondHire $o $b
                $who=@($ids)+@($b,$o.bHorse)
                if (@($who|Select-Object -Unique).Count -ne 6 -or @($who|Where-Object {$_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_)}).Count) {throw 'Dual actors'}
                Assert-FixtureFlags $o @('publishedExact','withdrawnExact','autoLevelRestored','bothUnmounted') $true
                Assert-ExtraCavalierCast $o.secondCast $b $f.foe.id 4 4 1
                Assert-FixtureChronology 'two paid casters' @($f.afterCommand.frame,$o.secondCast.dispatchFrame,$o.secondCast.finishedFrame,$s.click)
                $marks=$o.marks
                Assert-FixtureFlags $marks @('unpaired') $true
                Assert-FixtureFlags $o.secondCast @('unpaired') $true
                Assert-FixtureInteger $marks.count 2 'paid owners'
                if ($marks.a -cne $f.rider -or $marks.b -cne $b -or $marks.target -cne $f.foe.id -or
                    !(Test-KmcManifestJsonInteger $marks.aBuff) -or !(Test-KmcManifestJsonInteger $marks.bBuff) -or !$marks.aBuff -or !$marks.bBuff -or
                    $marks.aBuff -eq $marks.bBuff -or $o.secondCast.command -in @($f.command,$s.shell,$s.order) -or
                    !(Compare-FixtureReceipt $marks $s.rolls[0].marks) -or !(Compare-FixtureReceipt $marks $o.atHandoff) -or
                    !(Test-FixtureNumber $s.seconds) -or $s.seconds -le 0) { throw 'Changed second mark at charge or handoff.' }
            } elseif ($level -eq 12 -or $company) {
                Assert-FixtureFlags $s @('otherRemoved') $true
                if ($s.other -isnot [string] -or [string]::IsNullOrWhiteSpace($s.other) -or $s.other -cin $ids -or
                    $m.attacks -isnot [array] -or $m.attacks.Count -ne 2) {throw 'Missing L12 incoming controls.'}
                $prior=$s.terminal
                foreach ($j in $(if ($company) {1} else {0,1})) {
                    $o=$m.attacks[$(if ($company) {0} else {$j})]
                    $actor=if($j){$s.other}else{$f.foe.id}
                    Assert-FixtureFlags $o @('acted') $true
                    Assert-FixtureFlags $o @('onFoot') $false
                    if ($o.rolls -isnot [array] -or $o.rolls.Count -ne 1) {throw 'Need a single incoming roll.'}
                    $a=$o.rolls[0]
                    Assert-MountedChallengePair $a.mountedPair
                    Assert-FixtureFlags $a @('melee') $true
                    Assert-FixtureFlags $a @('opportunity') $false
                    Assert-FixtureInteger $a.command $o.command 'incoming attack command'
                    Assert-FixtureInteger $a.strikeArmor.buff $s.handed 'same charge buff on incoming roll'
                    Assert-FixtureFlags $a.strikeArmor @('active') $true
                    Assert-FixtureInteger $a.strikeArmor.ac 0 'no charge AC on incoming roll'
                    if ($modernStrike) {Assert-KmcStrikeArmor $a.strikeArmor.facts $f.rider $s.handed 0 $a.frame}
                    if (!(Test-FixtureNumber $a.strikeArmor.seconds) -or $a.strikeArmor.seconds -le 0 -or
                        $o.actor -cne $actor -or $o.target -cne $f.rider -or $o.case -cne $(if($j){'other-rider'}else{'mark-rider'}) -or
                        !(Test-KmcManifestJsonInteger $o.command) -or !$o.command -or
                        $a.damageModifiers -isnot [array] -or $a.damageModifiers.Count) {throw 'Wrong incoming command or buff lifetime.'}
                    Assert-FixtureChronology 'incoming control' @($prior,$a.frame,$s.expiry)
                    $prior=$a.frame
                    if ($a.actor -cne $actor -or $a.target -cne $f.rider -or $a.acBonuses -isnot [array] -or
                        $a.acBonuses.Count -ne $j) {throw 'Wrong incoming Challenge adjustment.'}
                    if ($j) {
                        Assert-FixtureInteger $a.acBonuses[0].value -2 'bystander AC'
                        if ($a.acBonuses[0].source -cne '9fbfdc4497a6bfc289c20381bf90dd31') {throw 'Wrong AC source.'}
                    }
                }
            }
            if ($company) {
                $guest=$m.attacks[1]
                Assert-FixtureFlags $guest @('acted','onFoot') $true
                if ($s.other -cin @($unit.rider,$unit.horse) -or $guest.case -cne 'guest-mark' -or
                    $guest.actor -cne $unit.rider -or $guest.target -cne $f.foe.id -or $guest.rolls -isnot [array] -or $guest.rolls.Count -ne 1) {throw 'Guest identity'}
                $g=$guest.rolls[0]
                Assert-MountedChallengePair $g.mountedPair
                Assert-FixtureFlags $g @('melee') $true
                Assert-FixtureFlags $g @('opportunity') $false
                Assert-CompletedOrder $guest
                Assert-FixtureInteger $g.guestBonus 0 'no rider bonus on guest attack'
                Assert-FixtureChronology 'guest attack' @($s.expiry,$g.frame,$guest.order.frame,$m.dismountFrame)
                Assert-FixtureInteger $g.command $guest.command 'guest attack'
                if ($g.actor -cne $unit.rider -or $g.target -cne $f.foe.id -or $g.weapon -cne $unit.weapon -or
                    $g.acBonuses -isnot [array] -or $g.acBonuses.Count -or $g.damageModifiers -isnot [array] -or
                    $g.damageModifiers.Count) { throw 'Ranger borrowed Challenge.' }
            }
            return
        }
        Assert-FixtureInteger $m.other.durability 128 'mounted bystander durability'
        Assert-FixtureFlags $m.other @('noLoot','noXp') $true
        Assert-FixtureFlags $m @('otherRemoved') $true
        Assert-FixtureInteger $f.beforeCommand.resourceLeft 2 'mounted L5 initial uses'
        $cases = @(@('rider-mark',$f.rider,$f.foe.id,'RiderMelee',5,0),
            @('horse-mark',$f.horse,$f.foe.id,'MountPrimaryNatural',0,0),
            @('rider-other',$f.rider,$m.other.id,'RiderMelee',0,0),
            @('horse-other',$f.horse,$m.other.id,'MountPrimaryNatural',0,0),
            @('mark-rider',$f.foe.id,$f.rider,'',0,0),@('other-rider',$m.other.id,$f.rider,'',0,-2))
        if ($m.attacks -isnot [array] -or $m.attacks.Count -ne $cases.Count) { throw 'Missing mounted attack controls.' }
        $lastFrame=$f.afterCommand.frame
        $index=0
        foreach ($order in @($m.markedOrder,$m.otherOrder)) {
            if ($order.principal -cne $f.rider -or $order.target -cne $cases[2*$index][2] -or
                !(Test-KmcManifestJsonInteger $order.clickFrame) -or !(Test-KmcManifestJsonInteger $order.stopFrame) -or
                !(Test-KmcManifestJsonInteger $order.settledFrame) -or $order.clickFrame -lt $lastFrame -or
                $order.stopFrame -lt $order.clickFrame -or $order.settledFrame -lt $order.stopFrame -or
                $order.settledFrame -gt $m.dismountFrame) { throw 'Wrong real-time rider order or Stop interval.' }
            foreach ($field in @('orders','rider','horse','duplicates')) {
                Assert-FixtureInteger $order.before.$field $(if ($field -ceq 'duplicates') {0} else {$index}) "before order $field"
                Assert-FixtureInteger $order.after.$field $(if ($field -ceq 'duplicates') {0} else {$index+1}) "after order $field"
            }
            $lastFrame=$order.settledFrame
            $index++
        }
        if (@($m.attacks[0..3].command | Sort-Object -Unique).Count -ne 4) { throw 'The mounted commands must be distinct.' }
        for ($i=0; $i -lt $cases.Count; $i++) {
            $name,$actor,$target,$action,$damage,$armor=$cases[$i]
            $attack=$m.attacks[$i]
            if ($attack.case -cne $name -or $attack.actor -cne $actor -or $attack.target -cne $target -or
                !(Test-KmcManifestJsonInteger $attack.command) -or $attack.rolls -isnot [array] -or $attack.rolls.Count -lt 1 -or
                (!$action -and $attack.rolls.Count -ne 1)) { throw "Wrong mounted command $name." }
            Assert-FixtureFlags $attack @('onFoot') $false
            Assert-FixtureFlags $attack @('acted') $true
            if ($action) {
                if ($attack.action -cne $action) { throw 'Wrong ordinary mounted action.' }
                $order=if ($i -lt 2) { $m.markedOrder } else { $m.otherOrder }
                $lastFrame=$order.clickFrame
                Assert-FixtureInteger $attack.lastRoll $attack.rolls[-1].roll 'last roll of mounted command'
            }
            foreach ($roll in $attack.rolls) {
                if ($roll.actor -cne $actor -or $roll.target -cne $target -or $roll.weapon -cnotmatch '^[0-9a-f]{32}$' -or
                    !(Test-KmcManifestJsonInteger $roll.roll) -or !(Test-KmcManifestJsonInteger $roll.weaponRule) -or
                    !(Test-KmcManifestJsonInteger $roll.armorRule) -or !(Test-KmcManifestJsonInteger $roll.frame) -or
                    $roll.frame -lt $lastFrame -or $roll.frame -gt $m.dismountFrame -or $roll.hit -isnot [bool] -or
                    !(Test-KmcManifestJsonInteger $roll.d20) -or $roll.d20 -lt 1 -or $roll.d20 -gt 20) { throw "Wrong mounted roll $name." }
                Assert-MountedChallengePair $roll.mountedPair
                Assert-FixtureInteger $roll.command $attack.command 'mounted weapon command'
                Assert-FixtureFlags $roll @('melee') $true
                Assert-FixtureFlags $roll @('opportunity') $false
                foreach ($field in @('damageModifiers','acBonuses')) {
                    $value=if ($field -ceq 'acBonuses') { $armor } else { $damage }
                    $mods=$roll.$field
                    if ($mods -isnot [array] -or $mods.Count -ne [int]($value -ne 0)) { throw "Wrong mounted $field in $name." }
                    if ($value) {
                        if ($mods[0].source -cne '9fbfdc4497a6bfc289c20381bf90dd31' -or
                            ($damage -gt 0 -and $mods[0].descriptor -cne 'UntypedStackable')) { throw "Wrong Challenge source in $name." }
                        Assert-FixtureInteger $mods[0].value $value 'mounted native modifier'
                    }
                }
                $lastFrame=$roll.frame
            }
            if ($action) {
                if ($order.stopFrame -lt $lastFrame) { throw 'Real-time Stop preceded a roll in its order.' }
                $lastFrame=$order.settledFrame
            }
        }
    }
    if ($high -and !$overlapCase) {
        $d=$f.threshold
        $mark='70ed298ac35cf7ea1aab9a0f9a3d4816'
        Assert-FixtureInteger $d.level $level 'threshold rider level'
        Assert-FixtureFlags $d @('demanding') ($level -eq 12)
        if ($d.markBlueprint -cne $mark -or $d.source -cne $f.rider -or $d.target -cne $f.foe.id) { throw 'Threshold mark, source or target differs.' }
        if ($level -eq 11) {
            $refused=$d.spentSwift
            Assert-FixtureFlags $refused @('available','canTarget','visible','bound','nativeCooldown','interruptAtIssue','finished') $true
            Assert-FixtureFlags $refused @('acted') $false
            if ($refused.actor -cne $f.rider -or $refused.target -cne $f.foe.id -or
                !(Test-KmcManifestJsonInteger $refused.command) -or $refused.command -eq 0 -or
                !(Test-KmcManifestJsonInteger $refused.issuedFrame) -or !(Test-KmcManifestJsonInteger $refused.finishedFrame) -or
                $refused.issuedFrame -lt $f.afterCommand.frame -or $refused.finishedFrame -lt $refused.issuedFrame -or
                !(Test-FixtureNumber $refused.swiftBefore) -or !(Test-FixtureNumber $refused.swiftAfter) -or
                $refused.swiftBefore -gt $swift[0].value -or $refused.swiftAfter -le 0 -or $refused.swiftAfter -gt $refused.swiftBefore) {
                throw 'The refused L11 command did not finish in the cooldown of the first paid cast.'
            }
            foreach ($field in @('events','debits','observerErrors')) {
                if ($refused.$field -isnot [array] -or $refused.$field.Count -ne 0) { throw "Unexpected spent-swift $field." }
            }
            foreach ($state in @($refused.before,$refused.after)) {
                Assert-FixtureGrant $state 4
                Assert-FixtureInteger $state.resourceLeft 3 'daily uses during swift refusal'
                Assert-FixtureInteger $state.marks 0 'mark count during swift refusal'
            }
            Assert-FixtureInteger $f.afterCommand.resourceLeft 3 'remaining uses from first L11 cast'
            Assert-ExtraCavalierCast $refused.secondCast $f.rider $f.foe.id 3 4 0
            $idsOfCasts=@($f.command,$refused.command,$refused.secondCast.command)
            if ($refused.secondCast.dispatchFrame -le $refused.finishedFrame -or
                @($idsOfCasts | Select-Object -Unique).Count -ne 3) {
                throw 'The original, refused and later paid L11 casts must be distinct and ordered.'
            }
        }
        $phaseEnd = if ($level -eq 11) { $refused.secondCast.finishedFrame } else { $f.afterCommand.frame }
        $names=@('own-mark','near-ordinary','near-pet','distant-pet','reengage-own','reengaged-pet','incapacitated-pet','recovered-pet')
        if ($d.attacks -isnot [array] -or $d.attacks.Count -ne $names.Count) { throw 'Missing threshold attack.' }
        for ($index=0; $index -lt $names.Count; $index++) {
            $name=$names[$index]; $case=$d.attacks[$index]
            Assert-CompletedOrder $case
            if ($name -ceq 'incapacitated-pet') {
                Assert-FixtureChronology 'incapacitation' @($phaseEnd,$d.beforeDamage.frame,$d.incapacitated.frame)
                $phaseEnd=$d.incapacitated.frame
            } elseif ($name -ceq 'recovered-pet') {
                Assert-FixtureChronology 'recovery' @($phaseEnd,$d.recovered.frame)
                $phaseEnd=$d.recovered.frame
            }
            Assert-FixtureChronology $name @($phaseEnd,$case.rolls[0].frame)
            $phaseEnd=$case.order.frame
            $own=$name -cin @('own-mark','reengage-own')
            $actor=if ($own) { $f.rider } elseif ($name -ceq 'near-ordinary') { $f.control } else { $f.horse }
            $awake=$name -cne 'incapacitated-pet'; $near=$name -cne 'distant-pet'
            $applies=$level -eq 12 -and !$own -and $awake -and $near
            if ($case.case -cne $name -or $case.actor -cne $actor -or $case.target -cne $f.foe.id -or
                $case.rolls -isnot [array] -or $case.rolls.Count -ne 1) { throw "Wrong native threshold command $name." }
            Assert-FixtureFlags $case @('onFoot','acted') $true
            $roll=$case.rolls[0]; $at=$roll.sourceThreat
            if ($roll.actor -cne $actor -or $roll.target -cne $f.foe.id -or $roll.command -ne $case.command -or
                !(Test-KmcManifestJsonInteger $roll.armorRule) -or !(Test-KmcManifestJsonInteger $roll.weaponRule) -or
                !(Test-KmcManifestJsonInteger $roll.roll) -or $at -isnot [array] -or $at.Count -ne 1) { throw "Missing incoming AC event for $name." }
            $s=$at[0]
            Assert-FixtureInteger $s.level $level 'event source level'
            Assert-FixtureFlags $s @('conscious') $awake
            Assert-FixtureFlags $s @('enemy','capabilityKnown') $true
            Assert-FixtureFlags $s @('demanding') ($level -eq 12)
            if ($awake) { Assert-FixtureFlags $s @('canAttack') $true; Assert-FixtureFlags $s @('engaged') $near }
            if ($s.id -cne $f.rider -or $s.markedTarget -cne $f.foe.id -or !(Test-FixtureNumber $s.distance) -or
                $roll.acBonuses -isnot [array] -or $roll.acBonuses.Count -ne [int]$applies -or
                $roll.damageModifiers -isnot [array] -or $roll.damageModifiers.Count -ne [int]$own) { throw "Wrong source or modifiers in $name." }
            if ($applies -and ($roll.acBonuses[0].value -ne -2 -or $roll.acBonuses[0].source -cne $mark -or $roll.acBonuses[0].caster -cne $f.rider)) {
                throw "Wrong source-owned Demanding penalty in $name."
            }
            if ($own -and ($roll.damageModifiers[0].value -ne $level -or $roll.damageModifiers[0].descriptor -cne 'UntypedStackable' -or
                $roll.damageModifiers[0].source -cne '9fbfdc4497a6bfc289c20381bf90dd31')) { throw 'Own Challenge damage differs at threshold.' }
        }
        Assert-FixtureFlags $d.move @('finished') $true
        Assert-FixtureFlags $d.move @('engaged') $false
        if ($d.move.actor -cne $f.rider -or !(Test-KmcManifestJsonInteger $d.move.command) -or
            !(Test-FixtureNumber $d.move.displacement) -or $d.move.displacement -lt 3 -or $d.beforeDamage.id -cne $f.rider -or
            $d.incapacitated.id -cne $f.rider -or $d.recovered.id -cne $f.rider -or $d.damage -le 0 -or $d.difficulty -le 0 -or
            $d.incapacitated.damage -ge $d.deathThreshold) { throw 'Threshold movement or nonfatal native damage differs.' }
        Assert-FixtureFlags $d.beforeDamage @('conscious') $true
        Assert-FixtureFlags $d.incapacitated @('dead','conscious') $false
        Assert-FixtureFlags $d.recovered @('conscious') $true
        Assert-FixtureFlags $d.recovered @('dead') $false
    }
    if ($overlapCase) {
        $o = $f.overlap
        $a = $f.rider
        $b = $o.b
        $target = $f.foe.id
        $other = $o.other.id
        $subjects = @($ids) + @($b,$o.bHorse,$other)
        if (@($subjects | Select-Object -Unique).Count -ne 7 -or
            @($subjects | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count -or
            $o.other.group -cne ('KMC.RuntimeHostile.'+$Request.runId+'-bystander')) { throw 'Overlapping Challenge actor or group identity differs.' }
        Assert-FixtureFlags $o @('publishedExact','withdrawnExact','autoLevelRestored','otherRemoved','bEquipmentRestored') $true
        Assert-FixtureFlags $o.other @('noLoot','noXp') $true
        Assert-FixtureInteger $o.other.durability 4096 'second target durability'
        Assert-SecondHire $o $b
        $marks = $o.marks
        if ($marks.a -cne $a -or $marks.b -cne $b -or $marks.target -cne $target -or
            !(Test-KmcManifestJsonInteger $marks.aBuff) -or !(Test-KmcManifestJsonInteger $marks.bBuff) -or
            $marks.aBuff -eq $marks.bBuff -or $o.separate.aTarget -cne $other -or $o.separate.bTarget -cne $target) {
            throw 'Overlap native marks have the wrong ownership.'
        }
        Assert-FixtureInteger $marks.count 2 'simultaneous marks'
        Assert-FixtureInteger $o.remainingBuff $marks.bBuff 'surviving mark identity'
        Assert-ExtraCavalierCast $o.secondCast $b $target 4 4 1
        Assert-ExtraCavalierCast $o.separate.secondCast $a $other 3 4 1
        $expected = [ordered]@{
            'a-alone-own' = @($a,12); 'a-alone-b-ranged' = @($b,0); 'a-alone-pet' = @($f.horse,0); 'a-alone-ordinary' = @($f.control,0)
            'both-b' = @($b,12); 'both-a' = @($a,12); 'both-ordinary' = @($f.control,0)
            'b-remains-own' = @($b,12); 'b-remains-a' = @($a,0); 'b-remains-pet' = @($f.horse,0)
        }
        if ($o.attacks -isnot [array] -or $o.attacks.Count -ne $expected.Count) { throw 'Missing overlap attacks.' }
        # A alone threatens in the first four attacks, but both Cavaliers have already paid.
        Assert-FixtureChronology 'overlap casts' @($f.afterCommand.frame,$o.secondCast.dispatchFrame)
        $phaseEnd=$o.secondCast.finishedFrame
        $i=0
        foreach ($name in $expected.Keys) {
            $attack=$o.attacks[$i++]
            if ($f.runId -cin @('cav02-demanding-overlap-03','cav02-demanding-overlap-04') -and $attack.rolls[0].sourceThreatStatus -cne 'observed') {
                throw 'The incoming AC observation was absent or filtered.'
            }
            Assert-CompletedOrder $attack
            if ($name -ceq 'b-remains-own') {
                Assert-FixtureChronology 'separate targets' @($phaseEnd,$o.separate.secondCast.dispatchFrame)
                $phaseEnd=$o.separate.secondCast.finishedFrame
            }
            Assert-FixtureChronology $name @($phaseEnd,$attack.rolls[0].frame)
            $phaseEnd=$attack.order.frame
            $actor,$damage=$expected[$name]
            $firstOnly=$name.StartsWith('a-alone-')
            $secondOnly=$name.StartsWith('b-remains-')
            if ($attack.case -cne $name -or $attack.actor -cne $actor -or $attack.target -cne $target -or
                $attack.rolls -isnot [array] -or $attack.rolls.Count -ne 1 -or !(Test-KmcManifestJsonInteger $attack.command)) {
                throw "Missing native attack $name."
            }
            Assert-FixtureFlags $attack @('onFoot','acted') $true
            $roll=$attack.rolls[0]
            if ($roll.actor -cne $actor -or $roll.target -cne $target -or $roll.sourceThreat -isnot [array] -or
                $roll.sourceThreat.Count -ne 2 -or $roll.damageModifiers -isnot [array] -or $roll.acBonuses -isnot [array] -or
                $roll.damageModifiers.Count -ne [int]($damage -gt 0)) { throw "Wrong native roll or modifiers for $name." }
            Assert-FixtureInteger $roll.command $attack.command 'overlap roll command'
            foreach ($field in @('roll','weaponRule','armorRule')) {
                if (!(Test-KmcManifestJsonInteger $roll.$field)) { throw "Missing overlap $field." }
            }
            Assert-FixtureFlags $roll @('opportunity') $false
            if ($actor -cne $f.control) { Assert-FixtureFlags $roll @('melee') ($name -cne 'a-alone-b-ranged') }
            foreach ($j in 0,1) {
                $source=$roll.sourceThreat[$j]
                $who=if ($j -eq 0) { $a } else { $b }
                $marked=if ($j -eq 0 -and $secondOnly) { $other } else { $target }
                if ($source.id -cne $who -or $source.markedTarget -cne $marked -or !(Test-FixtureNumber $source.distance)) { throw "Wrong source snapshot for $name." }
                Assert-FixtureInteger $source.level 12 'source Cavalier level'
                Assert-FixtureFlags $source @('demanding','conscious','enemy','capabilityKnown','canAttack') $true
                Assert-FixtureFlags $source @('engaged') ($j -eq 0 -or !$firstOnly)
            }
            if ($damage -gt 0) {
                $bonus=$roll.damageModifiers[0]
                if ($bonus.source -cne '9fbfdc4497a6bfc289c20381bf90dd31' -or $bonus.descriptor -cne 'UntypedStackable') { throw "Wrong damage source for $name." }
                Assert-FixtureInteger $bonus.value 12 'own Challenge damage'
            }
            $eligible=@(if (!$secondOnly -and $actor -cne $a) { $a }; if (!$firstOnly -and $actor -cne $b) { $b })
            if ($roll.acBonuses.Count -ne [int]($eligible.Count -gt 0)) { throw "Missing or stacked Demanding penalty for $name." }
            if ($eligible.Count) {
                $penalty=$roll.acBonuses[0]
                if ($penalty.source -cne '70ed298ac35cf7ea1aab9a0f9a3d4816' -or $penalty.caster -cnotin $eligible) { throw "Wrong native penalty owner for $name." }
                Assert-FixtureInteger $penalty.value -2 'one Demanding penalty'
            }
        }
        $rs=$o.respec
        if ($rs.b -cne $b -or $rs.previousPet -cne $o.bHorse -or $rs.levels -isnot [array] -or $rs.levels.Count -ne 12) { throw 'Respec changed an independent Cavalier or lost its native level chain.' }
        foreach ($field in @('cost','moneyBefore','moneyAfter')) {
            if (!(Test-KmcManifestJsonInteger $rs.$field) -or $rs.$field -lt 0) { throw 'Invalid native respec economy receipt.' }
        }
        $native = $rs.native.nativeRespec
        Assert-FixtureFlags $native @('installed','complete','originalPetRemoved') $true
        Assert-FixtureFlags $native @('petUpdatePending','moneyCreditPending') $false
        if ($native.errors -isnot [array] -or $native.errors.Count -or $native.originalPetId -cne $o.bHorse -or
            $null -ne $native.reboundPetId -or $rs.native.events -isnot [array] -or $rs.native.events.Count -ne 3 -or
            (@($rs.native.events | ForEach-Object kind) -join '/') -cne 'native-respec-selector-opened/native-respec-target-selected/native-respec-preview-opened' -or
            @($rs.native.events | Where-Object actorId -cne $b).Count) { throw 'Respec lacks the paid selector, preview or original Horse removal.' }
        foreach ($field in @('nativeRespecEntries','nativeRespecExits','nativePreviewEntries','nativeFinishEntries','nativeFinishExits',
            'nativeAdvanceCalls','nativeRebinds','nativeMoneyCredits')) { Assert-FixtureInteger $native.$field 1 "native respec $field" }
        foreach ($field in @('diagnosticMoneyWrites','diagnosticXpWrites','diagnosticRestCalls','diagnosticTimeAdvances')) { Assert-FixtureInteger $native.$field 0 "respec $field" }
        $direct=$f.runId -ceq 'cav02-demanding-overlap-04'
        Assert-FixtureInteger $native.nativeStartingGoldCredits ([int](!$direct)) 'observed starting-gold credits'
        Assert-FixtureInteger $native.initialMoney $rs.moneyBefore 'native starting funds'
        Assert-FixtureInteger $native.nativeCost $rs.cost 'paid native cost'
        if (!(Test-KmcManifestJsonInteger $native.nativeStartingGold) -or $native.nativeStartingGold -lt 0 -or
            !(Test-KmcManifestJsonInteger $native.nativeScrollRefund) -or $native.nativeScrollRefund -lt 0 -or
            !(Test-KmcManifestJsonInteger $native.expectedRestCount) -or $native.expectedRestCount -lt 2 -or
            !(Test-KmcManifestJsonInteger $rs.respecsBefore) -or $rs.respecsBefore -lt 0 -or $rs.moneyBefore -lt $rs.cost) { throw 'Wrong native retraining resources.' }
        Assert-FixtureInteger $native.observedRestEntries $native.expectedRestCount 'native respec rest entries'
        Assert-FixtureInteger $native.observedRestExits $native.expectedRestCount 'native respec rest exits'
        Assert-FixtureInteger $rs.moneyAfter ($rs.moneyBefore+$native.nativeStartingGold+$native.nativeScrollRefund-$rs.cost) 'settled native funds'
        Assert-FixtureInteger $rs.respecsAfter ($rs.respecsBefore+1) 'native respec use'
        if ($f.runId -cne 'cav02-demanding-overlap-01') {
            $first=$rs.firstCommit
            Assert-FixtureChronology 'retrain after separation' @($phaseEnd,$rs.previewFrame,$rs.commitFrame,$first.frame)
            if ($rs.previewFrame -eq $rs.commitFrame -or $rs.commitFrame -ne $first.frame -or
                $null -ne $rs.PSObject.Properties['incompleteNative']) { throw 'Unsettled or incomplete respec callback.' }
            Assert-FixtureFlags $first @('more','subscribed','original') $true
            Assert-FixtureFlags $first @('preview') $false
            Assert-FixtureInteger $first.level 1 'rebound level'
            Assert-FixtureInteger $first.uses $rs.respecsAfter 'rebound usage'
            Assert-FixtureInteger $first.money $rs.moneyAfter 'rebound funds'
            $initial=$first.native
            if ($direct) {
                foreach ($probe in @($initial,$native)) {
                    Assert-FixtureFlags $probe @('directRefund') $true
                    Assert-FixtureInteger $probe.nativeStartingGold 0 'no starting gold'
                    Assert-FixtureInteger $probe.moneyCallsObserved 1 'only one native credit'
                    $call=$probe.moneyCallBoundaries
                    if ($call -isnot [array] -or $call.Count -ne 1 -or $call[0].callers -isnot [array] -or
                        $probe.events -isnot [array]) { throw 'Missing direct native refund observation.' }
                    $chain=$call[0].callers
                    $gain='MonoMod.Utils.DynamicMethodDefinition.Kingmaker.Player.GainMoney_Patch3'
                    $refund='MonoMod.Utils.DynamicMethodDefinition.Kingmaker.Player+c__DisplayClass171_0.<RespecCompanion>b__0_Patch1'
                    $pos=[array]::IndexOf($chain,$gain)
                    $preview=@($probe.events | Where-Object kind -ceq 'native-respec-preview')
                    $paid=@($probe.events | Where-Object kind -ceq 'native-respec-refund-credit')
                    if ($pos -lt 0 -or $pos+1 -ge $chain.Count -or $chain[$pos+1] -cne $refund -or
                        [array]::LastIndexOf($chain,$gain) -ne $pos -or $preview.Count -ne 1 -or
                        $preview[0].actorId -cne $b -or $preview[0].nativeCallbackToken -cne '0600A3B0' -or
                        $paid.Count -ne 1 -or $paid[0].actorId -cne $b -or
                        @($probe.events | Where-Object kind -ceq 'native-respec-starting-gold').Count) {
                        throw 'Refund is not from the observed retrain callback.'
                    }
                    Assert-FixtureInteger $preview[0].frame $rs.previewFrame 'refund preview frame'
                    Assert-FixtureInteger $call[0].callbackRefund $native.nativeScrollRefund 'native refund estimate at callback'
                    foreach ($point in @($call[0],$paid[0])) {
                        Assert-FixtureInteger $point.amount $native.nativeScrollRefund 'actual refund'
                        Assert-FixtureInteger $point.moneyBefore $rs.moneyBefore 'funds before refund'
                        Assert-FixtureInteger $point.frame $first.frame 'refund frame'
                    }
                    Assert-FixtureInteger $paid[0].moneyAfter ($rs.moneyBefore+$native.nativeScrollRefund) 'funds after refund'
                }
            }
            Assert-FixtureFlags $initial @('installed','complete','originalPetRemoved') $true
            Assert-FixtureFlags $initial @('moneyCreditPending','petUpdatePending') $false
            if ($initial.errors -isnot [array] -or $initial.errors.Count -or $initial.originalPetId -cne $o.bHorse -or
                $null -ne $initial.reboundPetId) { throw 'First commit did not release the correct Horse.' }
            foreach ($key in @('nativeRebinds','nativeFinishEntries','nativeFinishExits','nativeRespecEntries','nativeRespecExits',
                'nativePreviewEntries','nativeAdvanceCalls','nativeMoneyCredits','nativeStartingGoldCredits','initialMoney',
                'nativeCost','nativeStartingGold','nativeScrollRefund','expectedRestCount','observedRestEntries','observedRestExits')) {
                Assert-FixtureInteger $initial.$key $native.$key "first respec commit $key"
            }
        }
        Assert-FixtureGrant $rs.afterA 4
        Assert-FixtureInteger $rs.afterA.resourceLeft 4 'A daily uses restored by the native trainer rest'
        Assert-FixtureInteger $rs.afterA.marks 0 'A marks after the native rest'
        foreach ($n in 1..12) {
            $step=$rs.levels[$n-1]
            if ($step.class -cne 'FighterClass' -or $step.mode -cne $(if ($n -eq 1) { 'Respec' } else { 'LevelUp' })) { throw 'Expected a native Fighter respec.' }
            Assert-FixtureInteger $step.nextLevel $n 'Fighter respec level'
        }
        foreach ($entry in @(@($rs.beforeA,2),@($rs.beforeB,3))) {
            Assert-FixtureGrant $entry[0] 4
            Assert-FixtureInteger $entry[0].resourceLeft $entry[1] 'spent pool at combat end'
            Assert-FixtureInteger $entry[0].marks 0 'marks at combat end'
        }
        Assert-FixtureFlags $rs @('hasPet','demanding','resourceOwned') $false
        Assert-FixtureFlags $rs.afterB @('feature') $false
        foreach ($field in @('abilities','featureCount','marks')) { Assert-FixtureInteger $rs.afterB.$field 0 "respec $field" }
        Assert-FixtureInteger $rs.fighterLevel 12 'respec Fighter level'
        Assert-FixtureInteger $rs.cavalierLevel 0 'respec Cavalier level'
        $multi=$rs.multiclass
        if ($multi.rider -cne $a -or $multi.builder.class -cne 'FighterClass' -or $multi.builder.mode -cne 'LevelUp' -or
            !(Test-KmcManifestJsonInteger $multi.threshold) -or $multi.threshold -le $previousXp) { throw 'Invalid native multiclass level.' }
        Assert-FixtureInteger $multi.xpBefore $previousXp 'multiclass starting XP'
        Assert-FixtureInteger $multi.xpAfter $multi.threshold 'multiclass final XP'
        Assert-FixtureInteger $multi.builder.nextLevel 13 'multiclass builder level'
        Assert-FixtureInteger $multi.level 13 'multiclass character level'
        Assert-FixtureInteger $multi.cavalierLevel 12 'multiclass Cavalier level'
        Assert-FixtureInteger $multi.fighterLevel 1 'multiclass Fighter level'
        Assert-FixtureGrant $multi.challenge 4
        Assert-FixtureInteger $multi.challenge.resourceLeft 4 'daily uses preserved after Fighter level'
        Assert-FixtureInteger $multi.challenge.marks 0 'multiclass residual marks'
    }
    if ($life) {
        $l=$f.life
        $primary=$f.foe.id
        $other=$l.secondary.id
        if ($other -isnot [string] -or [string]::IsNullOrWhiteSpace($other) -or $other -cin $ids -or
            $l.secondary.group -cne ('KMC.RuntimeHostile.'+$Request.runId+'-bystander')) { throw 'Life selection secondary identity differs.' }
        Assert-FixtureFlags $l @('secondaryRemoved','secondaryMemory') $true
        foreach ($entry in @(@($l.primaryReady,$primary,$foeBlueprint,$l.prepareFirst),
            @($l.secondaryReady,$other,'e7aa96d15a45238438ae4cfb476f6bb9',$l.prepareUnconscious))) {
            $start,$subject,$blueprint,$stimulus=$entry
            if ($start.id -cne $subject -or $start.blueprint -cne $blueprint -or
                !(Test-KmcManifestJsonInteger $start.hp) -or $start.hp -le 0 -or $start.hp -ne $stimulus.before.hp) {
                throw 'Life setup does not match the exact subject and starting HP.'
            }
            Assert-FixtureFlags $start @('conscious') $true
            Assert-FixtureFlags $start @('dead','immortal','pet','hasMaster') $false
            Assert-FixtureInteger $start.temporaryHp 0 'initial temporary HP'
        }
        Assert-FixtureInteger $l.primaryReady.dying 0 'dying flag on direct-death target'
        if (!(Test-KmcManifestJsonInteger $l.secondaryReady.constitution) -or $l.secondaryReady.constitution -le 0 -or
            !(Test-KmcManifestJsonInteger $l.dyingBefore) -or $l.dyingBefore -lt 0) { throw 'Invalid native dying interval.' }
        Assert-FixtureInteger $l.secondaryReady.dying $l.dyingBefore 'original dying flag count'
        Assert-FixtureFlags $l.secondary @('noLoot','noXp') $true
        Assert-FixtureInteger $l.secondary.durability 0 'lethal secondary HP lease'
        Assert-FixtureInteger $f.dailyAfterSetup.resourceLeft 2 'two L5 uses before life cases'
        Assert-FixtureInteger $f.afterCommand.resourceLeft 1 'first legal life use'
        foreach ($sample in @(@('directDeath',$primary,$true,$false),@('revived',$primary,$false,$true),
            @('unconsciousBeforeCast',$other,$false,$false),@('recovered',$other,$false,$true),
            @('unconsciousMarked',$other,$false,$false),@('laterDeath',$other,$true,$false))) {
            $state=$l.($sample[0])
            if ($state.id -cne $sample[1] -or !(Test-KmcManifestJsonInteger $state.frame) -or
                !(Test-KmcManifestJsonInteger $state.hp) -or ($state.hp -gt 0) -ne $sample[3]) { throw "Wrong life sample $($sample[0])." }
            Assert-FixtureFlags $state @('dead') $sample[2]
            Assert-FixtureFlags $state @('conscious') $sample[3]
            Assert-FixtureInteger $state.temporaryHp 0 'HP lease during life transition'
        }
        foreach ($stimulus in @(@('prepareFirst',$primary),@('prepareUnconscious',$other),@('markedToUnconscious',$other),@('laterDamage',$other))) {
            $d=$l.($stimulus[0])
            if ($d.before.id -cne $stimulus[1] -or $d.after.id -cne $stimulus[1] -or $d.target -cne $stimulus[1] -or $d.source -cne $f.rider -or
                !(Test-KmcManifestJsonInteger $d.rule) -or !(Test-KmcManifestJsonInteger $d.amount) -or $d.amount -le 0 -or
                $d.before.hp - $d.after.hp -ne $d.amount) { throw 'Native life stimulus does not match its actors and HP delta.' }
        }
        Assert-FixtureInteger $l.prepareFirst.after.hp 1 'positive preparation HP'
        if ($l.weaponAttempts -isnot [array] -or $l.weaponAttempts.Count -lt 1 -or $l.weaponAttempts.Count -gt 5 -or $l.kills -isnot [array] -or
            $l.kills.Count -ne 1 -or $l.closures -isnot [array] -or $l.closures.Count -ne 2) { throw 'Unbounded or incomplete life attribution.' }
        Assert-FixtureChronology 'first target preparation' @($f.afterCommand.frame,$l.prepareFirst.before.frame,$l.prepareFirst.after.frame)
        $phaseEnd=$l.prepareFirst.after.frame
        foreach ($swing in $l.weaponAttempts) {
            Assert-FixtureFlags $swing @('acted') $true
            Assert-CompletedOrder $swing
            Assert-FixtureChronology 'marked swing' @($phaseEnd,$swing.rolls[0].frame)
            $phaseEnd=$swing.order.frame
            if ($swing.rolls -isnot [array] -or $swing.rolls.Count -ne 1) { throw 'Life attack did not produce exactly one roll.' }
            $roll=$swing.rolls[0]
            Assert-FixtureFlags $roll @('melee') $true
            Assert-FixtureFlags $roll @('opportunity') $false
            if ($roll.command -ne $swing.command -or $roll.actor -cne $f.rider -or $roll.target -cne $primary -or
                $roll.damageModifiers.Count -ne 1 -or $roll.damageModifiers[0].source -cne '9fbfdc4497a6bfc289c20381bf90dd31' -or
                $roll.damageModifiers[0].descriptor -cne 'UntypedStackable' -or $roll.damageModifiers[0].value -ne 5) { throw 'Wrong weapon attack on the marked foe.' }
        }
        $fatal=$l.weaponAttempts[-1]; $kill=$l.kills[0]
        if ($fatal.fatalDamage -lt 1 -or !(Test-KmcManifestJsonInteger $fatal.damageRule) -or $fatal.rolls[0].hit -ne $true -or
            !(Test-KmcManifestJsonInteger $kill.roll) -or $kill.roll -ne $fatal.rolls[0].roll -or $kill.attacker -cne $f.rider -or
            $kill.target -cne $primary -or $kill.frame -lt $fatal.rolls[0].frame -or $kill.frame -gt $l.directDeath.frame) { throw 'Wrong killer, native attack or event ordering.' }
        Assert-FixtureFlags $kill @('attributed') $true
        if ($l.closures[0].caster -cne $f.rider -or $l.closures[0].target -cne $primary -or $l.closures[0].reason -cne 'TargetDead' -or
            $l.closures[1].caster -cne $f.rider -or $l.closures[1].target -cne $other -or $l.closures[1].reason -cne 'TargetUnconscious' -or
            $l.closures[1].frame -gt $l.laterDeath.frame -or $l.closures[1].frame -lt $l.secondCast.finishedFrame) { throw 'Wrong Challenge close reason, target or time.' }
        $again=$l.recoveryAttacks
        if ($again -isnot [array] -or $again.Count -ne 1 -or $again[0].case -cne 'revived-unmarked' -or $again[0].acted -ne $true -or
            $again[0].rolls.Count -ne 1 -or $again[0].rolls[0].hit -isnot [bool] -or
            $again[0].rolls[0].damageModifiers.Count -ne 0 -or $again[0].rolls[0].acBonuses.Count -ne 0 -or
            $again[0].rolls[0].command -ne $again[0].command -or $again[0].rolls[0].actor -cne $f.rider -or $again[0].rolls[0].target -cne $primary) {
            throw 'The revived target did not take an ordinary unmarked attack.'
        }
        Assert-CompletedOrder $again[0]
        Assert-FixtureFlags $again[0].rolls[0] @('melee') $true
        Assert-FixtureFlags $again[0].rolls[0] @('opportunity') $false
        $revival=$l.revival
        if ($revival.resurrections -isnot [array] -or $revival.resurrections.Count -ne 1 -or
            $revival.transitions -isnot [array] -or $revival.transitions.Count -ne 1 -or
            $revival.transitions[0].previous -cne 'Dead' -or $revival.returned.inGame -isnot [bool] -or
            $revival.reactivated -isnot [bool] -or $revival.reactivated -eq $revival.returned.inGame) {
            throw 'Missing the exact resurrection callback and native transition out of death.'
        }
        foreach ($point in @($revival.before,$revival.returned,$revival.last)) {
            Assert-FixtureFlags $point @('registered') $true
            Assert-FixtureFlags $point @('destroying') $false
        }
        Assert-FixtureFlags $revival.before @('dead') $true
        Assert-FixtureFlags $revival.before @('conscious') $false
        Assert-FixtureFlags $revival.returned @('finallyDead') $false
        Assert-FixtureFlags $revival.last @('awake','inGame','hasView') $true
        Assert-FixtureFlags $revival.last @('finallyDead') $false
        Assert-FixtureFlags $revival @('released') $true
        if ($revival.before.id -cne $primary -or $revival.before.hp -ne $l.directDeath.hp) { throw 'Death subject changed.' }
        Assert-FixtureInteger $revival.before.temporaryHp 0 'durability at resurrection'
        foreach ($point in @($revival.resurrections[0],$revival.returned,$revival.transitions[0],$revival.last,$revival.protected,$revival.afterAttack)) {
            if ($point.id -cne $primary -or !(Test-KmcManifestJsonInteger $point.hp) -or $point.hp -le 0) {
                throw 'Wrong subject or no native health recovery.'
            }
        }
        foreach ($point in @($revival.resurrections[0],$revival.returned,$revival.transitions[0],$revival.last,$revival.afterAttack)) {
            Assert-FixtureInteger $point.temporaryHp 0 'temporary HP outside the unmarked attack'
        }
        foreach ($point in @($revival.transitions[0],$revival.last,$revival.protected,$revival.afterAttack)) {
            Assert-FixtureFlags $point @('conscious') $true
            Assert-FixtureFlags $point @('dead') $false
        }
        Assert-FixtureInteger $revival.protected.temporaryHp 128 'temporary HP for only the unmarked attack'
        Assert-FixtureChronology 'resurrection call' @($l.directDeath.frame,$revival.before.frame,
            $revival.resurrections[0].frame,$revival.returned.frame,$revival.last.frame)
        Assert-FixtureChronology 'return to combat' @($revival.before.frame,$revival.transitions[0].frame,
            $revival.last.frame,$l.revived.frame,$revival.protected.frame,$again[0].rolls[0].frame)
        Assert-FixtureChronology 'unmarked control cleanup' @($again[0].order.frame,$revival.afterAttack.frame,
            $l.prepareUnconscious.before.frame)
        if ($f.runId -ceq 'cav02-challenge-life-04') {
            Assert-FixtureFlags $l.joined @('oldGroupReleased') $true
            Assert-FixtureFlags $l @('sharedGroupCleared','primaryMemoryRetained') $true
            Assert-FixtureFlags $f.cleanup @('peerMemoryRemoved') $true
            foreach ($snapshot in @($l.joined,$l.primaryReady,$revival.before,$revival.returned,$revival.last)) {
                Assert-FixtureFlags $snapshot @('originalRegistered','exactMembership') $true
                Assert-FixtureFlags $snapshot @('originalGroupDisposed') $false
                Assert-FixtureInteger $snapshot.registeredGroups 1 'unique registered life group'
                if ($snapshot.livingPeer -cne $other -or $snapshot.groupId -cne $f.foe.group -or
                    $snapshot.inGame -isnot [bool] -or $snapshot.nativePlaceholder -isnot [bool] -or
                    ($snapshot.inGame -and $snapshot.nativePlaceholder) -or $snapshot.PSObject.Properties['failedPredicate']) {
                    throw 'The group identity or native binding changed during the life route.'
                }
                Assert-FixtureInteger $snapshot.originalGroupSize (1+[int]$snapshot.inGame) 'exact life membership'
            }
            foreach ($point in @($l.joined,$l.primaryReady,$revival.last)) { Assert-FixtureFlags $point @('inGame') $true }
            # A synchronous death can retain both members until the next group tick.
            # Detached subjects require singleton membership above. An attached corpse must
            # remain in the same group through the synchronous native return.
            if ($revival.before.inGame) {
                Assert-FixtureFlags $revival.before @('awake','hasView','finallyDead') $true
                Assert-FixtureFlags $revival.returned @('inGame','awake','hasView') $true
                Assert-FixtureInteger $revival.returned.frame $revival.before.frame 'attached synchronous return'
            }
            Assert-FixtureChronology 'living peer retained across death' @($f.afterCommand.frame,$l.joined.groupFrame,
                $l.primaryReady.groupFrame,$l.prepareFirst.before.frame,$l.directDeath.frame,$revival.before.groupFrame,
                $revival.resurrections[0].frame,$revival.returned.groupFrame,$revival.last.groupFrame,$l.revived.frame)
            foreach ($point in @($revival.before,$revival.returned,$revival.last)) {
                Assert-FixtureInteger $point.groupFrame $point.frame 'life group sample frame'
            }
        }
        $second=$l.secondCast
        Assert-FixtureInteger $second.before.resourceLeft 1 'second cast starting pool'
        Assert-FixtureInteger $second.after.resourceLeft 0 'second cast ending pool'
        Assert-FixtureInteger $second.after.marks 1 'second legal mark'
        if ($second.events.Count -ne 1 -or $second.debits.Count -ne 2 -or $second.errors.Count -ne 0 -or $second.events[0].actionType -cne 'Swift') { throw 'Second legal Challenge did not act and spend exactly once.' }
        foreach ($edge in @($second.events)+@($second.debits)) {
            if ($edge.command -ne $second.command -or $edge.actor -cne $f.rider -or $edge.target -cne $other -or
                !(Test-KmcManifestJsonInteger $edge.frame) -or $edge.frame -lt $second.dispatchFrame -or $edge.frame -gt $second.finishedFrame) { throw 'Second cast has an unrelated command event.' }
        }
        $swift=@($second.debits | Where-Object kind -ceq 'swift'); $spend=@($second.debits | Where-Object kind -ceq 'resource')
        if ($swift.Count -ne 1 -or $swift[0].token -cne '0600c3bb' -or $swift[0].before -ne 0 -or $swift[0].value -le 0 -or
            $spend.Count -ne 1 -or $spend[0].token -cne '06001eb1' -or $spend[0].amount -ne 1 -or $spend[0].before -ne 1 -or
            $spend[0].resource -cne '41793a4d36279bbceeca0b2d0a3eaa6f') { throw 'Second cast does not own both native costs.' }
        Assert-FixtureSwiftWrite $swift[0]
        if ($l.refusals.Count -ne 2 -or $l.refusals[0].case -cne 'unconscious' -or $l.refusals[0].target -cne $other -or
            $l.refusals[0].canTargetAtCheck -ne $false -or $l.refusals[0].targetCheck -cne 'TargetNotConscious' -or $l.refusals[0].before.resourceLeft -ne 1 -or
            $l.refusals[1].case -cne 'unaffordable' -or $l.refusals[1].target -cne $primary -or $l.refusals[1].available -ne $false -or
            $l.refusals[1].targetCheck -cne 'None' -or $l.refusals[1].before.resourceLeft -ne 0) { throw 'Wrong unconscious or unaffordable command.' }
        foreach ($command in $l.refusals) {
            if ($command.actor -cne $f.rider -or $command.acted -ne $false -or $command.finished -ne $true -or
                $command.debits.Count -ne 0 -or $command.events.Count -ne 0 -or $command.observerErrors.Count -ne 0 -or
                $command.swiftBefore -ne 0 -or $command.swiftAfter -ne 0 -or !(Compare-FixtureReceipt $command.before $command.after)) { throw 'A refused life command spent or changed state.' }
        }
        # Kill and mark closure can occur inside the fatal attack, before its order ends.
        foreach ($callback in @($kill,$l.closures[0])) {
            Assert-FixtureChronology 'fatal callback' @($fatal.rolls[0].frame,$callback.frame,$l.directDeath.frame)
        }
        Assert-FixtureChronology 'death and revival' @($phaseEnd,$l.directDeath.frame,$l.revived.frame,$again[0].rolls[0].frame)
        Assert-FixtureChronology 'unconscious refusal and recovery' @($again[0].order.frame,
            $l.prepareUnconscious.before.frame,$l.prepareUnconscious.after.frame,$l.unconsciousBeforeCast.frame,
            $l.refusals[0].frameIssued,$l.refusals[0].frameEnded,$l.recovered.frame,$second.dispatchFrame)
        Assert-FixtureChronology 'second mark and later death' @($second.dispatchFrame,$second.finishedFrame,
            $l.markedToUnconscious.before.frame,$l.markedToUnconscious.after.frame,$l.unconsciousMarked.frame,
            $l.laterDamage.before.frame,$l.laterDamage.after.frame,$l.laterDeath.frame,
            $l.refusals[1].frameIssued,$l.refusals[1].frameEnded)
        Assert-FixtureChronology 'unconscious closure' @($l.markedToUnconscious.before.frame,$l.closures[1].frame,$l.unconsciousMarked.frame)
        Assert-FixtureInteger $l.after.resourceLeft 0 'remaining daily uses after later death'
        Assert-FixtureInteger $l.after.marks 0 'residual marks after later death'
        if ($l.dyingDuring -lt 1 -or $l.dyingBefore -ne $l.dyingAfter -or $l.dyingDuring -ne [Math]::Max(1,[int]$l.dyingBefore)) { throw 'Unrestored dying-condition fixture.' }
    }
    if ($rules) {
        Assert-FixtureGrant $f.dailyBeforeSetup 2
        Assert-FixtureGrant $f.dailyAfterSetup 2
        Assert-FixtureInteger $f.dailyAfterSetup.resourceLeft 2 'L5 initial daily uses'
        Assert-FixtureInteger $f.beforeCommand.resourceLeft 2 'uses available before the first legal cast'
        Assert-FixtureGrant $f.restBefore 2
        Assert-FixtureGrant $f.restAfter 2
        Assert-FixtureInteger $f.restBefore.resourceLeft $f.afterCommand.resourceLeft 'spent use before rest'
        Assert-FixtureInteger $f.restAfter.resourceLeft 2 'native daily restoration'
        Assert-FixtureInteger $f.restBefore.marks 0 'marks at combat end'
        Assert-FixtureInteger $f.restAfter.marks 0 'marks after native rest'
        $other = $f.bystander
        if ($other.id -isnot [string] -or [string]::IsNullOrWhiteSpace($other.id) -or $other.id -cin $ids -or
            $other.group -cne ('KMC.RuntimeHostile.' + $Request.runId + '-bystander')) { throw 'Rules bystander identity differs.' }
        Assert-FixtureFlags $other @('noLoot','noXp') $true
        Assert-FixtureInteger $other.durability 128 'bystander temporary durability'
        Assert-FixtureFlags $f @('bystanderRemoved','rangedEquipmentRestored') $true
        $subjects = [ordered]@{self=$f.rider;friendly=$f.horse;hidden=$f.foe.id;canceled=$f.foe.id;duplicate=$f.foe.id;replacement=$other.id}
        if ($f.refusals -isnot [array] -or $f.refusals.Count -ne $subjects.Count) { throw 'Six distinct native refusal cases are required.' }
        $phaseEnd=0
        foreach ($name in $subjects.Keys) {
            $matching = @($f.refusals | Where-Object case -ceq $name)
            if ($matching.Count -ne 1) { throw "Missing native refusal $name." }
            $refusal = $matching[0]
            if ($refusal.actor -cne $f.rider -or $refusal.target -cne $subjects[$name] -or -not (Test-KmcManifestJsonInteger $refusal.command) -or
                -not (Test-KmcManifestJsonInteger $refusal.frameIssued) -or -not (Test-KmcManifestJsonInteger $refusal.frameEnded) -or
                $refusal.frameEnded -lt $refusal.frameIssued -or -not (Compare-FixtureReceipt $refusal.before $refusal.after)) { throw "Native refusal identity or budget changed for $name." }
            if ($name -ceq 'duplicate') {
                Assert-FixtureChronology 'pre-cast refusals' @($phaseEnd,$f.dispatchFrame)
                $phaseEnd=$f.afterCommand.frame
            }
            Assert-FixtureChronology $name @($phaseEnd,$refusal.frameIssued)
            $phaseEnd=$refusal.frameEnded
            Assert-FixtureGrant $refusal.before 2
            $marked = $name -cin @('duplicate','replacement')
            Assert-FixtureInteger $refusal.before.marks ([int]$marked) "marks before $name"
            Assert-FixtureInteger $refusal.before.resourceLeft $(if ($marked) { $f.afterCommand.resourceLeft } else { $f.beforeCommand.resourceLeft }) "uses before $name"
            Assert-FixtureFlags $refusal @('canTargetAtIssue') ($name -cin @('hidden','canceled'))
            Assert-FixtureFlags $refusal @('canTargetAtCheck') ($name -ceq 'canceled')
            Assert-FixtureFlags $refusal @('visibleAtCheck') ($name -cne 'hidden')
            Assert-FixtureFlags $refusal @('acted') $false
            Assert-FixtureFlags $refusal @('finished') $true
            foreach ($key in @('events','debits','observerErrors')) {
                if ($refusal.$key -isnot [array] -or $refusal.$key.Count -ne 0) { throw "Refused command $name has a $key observation." }
            }
            foreach ($key in @('swiftBefore','swiftAfter')) {
                if (-not (Test-FixtureNumber $refusal.$key) -or $refusal.$key -ne 0) { throw "Refused command $name changed swift." }
            }
        }
        $cases = [ordered]@{
            'own-melee-mark' = @($f.rider,$f.foe.id,5,0)
            'own-opportunity-mark' = @($f.rider,$f.foe.id,5,0)
            'own-melee-bystander' = @($f.rider,$other.id,0,0)
            'own-ranged-mark' = @($f.rider,$f.foe.id,0,0)
            'pet-melee-mark' = @($f.horse,$f.foe.id,0,0)
            'other-attacker-mark' = @($f.control,$f.foe.id,0,0)
            'mark-attacks-caster' = @($f.foe.id,$f.rider,0,0)
            'bystander-attacks-caster' = @($other.id,$f.rider,0,-2)
        }
        if ($f.attacks -isnot [array] -or $f.attacks.Count -ne $cases.Count) { throw 'Eight distinct native attack controls are required.' }
        foreach ($name in $cases.Keys) {
            $attackRows = @($f.attacks | Where-Object case -ceq $name)
            if ($attackRows.Count -ne 1) { throw "Missing native attack $name." }
            $attack = $attackRows[0]
            Assert-FixtureChronology $name @($phaseEnd,$attack.rolls[0].frame)
            $phaseEnd=$attack.rolls[0].frame
            if ($name -cnotin @('own-opportunity-mark','mark-attacks-caster','bystander-attacks-caster')) {
                Assert-CompletedOrder $attack
                $phaseEnd=$attack.order.frame
            }
            $expected = $cases[$name]
            if ($attack.actor -cne $expected[0] -or $attack.target -cne $expected[1] -or $attack.rolls -isnot [array] -or $attack.rolls.Count -ne 1 -or
                -not (Test-KmcManifestJsonInteger $attack.command)) { throw "Native attack subjects differ for $name." }
            Assert-FixtureFlags $attack @('onFoot','acted') $true
            $roll = $attack.rolls[0]
            $opp = $name -ceq 'own-opportunity-mark'
            Assert-FixtureFlags $roll @('opportunity') $opp
            if ($opp) {
                if (-not (Test-KmcManifestJsonInteger $attack.reactionsBefore) -or $attack.reactionsBefore -lt 1) { throw 'Native reaction was unavailable.' }
                Assert-FixtureInteger $attack.reactionsAfter ($attack.reactionsBefore - 1) 'native reaction cost'
            }
            if ($roll.actor -cne $attack.actor -or $roll.target -cne $attack.target -or $roll.weapon -cnotmatch '^[0-9a-f]{32}$' -or
                $roll.hit -isnot [bool] -or $roll.melee -isnot [bool] -or (($name -ceq 'own-ranged-mark' -and $roll.melee) -or ($name -cnotin @('own-ranged-mark','other-attacker-mark') -and !$roll.melee)) -or
                -not (Test-KmcManifestJsonInteger $roll.d20) -or $roll.d20 -lt 1 -or $roll.d20 -gt 20) { throw "Native roll differs for $name." }
            Assert-FixtureInteger $roll.command $attack.command 'attack owning the roll'
            foreach ($key in @('roll','weaponRule','attackBonus','ac','frame')) {
                if (-not (Test-KmcManifestJsonInteger $roll.$key)) { throw "Native roll lacks $key." }
            }
            foreach ($key in @('damageModifiers','acBonuses')) {
                $amount = if ($key -eq 'damageModifiers') { $expected[2] } else { $expected[3] }
                $mods = $roll.$key
                if ($mods -isnot [array] -or $mods.Count -ne [int]($amount -ne 0)) { throw "Native $key count differs for $name." }
                if ($amount -ne 0) {
                    Assert-FixtureInteger $mods[0].value $amount "rule modifier for $name"
                    if ($mods[0].source -cne '9fbfdc4497a6bfc289c20381bf90dd31' -or
                        ($key -eq 'damageModifiers' -and $mods[0].descriptor -cne 'UntypedStackable')) { throw "Wrong modifier source for $name." }
                }
            }
        }
    }
    # The ordinary success reader always rejects a miss without splash, even when
    # all independent control evidence above was verified.
    if ($typedCase -and $deliveryCase -and $deferred) { throw 'Displaced flask miss. All independent controls verified. Types remains FAIL.' }
}

function Assert-KmcCavalierSpentReload($Request,$Cold,$Checkpoint=$null,$ControlBefore=$null) {
    $s=$Cold.spentReload
    $state=$s.challenge
    if ($Request.scenario -cne 'cavalier-challenge-reload' -or $Request.runId -cnotin @('cav02-challenge-reload-01','cav02-challenge-reload-02') -or
        $Request.cavalierCold.manual.fileName -cne 'Manual_2_KMC_CAV_SPENT.zks' -or $Request.cavalierCold.manual.internalName -cne 'KMC_CAV_SPENT' -or
        $s.inputSha256 -cnotmatch '^[0-9a-f]{64}$' -or $s.inputSha256 -cne $Request.cavalierCold.manual.sha256 -or
        $s.producerRunId -cne $Request.cavalierCold.producerRunId -or $s.producerRunId -cnotin @('cav02-challenge-spent-01','cav02-challenge-spent-02') -or
        $state.feature -isnot [bool] -or !$state.feature -or $s.control.id -cne $Request.cavalierCold.mainId -or
        $s.control.cavalierLevel -ne 0 -or $s.control.hasPet -isnot [bool] -or $s.control.hasPet) { throw 'Wrong spent-reload source or actor.' }
    foreach ($field in @('nativeMarks','sessionMarks')) {
        if (!(Test-KmcManifestJsonInteger $s.$field) -or $s.$field -ne 0) { throw 'Spent reload retained a Challenge mark.' }
    }
    $expected=@{abilities=1;featureCount=1;resourceMax=2;resourceLeft=1;marks=0}
    foreach ($key in $expected.Keys) {
        if (!(Test-KmcManifestJsonInteger $state.$key) -or $state.$key -ne $expected[$key]) { throw "Wrong spent-reload $key." }
    }
    if ($null -ne $Checkpoint) {
        foreach ($key in @('owner','pet')) {
            if ((ConvertTo-Json $Checkpoint.$key -Depth 10 -Compress) -cne (ConvertTo-Json $Cold.$key -Depth 10 -Compress)) {
                throw "Cold reload changed the checkpoint's $key."
            }
        }
        if ((ConvertTo-Json $Checkpoint.after -Depth 6 -Compress) -cne (ConvertTo-Json $state -Depth 6 -Compress) -or
            $null -eq $ControlBefore -or !(Test-KmcCavalierControlUnchanged $ControlBefore $s.control)) { throw 'Challenge or ordinary character changed over the spent reload.' }
    }
}

function Assert-KmcChargeCost($Row) {
    foreach ($key in 'standard','move','swift','horseStandard','horseMove','horseSwift') {
        $v=$Row.$key
        if (($v -isnot [double] -and $v -isnot [decimal] -and !(Test-KmcManifestJsonInteger $v)) -or !($v -ge 0) -or $v -gt 6.01) { throw "Missing or invalid charge $key." }
    }
}

# RT cooldowns tick by GameDeltaTime (0600934A), independently of the buff.
# Use the established RT lower bound for float-to-clock rounding, capped at 50 ms.
function Assert-KmcChargeElapsed($From,$To,[switch]$Dismount) {
    $elapsed=($To.ticks-$From.ticks)/10000000.0
    if ($elapsed -lt 0) {throw 'Reversed charge clock.'}
    $slack=[Math]::Min(.05,.001+.1*$elapsed)
    foreach ($key in 'standard','move','swift','horseStandard','horseMove','horseSwift') {
        $prior=[double]$From.$key
        $left=[double]$To.$key
        if ($Dismount -and $key -ceq 'move') {
            if ($prior -ne 0 -or $left -le 0 -or $left -gt 3.001 -or $left+$elapsed+$slack -lt 3) {throw 'Dismount did not pay Move.'}
        } elseif ($left -gt $prior+.001 -or $left+$elapsed+$slack -lt $prior) {
            throw "Charge $key changed outside elapsed game time."
        }
    }
}

function Assert-KmcChargeArchive($Archive,$Boundary) {
    Assert-KmcChargeCost $Archive
    if (!(Test-KmcManifestJsonInteger $Archive.ticks) -or $Archive.ticks -le 0 -or
        !(Test-KmcManifestJsonInteger $Archive.generation) -or $Archive.generation -lt 0 -or
        !(Test-KmcManifestJsonInteger $Boundary.generation) -or $Archive.generation -ne $Boundary.generation -or
        $Archive.standard -le 0 -or $Archive.pair -cne $Boundary.pair.Replace('-','') -or
        $Archive.rider -cne $Boundary.rider -or $Archive.horse -cne $Boundary.horse -or $Archive.target -cne $Boundary.target) {
        throw 'Charge archive membership or payment differs.'
    }
}

# Object handles are process-local. Across the verified Manual, match actor IDs,
# the registered pair, target, one stock fact, its absolute deadline and remaining debt.
function Assert-KmcChargeBoundary($Row,$Source,$Target,$Phase,$WriterId) {
    if ($WriterId -cnotin (Get-KmcStrikeAttempts Save)) {throw 'Unknown charge checkpoint owner.'}
    $writer=$Phase -cin @('atSave','committed')
    $active=$writer -or $Phase -ceq 'loaded'
    $mounted=$Phase -cne 'after'
    foreach ($key in 'frame','ticks','feature','targetHp','targetDamage','stock','admitted') {
        if (!(Test-KmcManifestJsonInteger $Row.$key)) { throw "Missing charge $key at $Phase." }
    }
    foreach ($key in 'idle','mounted','combat','hostile','alive') {
        if ($Row.$key -isnot [bool] -or $Row.$key -ne $(if ($key -ceq 'mounted') {$mounted} else {$true})) {
            throw "Wrong charge $key at $Phase."
        }
    }
    Assert-KmcChargeCost $Row
    if ($Row.rider -cne $Source.ownerId -or $Row.horse -cne $Source.petId -or $Row.target -cne $Target -or
        $Row.targetBlueprint -cne 'e7aa96d15a45238438ae4cfb476f6bb9' -or $Row.group -cne "KMC.RuntimeHostile.$WriterId" -or
        $Row.faction -cnotmatch '^[0-9a-f]{32}$' -or $Row.targetHp -ne 256 -or $Row.targetDamage -lt 0 -or
        $Row.frame -le 0 -or $Row.ticks -le 0 -or !$Row.feature -or $Row.stock -ne 0 -or $Row.admitted -ne [int]$writer) {
        throw "Charge identity or admission differs at $Phase."
    }
    if ($mounted -and ($Row.pair -cnotmatch '^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$' -or
        !(Test-KmcManifestJsonInteger $Row.generation) -or $Row.generation -lt 0)) {throw 'Missing restored pair.'}
    if ($active) {
        if ($Row.root -cne 'f36da144a379d534cad8e21667079066' -or !$Row.armor.buff -or $Row.standard -le 0 -or
            !(Test-KmcManifestJsonInteger $Row.end) -or $Row.end -le $Row.ticks -or
            ($Row.seconds -isnot [double] -and $Row.seconds -isnot [decimal] -and !(Test-KmcManifestJsonInteger $Row.seconds)) -or !($Row.seconds -gt 0) -or
            [Math]::Abs(($Row.end-$Row.ticks)/10000000.0-$Row.seconds) -gt .001) {throw 'No paid, live charge at boundary.'}
    } elseif ($null -ne $Row.root -or $null -ne $Row.end -or $null -ne $Row.seconds -or $Row.armor.buff -ne 0) {
        throw 'Charge persisted beyond expiry.'
    }
    Assert-KmcStrikeArmor $Row.armor $Source.ownerId $Row.armor.buff 0 $Row.frame
    if ($writer) { Assert-KmcMountedChallengeCounters $Row.controls 1 1 }
    else { Assert-KmcMountedChallengeCounters $Row.controls ([int](!$mounted)) }
}

# Caller validates actor, live root, descriptor types and process-local root handle.
# Only the presence and value of the root's contextual modifier cross processes.
function Get-KmcChargeContext($Armor) {
    $context='absent'
    foreach ($entry in $Armor.entries) {
        if ($entry[1] -ceq 'f36da144a379d534cad8e21667079066' -and $entry[2] -eq 25) {
            if ($context -cne 'absent') {throw 'Duplicate contextual charge modifier.'}
            $context="value/$($entry[3])"
        }
    }
    return $context
}

function Assert-KmcChargeOrigin($Trace,$Source) {
    $a=$Trace.activation
    $loaded=$Trace.loaded
    $first=$Trace.firstRider
    $start=$Trace.streakStart
    $world=$Trace.firstEligible
    $owner=$Source.ownerId
    if (!(Test-KmcManifestJsonInteger $Trace.watchFrom) -or $Trace.watchFrom -le 0 -or $Trace.watchFrom -gt $world.frame -or
        !(Test-KmcManifestJsonInteger $a.through) -or $a.through -ne $loaded.frame -or $a.observed -isnot [bool]) {throw 'Incomplete charge activation window.'}
    if ($a.observed) {
        foreach ($key in 'rider','childOwner','parentOwner','childCaster','parentCaster') {
            if ($a.$key -cne $owner) {throw "Wrong restored context $key."}
        }
        if ($a.guard -cne 'accepted' -or $a.stock -isnot [bool] -or $a.stock -or
            $a.child -cne 'f36da144a379d534cad8e21667079066' -or $a.parent -cne '41015fdb0353c510c32210b0f3c52db9' -or
            $a.graph -cne $a.parent -or $a.progression -isnot [bool] -or !$a.progression -or
            !(Test-KmcManifestJsonInteger $a.level) -or $a.level -ne 3 -or $a.active -isnot [bool] -or !$a.active -or
            !(Test-KmcManifestJsonInteger $a.buff) -or $a.buff -ne $loaded.armor.buff -or
            !(Test-KmcManifestJsonInteger $a.feature) -or $a.feature -ne $loaded.feature) {throw 'First restored armor decision differs.'}
    } elseif (@($a.PSObject.Properties).Count -ne 2) {throw 'Absent activation has observations.'}
    foreach ($key in 'exempt','expired','clean','noPairTurn','noPartner','riderOut','horseOut','noMarks','emptyLedger') {
        if ($Trace.final.$key -isnot [bool] -or !$Trace.final.$key) {throw "Charge settlement $key differs."}
    }
    if (!(Test-KmcManifestJsonInteger $first.frame) -or $first.frame -lt $world.frame -or $first.frame -gt $loaded.frame -or
        !(Test-KmcManifestJsonInteger $first.ticks) -or $first.ticks -lt $world.ticks -or $first.ticks -gt $loaded.ticks -or
        $first.rider -cne $owner -or !(Test-KmcManifestJsonInteger $first.end) -or $first.end -ne $loaded.end -or
        ($first.standard -isnot [double] -and $first.standard -isnot [decimal] -and !(Test-KmcManifestJsonInteger $first.standard)) -or
        !($first.standard -ge $loaded.standard) -or $first.standard -gt $Trace.archive.standard+.001 -or
        ($first.frame -lt $start.frame -and ($first.frame -ge $Trace.interrupted -or $first.ticks -gt $start.ticks))) {
        throw 'Missing or late first rider observation.'
    }
    Assert-KmcStrikeArmor $first.armor $owner $loaded.armor.buff 0 $first.frame
    $context=Get-KmcChargeContext $loaded.armor
    foreach ($p in $first,$world,$start) {
        if (!$p.PSObject.Properties['rider'] -or ($p.frame -lt $first.frame -and $null -ne $p.rider) -or
            ($p.frame -eq $first.frame -and (ConvertTo-Json $p -Compress -Depth 12) -cne (ConvertTo-Json $first -Compress -Depth 12)) -or
            ($null -ne $p.rider -and (Get-KmcChargeContext $p.armor) -cne $context)) {throw 'Contradictory early charge observation.'}
    }
    if ($start.rider -cne $Trace.loadFrames[0].rider -or $Trace.loadFrames[-1].rider -cne $owner) {throw 'Rider at settlement differs.'}
    foreach ($obs in $Trace.loadFrames) {
        if (!$obs.PSObject.Properties['rider'] -or
            ($null -ne $obs.rider -and ($obs.rider -cne $owner -or $obs.frame -lt $first.frame)) -or
            ($obs.frame -eq $first.frame -and ($obs.rider -cne $owner -or $obs.ticks -ne $first.ticks))) {
            throw 'Earliest rider differs from settlement samples.'
        }
    }
}

function Assert-KmcChargeSave($Fixture,$Source) {
    $s=$Fixture.strike
    $cp=$Fixture.checkpoint
    foreach ($phase in 'atSave','committed') {
        $x=$s.$phase
        Assert-KmcChargeBoundary $x $Source $Fixture.foe.id $phase $Fixture.runId
        if ($x.pair -cne $s.pair.id -or $x.generation -ne $s.pair.generation -or $x.feature -ne $s.feature -or
            $x.armor.buff -ne $s.handed -or $x.end -ne $s.atSave.end -or $x.faction -cne $s.atSave.faction -or
            $x.targetDamage -ne $s.atSave.targetDamage) { throw 'Saving changed charge participants or root.' }
    }
    if ($Fixture.runId -cin (Get-KmcStrikeAttempts Stamped) -and
        (Get-KmcChargeContext $s.atSave.armor) -cne (Get-KmcChargeContext $s.committed.armor)) {throw 'Charge context changed during save.'}
    Assert-KmcChargeArchive $s.archive $s.atSave
    Assert-KmcChargeElapsed $s.atSave $s.archive
    Assert-KmcChargeElapsed $s.archive $s.committed
    Assert-KmcChargeElapsed $s.atSave $s.committed
    if ($s.archive.generation -ne $s.atSave.generation -or $s.terminal -ne $s.atSave.frame -or
        $s.atSave.standard -ne $s.riderAfter.standard -or $s.atSave.move -ne $s.riderAfter.move -or
        $s.atSave.swift -ne $s.riderAfter.swift -or $s.atSave.horseStandard -ne $s.horseAfter.standard -or
        $s.atSave.horseMove -ne $s.horseAfter.move -or $s.atSave.horseSwift -ne $s.horseAfter.swift -or
        $s.atSave.frame -ne $cp.requestedFrame -or $s.committed.frame -ne $cp.completedFrame -or
        $s.atSave.frame -lt $s.terminal -or $s.committed.frame -ge $s.expiry -or
        $s.committed.ticks -lt $s.atSave.ticks -or $s.committed.standard -gt $s.atSave.standard -or
        $s.committed.move -gt $s.atSave.move) { throw 'Checkpoint outside committed charge lifetime.' }
}

function Assert-KmcCavalierChargeCold($Request,$Cold,$Producer=$null) {
    $src=$Request.cavalierCold
    $trace=$Cold.chargeCold
    $first=$trace.loaded
    if ($Request.scenario -cne 'cavalier-strike-cold' -or !(Test-KmcStrikePair $Request.runId $trace.producer) -or $src.producerRunId -cne $trace.producer -or
        $src.manual.fileName -cne 'Manual_2_KMC_CAV_CHARGE.zks' -or $src.manual.internalName -cne 'KMC_CAV_CHARGE' -or
        $trace.input -cnotmatch '^[0-9a-f]{64}$' -or $trace.input -cne $src.manual.sha256 -or
        !$src.chargeTargetId -or $src.chargeTargetId -in @($src.mainId,$src.ownerId,$src.petId) -or
        $trace.control.id -cne $src.mainId -or $trace.control.cavalierLevel -ne 0 -or
        $trace.control.hasPet -isnot [bool] -or $trace.control.hasPet -or
        !(Test-KmcManifestJsonInteger $trace.marks) -or $trace.marks -ne 0) {throw 'Cold charge source or marks differ.'}
    $expected=@{abilities=1;featureCount=1;resourceMax=1;resourceLeft=0;marks=0}
    foreach ($state in $trace.challenge,$trace.afterUses) {
        if ($state.feature -isnot [bool] -or !$state.feature) {throw 'Lost Challenge.'}
        foreach ($key in $expected.Keys) {
            if (!(Test-KmcManifestJsonInteger $state.$key) -or $state.$key -ne $expected[$key]) {throw "Changed Challenge $key on cold charge."}
        }
    }
    if ($Request.runId -cin (Get-KmcStrikeAttempts Unpaused)) {
        if ($trace.loadFrames -isnot [array] -or $trace.loadFrames.Count -ne 30) {throw 'Cold settlement length.'}
        $frame=$first.frame-29
        foreach ($obs in $trace.loadFrames) {
            if (!(Test-KmcManifestJsonInteger $obs.frame) -or $obs.frame -ne $frame -or $frame -le 0 -or
                $obs.mode -cne 'Default') {throw 'Cold load did not remain in Default.'}
            foreach ($k in 'idle','main','area','cutscene','paused') {
                if ($obs.$k -isnot [bool] -or $obs.$k -ne ($k -cin @('idle','main','area'))) {throw "Cold settlement $k."}
            }
            $frame++
        }
    }
    if ($Request.runId -cin (Get-KmcStrikeAttempts Clock)) {
        $start=$trace.streakStart
        $earliest=$trace.firstEligible
        $prev=$trace.archive.ticks
        foreach ($obs in $trace.loadFrames) {
            if (!(Test-KmcManifestJsonInteger $obs.ticks) -or $obs.ticks -lt $prev -or $obs.ticks -gt $first.ticks) {throw 'Charge load clock diverged.'}
            $prev=$obs.ticks
        }
        foreach ($point in $earliest,$start) {
            if (!(Test-KmcManifestJsonInteger $point.ticks) -or !(Test-KmcManifestJsonInteger $point.frame) -or
                $point.frame -le 0 -or $point.ticks -lt $trace.archive.ticks) {throw 'Charge clock missing.'}
            if ($null -eq $point.rider) {
                foreach ($field in 'armor','end','standard') {if ($point.PSObject.Properties[$field]) {throw 'Unowned early evidence.'}}
            } else {
                if ($point.rider -cne $src.ownerId -or !(Test-KmcManifestJsonInteger $point.end) -or $point.end -ne $first.end -or
                    ($point.standard -isnot [double] -and $point.standard -isnot [decimal] -and !(Test-KmcManifestJsonInteger $point.standard)) -or
                    $point.standard -lt $first.standard) {throw 'Early actor or debt differs.'}
                Assert-KmcStrikeArmor $point.armor $point.rider $first.armor.buff 0 $point.frame
            }
        }
        if ($start.frame -ne $trace.loadFrames[0].frame -or $start.ticks -ne $trace.loadFrames[0].ticks -or $first.ticks -ne $prev -or
            $earliest.frame -gt $start.frame -or $earliest.ticks -gt $start.ticks) {throw 'First clean frame and boundary differ.'}
        if ($earliest.frame -eq $start.frame) {
            if ($trace.PSObject.Properties['interrupted'] -or (ConvertTo-Json $earliest -Depth 10 -Compress) -cne (ConvertTo-Json $start -Depth 10 -Compress)) {throw 'Contradictory first load sample.'}
        } elseif (!(Test-KmcManifestJsonInteger $trace.interrupted) -or $trace.interrupted -le $earliest.frame -or $trace.interrupted -ge $start.frame) {throw 'Missing load interruption.'}
    }
    $origin=$Request.runId -cin (Get-KmcStrikeAttempts Origin)
    if ($origin) {Assert-KmcChargeOrigin $trace $src}
    Assert-KmcChargeArchive $trace.archive $first
    Assert-KmcChargeElapsed $trace.archive $first
    $prior=$first
    foreach ($phase in 'loaded','expired','ready','after') {
        $x=$trace.$phase
        Assert-KmcChargeBoundary $x $src $src.chargeTargetId $phase $trace.producer
        if ($x.ticks -lt $prior.ticks -or $x.frame -lt $prior.frame -or $x.feature -ne $first.feature -or
            $x.faction -cne $first.faction -or $x.targetDamage -ne $first.targetDamage -or
            ($phase -cne 'after' -and ($x.pair -cne $first.pair -or $x.generation -ne $first.generation -or
             $x.standard -gt $prior.standard -or $x.move -gt $prior.move))) {throw 'Cold charge continuity differs.'}
        Assert-KmcChargeElapsed $prior $x -Dismount:($phase -ceq 'after')
        if ($phase -cne 'after') { Assert-KmcChargeElapsed $first $x }
        $prior=$x
    }
    if ($trace.expired.ticks -lt $first.end -or $trace.expired.frame -le $first.frame -or
        $trace.ready.standard -ne 0 -or $trace.ready.move -ne 0 -or $trace.events -isnot [array] -or
        $trace.events.Count -ne 2) {throw 'No natural expiry or no ordinary next action.'}
    $edge=$trace.ready.frame
    foreach ($i in 0,1) {
        $e=$trace.events[$i]
        if ($e.kind -cne 'Dismount' -or $e.ability -cne '3af2b81f4d72bbb30501fa730fcdf36e' -or
            $e.phase -cne @('CastRequested','DispatchCompleted')[$i] -or
            $e.caster -cne $src.ownerId -or $e.target -cne $src.ownerId -or
            !(Test-KmcManifestJsonInteger $e.frame) -or $e.frame -lt $edge -or $e.frame -gt $trace.after.frame -or
            !(Test-KmcManifestJsonInteger $e.activation) -or $e.activation -le 0 -or $e.activation -ne $trace.events[0].activation -or
            (!$i -and $null -ne $e.accepted) -or ($i -and ($e.accepted -isnot [bool] -or !$e.accepted))) {throw 'Wrong cold control delivery.'}
        $edge=$e.frame
    }
    if ($null -eq $Producer) { return }
    $cp=$Producer.checkpoint
    $before=$Producer.strike.atSave
    if ($origin) {
        $saved=Get-KmcChargeContext $before.armor
        foreach ($row in $before,$Producer.strike.committed) {
            Assert-KmcStrikeArmor $row.armor $src.ownerId $Producer.strike.handed 0 $row.frame
            if ((Get-KmcChargeContext $row.armor) -cne $saved) {throw 'Wrong saved contextual armor.'}
        }
        if ((Get-KmcChargeContext $trace.firstRider.armor) -cne $saved) {throw 'Restored contextual charge armor differs.'}
    }
    Assert-KmcChargeElapsed $before $first
    if ((ConvertTo-Json $trace.archive -Compress) -cne (ConvertTo-Json $Producer.strike.archive -Compress) -or
        $Producer.runId -cne $src.producerRunId -or $cp.manual.sha256 -cne $trace.input -or
        $Producer.foe.id -cne $src.chargeTargetId -or $first.faction -cne $before.faction -or
        $first.targetDamage -ne $before.targetDamage -or $first.pair -cne $before.pair -or
        $first.end -ne $before.end -or $first.ticks -lt $before.ticks -or
        $first.standard -gt $before.standard -or $first.move -gt $before.move -or
        $first.horseStandard -gt $before.horseStandard -or
        !(Test-KmcCavalierControlUnchanged $Producer.controlIdentityAfter $trace.control)) {throw 'Checkpoint lineage or paid action differs.'}
    foreach ($key in 'owner','pet') {
        if ((ConvertTo-Json $cp.$key -Depth 10 -Compress) -cne (ConvertTo-Json $Cold.$key -Depth 10 -Compress)) {
            throw "Charge reload changed the checkpoint's $key."
        }
    }
}
