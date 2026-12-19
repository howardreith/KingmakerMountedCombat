# OFFLINE evidence for the Sprint 04 plans (scripts/Test-CavalierPlan.ps1 only). The steps, events and dice are the product's own trace of
# genuine native rules, played by CavalierPlanWorld.cs on the compiled product; what surrounds them (the hires, the fixture's identity, the
# counters and the cleanup) is SYNTHETIC and written here. It proves nothing about the game, and every launcher path refuses it.
function New-KmcPlanSample($Product, [string]$RunId, [string]$Fault = '') {
    $selection = Get-KmcCavalierPlanSelection $RunId
    $plan = ConvertFrom-Json -InputObject $selection.text
    $played = ConvertFrom-Json -InputObject ([CavalierChargeProbe]::PlayPlan($Product, $selection.text, $Fault))
    $units = $played.units; $gendarme = $null -ne $plan.actors.rider.PSObject.Properties['archetype']
    $source = [ordered]@{ producerRunId = 'cav02-foundation-horse-01'; manual = [ordered]@{ sha256 = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' }; mainId = $units.main.id; ownerId = $units.owner.id; petId = $units.ownerMount.id }
    function Sheet([int]$Level) {
        $features = @('CavalierChargeFeature:x:1'); if (-not $gendarme) { $features += 'CavalierTacticianFeature:x:1' }
        if ($Level -eq 20) { $features += $(if ($gendarme) { 'CavalierTransfixingChargeFeature:x:1' } else { 'CavalierSupremeChargeFeature:x:1' }) }
        return [ordered]@{ level = $Level; cavalier = $Level; race = 'Human'; archetypes = @($(if ($gendarme) { 'CavalierGendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b' })); orders = @([string]$plan.actors.rider.order)
            stats = [ordered]@{ BaseAttackBonus = $Level }; features = $features; abilities = @(); resources = @('CavalierChallengeResource:41793a4d36279bbceeca0b2d0a3eaa6f:6') + $(if (-not $gendarme) { 'CavalierTacticianResource:6fcc16a6de4db5a16f804dfad3dcc7d8:1' }) }
    }
    for ($i = 0; $i -lt $plan.steps.Count; $i++) { if ($plan.steps[$i].do -ceq 'levelUp') { $played.steps[$i].result = [ordered]@{ levels = @(); sheet = Sheet ([int]$plan.steps[$i].to) } } }
    $first = [int]$plan.actors.rider.level; $mounts = 2 * @($plan.steps | Where-Object { $_.do -ceq 'mount' }).Count; $charges = @($plan.steps | Where-Object { $_.do -ceq 'charge' }).Count
    $controls = [ordered]@{ shells = $mounts; bindings = $mounts; requests = $mounts + $charges; accepted = $mounts + $charges; rejected = 0; refused = 0 }
    $control = [ordered]@{ id = $units.main.id; hasPet = $false; cavalierLevel = 0; featureCount = 0; features = @(); featureIdentities = @() }
    $cleanup = [ordered]@{}; foreach ($k in 'targetRemoved','groupRemoved','factionRemoved','memoryRemoved','brainReleased','sleeplessReleased','aiRestored','pairAiRestored','pauseRestored') { $cleanup[$k] = $true }; $cleanup['errors'] = @()
    $fixture = [ordered]@{ runId = $RunId; sourceRun = $source.producerRunId; sourceSha256 = $source.manual.sha256; candidate = 'a' * 40; dll = 'b' * 64; rider = $units.owner.id; horse = $units.ownerMount.id; control = $units.main.id
        controlIdentityBefore = $control; controlIdentityAfter = $control; levels = @(); stage = 13; cleanup = $cleanup
        plan = [ordered]@{ identity = [ordered]@{ version = 1; name = $selection.name; sha256 = $selection.sha256; manifestSha256 = $selection.manifestSha256; steps = $plan.steps.Count }; units = $units
            actors = [ordered]@{ rider = [ordered]@{ levels = @(1..$first | ForEach-Object { @{ nextLevel = $_ } }); petLevels = @(); sheet = Sheet $first } }
            publication = [ordered]@{ withdrawnExact = $true; autoLevelRestored = $true }; events = $played.events; forced = $played.forced; errors = $played.errors; steps = $played.steps
            finish = [ordered]@{ unusedDice = $played.unused; selection = $true; peace = $true; mounted = 0; marks = 0; aiReasserted = 0; controls = $controls; mode = [ordered]@{ turnBased = $false; autoEndRestored = $true; modeRestored = $true }; f = 999999 }; diceReleased = $played.released } }
    $request = [ordered]@{ runId = $RunId; scenario = 'cavalier-plan'; commit = 'a' * 40; dllSha256 = 'b' * 64; cavalierCold = $source; cavalierPlan = $selection }
    $game = [ordered]@{ scenario = 'cavalier-plan'; nativeCastRequestCount = $controls.requests; dispatchAcceptedCount = $controls.accepted; dispatchRejectedCount = 0; registeredRelationshipShellCount = $controls.shells
        relationshipProcessBindingCount = $controls.bindings; cavalierIsolatedCold = [ordered]@{ owner = [ordered]@{ id = $units.owner.id }; combatFixture = $fixture } }
    return (ConvertTo-Json -InputObject ([ordered]@{ synthetic = $true; reports = @($played.reports); request = $request; game = $game }) -Depth 30 -Compress)
}
