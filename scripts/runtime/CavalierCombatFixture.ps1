# Raw evidence from the exact L1 producer through an on-foot native L5 Challenge and target removal.
function Assert-KmcCavalierCombatFixtureEvidence($Request, $Cold) {
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    if ($Request.scenario -cne 'cavalier-challenge-fixture' -or $Request.runId -cnotin @('cav02-challenge-fixture-01','cav02-challenge-fixture-02') -or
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
    Assert-FixtureGrant $f.initialChallenge 1
    Assert-FixtureInteger $f.initialChallenge.resourceLeft 1 'initial use'
    Assert-FixtureInteger $f.initialChallenge.marks 0 'initial marks'
    Assert-FixtureFlags $f.controlBefore @('feature') $false
    Assert-FixtureInteger $f.controlBefore.abilities 0 'ordinary control ability'
    Assert-FixtureInteger $f.controlBefore.featureCount 0 'ordinary control feature'
    if (-not (Compare-FixtureReceipt $f.controlBefore $f.controlAfter)) { throw 'Challenge fixture ordinary control changed.' }
    if ($f.levels -isnot [array] -or $f.levels.Count -ne 4) { throw 'Challenge fixture requires four native Cavalier levels.' }
    $previousXp = $null
    foreach ($next in 2..5) {
        $row = $f.levels[$next - 2]
        Assert-FixtureInteger $row.level $next 'level'
        Assert-FixtureInteger $row.classLevel $next 'class level'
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
    if ($f.foe.blueprint -cne 'e7aa96d15a45238438ae4cfb476f6bb9' -or $f.foe.group -cne ('KMC.RuntimeHostile.' + $Request.runId) -or
        -not (Test-FixtureNumber $f.foe.distance) -or $f.foe.distance -lt 7 -or $f.foe.distance -gt 10) { throw 'Challenge fixture foe or placement differs.' }
    Assert-FixtureFlags $f.foe @('noLoot','noXp','hostile') $true
    Assert-FixtureInteger $f.foe.durability 0 'temporary durability'
    Assert-FixtureGrant $f.beforeCommand 2
    Assert-FixtureGrant $f.afterCommand 2
    Assert-FixtureFlags $f.beforeCommand @('onFoot','visible','canTarget','available') $true
    Assert-FixtureFlags $f.beforeCommand @('turnBased','saveAllowedInCombat') $false
    Assert-FixtureFlags $f.afterCommand @('acted','finished') $true
    Assert-FixtureInteger $f.beforeCommand.marks 0 'prior mark count'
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
    Assert-FixtureInteger $use[0].amount 1 'native resource debit'
    Assert-FixtureInteger $use[0].before $f.beforeCommand.resourceLeft 'resource at native Spend'
    Assert-FixtureInteger $f.beforeCombat.riderXp $previousXp 'post-level XP'
    if ($f.beforeCombat.inventory -isnot [array] -or -not (Test-KmcManifestJsonInteger $f.beforeCombat.mainXp) -or
        -not (Test-KmcManifestJsonInteger $f.beforeCombat.money) -or -not (Compare-FixtureReceipt $f.beforeCombat $f.afterCombat) -or
        $null -ne $f.markAfterRemoval) { throw 'Challenge fixture left reward or mark residue.' }
    if ($f.cleanup.errors -isnot [array] -or $f.cleanup.errors.Count -ne 0) { throw 'Challenge fixture cleanup faulted.' }
    Assert-FixtureFlags $f.cleanup @('targetRemoved','groupRemoved','factionRemoved','memoryRemoved','brainReleased','sleeplessReleased','aiRestored','pairAiRestored','pauseRestored') $true
}
