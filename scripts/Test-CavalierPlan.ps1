[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [switch]$UpdateManifest, [switch]$ReadersOnly)
# The native plan engine's focused gate (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Offline only; nothing here is native evidence.
#  1. Every reviewed plan: its hash, vocabulary, blueprints, and refusals of malformed plans, manifests and requests.
#  2. The readers on SYNTHETIC runs of every plan: a correct run passes, and each altered one is refused for the named reason.
#  3. The compiled engine's own request checks, step shapes, trace and dice patch on the installed game's genuine rules.
# -UpdateManifest rewrites only the hashes of plans already listed (their runs and review stay the author's).
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'
if ($UpdateManifest) {
    $path = Join-Path $plans 'manifest.json'; $old = ConvertFrom-Json -InputObject (Read-KmcPlanText $path)
    $rows = @($old.plans | ForEach-Object { '    {{ "name": "{0}", "sha256": "{1}", "runs": [{2}] }}' -f $_.name, (Get-KmcPlanHash (Read-KmcPlanText (Join-Path $plans ($_.name + '.json')))), ((@($_.runs) | ForEach-Object { '"' + $_ + '"' }) -join ', ') })
    [IO.File]::WriteAllText($path, "{`n  `"schema`": 1,`n  `"plans`": [`n" + ($rows -join ",`n") + "`n  ]`n}`n", (New-Object Text.UTF8Encoding($false)))
}

# ---- 1. plans, manifest, request and registration
$manifest = Get-KmcCavalierPlanManifest
$files = @(Get-ChildItem -LiteralPath $plans -Filter '*.json' | Where-Object { $_.Name -cne 'manifest.json' } | ForEach-Object { $_.BaseName } | Sort-Object)
Check ($files.Count -gt 0 -and ($files -join ',') -ceq (@($manifest.plans | ForEach-Object { $_.name } | Sort-Object) -join ',')) 'the manifest lists exactly the plans present'
$ids = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Domain/CavalierBlueprintIds.cs'))
$native = 'C:/Dev/KingmakerBuffPlannerLab/native-blueprints-2.1.7b/extracted/Blueprints.txt'
$catalog = if (Test-Path -LiteralPath $native) { [IO.File]::ReadAllText($native) } else { $null }
foreach ($row in $manifest.plans) {
    $run = [string]$row.runs[0]; $selection = $null
    Check ($null -eq (Reason { Get-KmcCavalierPlanSelection $run })) "$($row.name): the reviewed hash, the vocabulary and the assertions hold"
    $selection = Get-KmcCavalierPlanSelection $run; $plan = ConvertFrom-Json -InputObject $selection.text
    $keys = @([regex]::Matches($selection.text, '"(?:blueprint|item|ability|fact|remove|archetype)": "([^"]+)"') | ForEach-Object { $_.Groups[1].Value }) + @($plan.targets.PSObject.Properties | ForEach-Object { if ($_.Value.PSObject.Properties['facts']) { $_.Value.facts } })
    $unknown = @($keys | Select-Object -Unique | Where-Object { if ($_ -cmatch '^[0-9a-f]{32}$') { $null -ne $catalog -and -not $catalog.Contains("`t$_`t") } else { -not $ids.Contains('CavalierBlueprintId("' + $_ + '"') } })
    Check ($unknown.Count -eq 0) ("$($row.name): every blueprint is a KMC identity or a native GUID of 2.1.7b" + $(if ($null -eq $catalog) { ' (native catalog not present: KMC identities only)' }))
    $request = [pscustomobject]@{ runId = $run; scenario = 'cavalier-plan'; cavalierPlan = (ConvertFrom-Json -InputObject (ConvertTo-Json $selection)) }
    Check ($null -eq (Reason { Assert-KmcCavalierPlanRequest $request }) -and (Get-KmcCavalierPlannedScenario $run) -ceq 'cavalier-plan') "$($row.name): its request is admitted and its run is planned"
    foreach ($field in 'text','manifest','sha256','manifestSha256','name') {
        $bad = ConvertFrom-Json -InputObject (ConvertTo-Json $request -Depth 5); $bad.cavalierPlan.$field = [string]$bad.cavalierPlan.$field + ' '
        Check ($null -ne (Reason { Assert-KmcCavalierPlanRequest $bad })) "$($row.name): a request with an altered $field is refused"
    }
}
Check ($null -ne (Reason { Get-KmcCavalierPlanSelection 'cav04-plan-mighty-l11-04' }) -and (Get-KmcCavalierPlannedScenario 'cav04-plan-mighty-l11-04') -ceq '') 'an unlisted run has no plan and no scenario'

# The engine and this validator share one vocabulary.
$steps = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs'))
$engine = @([regex]::Matches($steps.Substring($steps.IndexOf('PlanShapes ='), $steps.IndexOf('};', $steps.IndexOf('PlanShapes =')) - $steps.IndexOf('PlanShapes =')), '\{ "([a-zA-Z]+)", "([^"]*)" \}') | ForEach-Object { $_.Groups[1].Value + ':' + (@($_.Groups[2].Value.Split(' ') | Sort-Object) -join ',') } | Sort-Object)
$reader = @($script:KmcPlanShapes.Keys | ForEach-Object { $_ + ':' + (@(@($script:KmcPlanShapes[$_][0]) + @($script:KmcPlanShapes[$_][1]) | Sort-Object) -join ',') } | Sort-Object)
Check ($engine.Count -eq 20 -and ($engine -join ';') -ceq ($reader -join ';')) 'the engine and the validator accept exactly the same steps and properties'
$trace = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/CavalierPlanTrace.cs'))
$kinds = @([regex]::Matches($trace, '(?:Record|Begin|BuffRow|CommandRow|Add)\("([a-z+-]+)"') | ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -cnotin @('start','act','end') } | Select-Object -Unique | Sort-Object)
Check (($kinds -join ',') -ceq (@($script:KmcPlanEventKinds | Sort-Object) -join ',')) 'the reader knows exactly the event kinds the trace writes'

# Malformed plans.
$good = (Get-KmcCavalierPlanSelection ([string]$manifest.plans[0].runs[0])).text
function Broken([scriptblock]$Edit, [string]$Name) { $plan = ConvertFrom-Json -InputObject $good; $null = & $Edit $plan; Check ($null -ne (Reason { Assert-KmcCavalierPlanDocument $plan })) "refused: $Name" }
function Put($Object, [string]$Name, $Value) { $Object | Add-Member -NotePropertyName $Name -NotePropertyValue $Value -Force }
Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject $good) })) 'the unedited plan is accepted'
Broken { param($p) $p.cases = @() } 'a plan with zero cases'
Broken { param($p) $p.steps = @() } 'a plan with no steps'
Broken { param($p) Put $p 'grant' 1 } 'an unknown plan property'
Broken { param($p) $p.steps[0].do = 'grant' } 'a step outside the vocabulary'
Broken { param($p) Put $p.steps[0] 'free' $true } 'an unknown step property'
Broken { param($p) $p.steps[1].id = $p.steps[0].id } 'a repeated step ID'
Broken { param($p) $p.steps[1].actor = 'second' } 'an actor the plan does not have'
Broken { param($p) $p.actors.rider.level = 21 } 'level 21'
Broken { param($p) $p.actors.rider.order = 'Paw' } 'a human Paw'
Broken { param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'arena' }) } 'a lane without an arena'
Broken { param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'remove' }) } 'a third living hostile'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'charge' })[0].dice[0].values = @(21) } 'a d20 of 21'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'charge' })[0].dice[0].unit = 'nobody' } 'dice of an unknown unit'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'levelUp' })[0].to = 10 } 'a level-up that does not raise the level'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'toggle' })[0].on = 'yes' } 'a toggle state that is not a boolean'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'toggle' })[0].ability = 'trip toggle' } 'a blueprint that is neither a key nor a GUID'

# Malformed manifests, in a private copy.
$copy = Join-Path ([IO.Path]::GetTempPath()) ('kmc-plan-' + [Guid]::NewGuid().ToString('N'))
Copy-Item -LiteralPath $plans -Destination $copy -Recurse
try {
    $run = [string]$manifest.plans[0].runs[0]; $name = [string]$manifest.plans[0].name; $mf = Join-Path $copy 'manifest.json'; $pf = Join-Path $copy ($name + '.json'); $text = [IO.File]::ReadAllText($mf); $body = [IO.File]::ReadAllText($pf)
    [IO.File]::WriteAllText($pf, (Read-KmcPlanText $pf).Replace("`n", "`r`n")); Check ($null -eq (Reason { Get-KmcCavalierPlanSelection $run $copy })) 'a checkout with CRLF line endings keeps the reviewed hash'
    [IO.File]::WriteAllText($pf, $body.Replace('"values": [17]', '"values": [18]')); Check ((Reason { Get-KmcCavalierPlanSelection $run $copy }) -clike '*reviewed hash*') 'an altered plan is refused'
    [IO.File]::WriteAllText($pf, $body); Remove-Item -LiteralPath (Join-Path $copy ($name + '.assert.ps1')); Check ((Reason { Get-KmcCavalierPlanSelection $run $copy }) -clike '*no assertions*') 'a plan without assertions is refused'
    [IO.File]::WriteAllText($mf, $text.Replace($run, 'cav04-plan-other-01')); Check ($null -ne (Reason { Get-KmcCavalierPlanManifest $copy })) 'a run that does not name its plan is refused'
    [IO.File]::WriteAllText($mf, $text.Replace([string]$manifest.plans[0].runs[1], $run)); Check ($null -ne (Reason { Get-KmcCavalierPlanManifest $copy })) 'a run listed twice is refused'
} finally { Remove-Item -LiteralPath $copy -Recurse -Force }

# Every launcher and reader list that names the party save run names the plan beside it, and the plan never writes a save.
foreach ($rel in 'Invoke-KingmakerRuntimeScenario.ps1','RuntimeHarness.Common.ps1','CavalierDisplay.ps1','PersistenceProfileProtection.ps1','Recover-KmcPersistenceProfile.ps1','Test-RuntimeGameResult.ps1','Test-RuntimeRequest.ps1','Test-RuntimeResult.ps1') {
    $source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "runtime/$rel"))
    $lists = [regex]::Matches($source, "'cavalier-banner-(?:charge|aura)','cavalier-party-save'(,'cavalier-plan')?")
    Check ($lists.Count -gt 0 -and @($lists | Where-Object { -not $_.Groups[1].Success }).Count -eq 0) "$rel names the plan scenario in each of its $($lists.Count) combat list(s)"
    Check (-not $source.Contains("'cavalier-strike-save','cavalier-party-save','cavalier-plan'")) "$rel gives the plan no save"
}

# ---- 2. the readers on synthetic runs
$mighty = New-KmcPlanSample 'cav04-plan-mighty-l11-01'; $supreme = New-KmcPlanSample 'cav04-plan-supreme-l20-01'; $gendarme = New-KmcPlanSample 'cav04-plan-gendarme-l20-01'
function Read-Sample([string]$Json, [scriptblock]$Edit) {
    $o = ConvertFrom-Json -InputObject $Json; $p = $o.game.cavalierIsolatedCold.combatFixture.plan
    if ($Edit) { $null = & $Edit $p $o.game.cavalierIsolatedCold.combatFixture $o }
    return Reason { Assert-KmcCavalierPlanEvidence $o.request $o.game.cavalierIsolatedCold; Assert-KmcPlanFinalControls $o.game }
}
function Accept([string]$Json, [string]$Name) { $why = Read-Sample $Json $null; Check ($null -eq $why) ("SYNTHETIC ${Name}: a correct run passes" + $(if ($why) { ' -- ' + $why.Substring(0, [Math]::Min(700, $why.Length)) })) }
function Refuse([string]$Json, [string]$Why, [string]$Name, [scriptblock]$Edit) { $got = Read-Sample $Json $Edit; Check ($null -ne $got -and $got -clike "*$Why*") ("SYNTHETIC refused ($Why): $Name" + $(if ($null -eq $got) { ' -- ACCEPTED' } elseif ($got -cnotlike "*$Why*") { ' -- ' + $got.Substring(0, [Math]::Min(300, $got.Length)) })) }
function At($Plan, [string]$Step, [string]$Kind) { return @($Plan.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind })[0] }
Accept $mighty 'mighty-l11'; Accept $supreme 'supreme-l20'; Accept $gendarme 'gendarme-l20'
Refuse $mighty 'steps:' 'a missing step' { param($p) $p.steps = @($p.steps | Select-Object -SkipLast 1) }
Refuse $mighty 'steps:' 'two steps exchanged' { param($p) $x = $p.steps[0]; $p.steps[0] = $p.steps[1]; $p.steps[1] = $x }
Refuse $mighty 'steps:' 'a step that never ended' { param($p) $p.steps[3].PSObject.Properties.Remove('done') }
Refuse $mighty 'steps:' 'an order that was refused' { param($p) @($p.steps | Where-Object { $_.id -ceq 'charge-trip' })[0].result.acted = $false }
Refuse $mighty 'steps:' 'an unrecorded injection' { param($p) @($p.steps | Where-Object { $_.id -ceq 'spawn-trip' })[0].result.PSObject.Properties.Remove('injected') }
Refuse $mighty 'steps:' 'a native order marked as injected' { param($p) Put @($p.steps | Where-Object { $_.id -ceq 'charge-trip' })[0].result 'injected' $true }
Refuse $mighty 'plan hash:' 'a stale plan hash' { param($p) $p.identity.sha256 = 'c' * 64 }
Refuse $mighty 'plan hash:' 'a request that carries another plan' { param($p, $f, $o) $o.request.cavalierPlan.text = $o.request.cavalierPlan.text.Replace('"to": 11', '"to": 12') }
Refuse $mighty 'identity:' 'another run' { param($p, $f) $f.runId = 'cav04-plan-mighty-l11-02' }
Refuse $mighty 'identity:' 'another DLL' { param($p, $f) $f.dll = 'd' * 64 }
Refuse $mighty 'events:' 'a removed event' { param($p) $p.events = @($p.events | Where-Object { $_.n -ne 9 }) }
Refuse $mighty 'events:' 'an event credited to another step' { param($p) (At $p 'charge-trip' 'deal').step = 'charge-off' }
Refuse $mighty 'events:' 'an empty trace' { param($p) $p.events = @() }
Refuse $mighty 'events:' 'an observer fault' { param($p) $p.errors = @('roll: fault') }
Refuse $mighty 'dice:' 'a declared die that was not used' { param($p) $p.forced[0].used = @() }
Refuse $mighty 'dice:' 'a forced die nobody declared' { param($p) Put (@($p.events | Where-Object { $_.k -ceq 'die' -and $_.roll -ceq 'damage' })[0]) 'forced' 1 }
Refuse $mighty 'dice:' 'a declared value changed in the trace' { param($p) (At $p 'charge-trip' 'die').value = 13 }
Refuse $mighty 'dice:' 'a roll whose d20 was never rolled' { param($p) (At $p 'charge-trip' 'roll').d20 = 14 }
Refuse $mighty 'orders:' 'a command that acted twice' { param($p) $c = @($p.events | Where-Object { $_.step -ceq 'charge-trip' -and $_.k -ceq 'command' }); $c[1].command = $c[0].command }
Refuse $mighty 'orders:' 'the wrong actor' { param($p) (At $p 'charge-trip' 'command').unit = 'main' }
Refuse $mighty 'orders:' 'an attack outside any order' { param($p) $e = At $p 'charge-trip' 'attack'; $e.step = 'spawn-trip' }
Refuse $mighty 'arithmetic:' 'an altered total' { param($p) (At $p 'charge-trip' 'deal').damage++ }
Refuse $mighty 'arithmetic:' 'an altered chunk' { param($p) $c = (At $p 'charge-trip' 'calc').chunks[0]; $c.bonus++ }
Refuse $mighty 'arithmetic:' 'a hit the numbers do not give' { param($p) (At $p 'charge-trip' 'roll').ac = 60 }
Refuse $mighty 'hostiles:' 'a target that was not removed' { param($p) @($p.steps | Where-Object { $_.do -ceq 'remove' })[0].result.removed = $false }
Refuse $mighty 'hires:' 'a rider of another level' { param($p) $p.actors.rider.sheet.level = 11 }
Refuse $mighty 'units:' 'a rider that is the foundation owner' { param($p) $p.units.rider.id = $p.units.owner.id }
Refuse $mighty 'restored:' 'a dice patch left in place' { param($p) $p.diceReleased = $false }
Refuse $mighty 'restored:' 'combat that did not end' { param($p) $p.finish.peace = $false }
Refuse $mighty 'restored:' 'a faulted cleanup' { param($p, $f) $f.cleanup.errors = @('x') }
Refuse $mighty 'native control count' 'one dispatch too many' { param($p) $p.finish.controls.requests++ }
Refuse $mighty 'case C04A-1 level 10' 'a doubled range at level 10' { param($p) (At $p 'charge-ten' 'weapon').edge = 17 }
Refuse $mighty 'case C04A-2 Trip' 'a trip that knocked nobody down' { param($p) (At $p 'charge-trip' 'prone').unit = 'main' }
Refuse $mighty 'case C04A-2 an immune' 'a trip of an immune target' { param($p) $e = At $p 'charge-trip' 'maneuver'; $e.step = 'charge-tripimmune' }
Refuse $mighty 'case C04A-2 Bull Rush' 'a rider moved by the bull rush' { param($p) @(@($p.steps | Where-Object { $_.id -ceq 'seen-rush' })[0].result.units | Where-Object { $_.unit -ceq 'rider' })[0].at[2] = 9 }
Refuse $supreme 'case C04B-1 a hit doubles' 'a tripled hit with consistent arithmetic' { param($p) $c = (At $p 'charge-hit' 'calc').chunks[0]; $c.critical = 3 }
Refuse $supreme 'case C04B-1 precision' 'multiplied precision damage' { param($p) @((At $p 'charge-mixed' 'calc').chunks | Where-Object { $_.precision })[0].critical = 2 }
Refuse $supreme 'case C04B-2 a failed save' 'a stun of the wrong length' { param($p) (At $p 'charge-critical' 'buff+').seconds = 18 }
Refuse $supreme 'case C04B-2 a failed save' 'the wrong difficulty' { param($p) (At $p 'charge-critical' 'save').dc = 29 }
Refuse $supreme 'case C04B-2 a passed save' 'a stun after a passed save' { param($p) (At $p 'charge-resisted' 'buff+').buff = 'Stunned:09d39b38bb7c6014394b6daced9bacd3' }
Refuse $supreme 'case C04B-2 only' 'a save after an unconfirmed threat' { param($p) (At $p 'charge-critical' 'save').step = 'charge-unconfirmed' }
Refuse $gendarme 'charge-critical damage chunks' 'no extra roll on a critical' { param($p) $c = At $p 'charge-critical' 'calc'; $c.chunks = @($c.chunks | Select-Object -First 2) }
Refuse $gendarme 'case C04C-1' 'a Tactician on the Gendarme path' { param($p) $p.actors.rider.sheet.features += 'CavalierTacticianFeature:x:1' }
Refuse $gendarme 'case C04C-3 no strike stuns' 'a stunned target' { param($p) $e = At $p 'charge-critical' 'command'; $e.k = 'buff+'; Put $e 'buff' 'Stunned:09d39b38bb7c6014394b6daced9bacd3' }
# Zero, missing or extra cases.
$holder = ConvertFrom-Json -InputObject $mighty; $empty = Join-Path ([IO.Path]::GetTempPath()) ('kmc-plan-' + [Guid]::NewGuid().ToString('N')); Copy-Item -LiteralPath $plans -Destination $empty -Recurse
try {
    $assert = Join-Path $empty 'mighty-l11.assert.ps1'; $original = [IO.File]::ReadAllText($assert)
    foreach ($variant in @(@('param($Run)','zero cases'), @(($original + "`r`nCase 'extra' { }"),'an undeclared case'))) {
        [IO.File]::WriteAllText($assert, $variant[0])
        Check ((Reason { Assert-KmcCavalierPlanEvidence $holder.request $holder.game.cavalierIsolatedCold -Root $empty }) -clike '*cases: the assertions ran*') "SYNTHETIC refused (cases:): assertions with $($variant[1])"
    }
} finally { Remove-Item -LiteralPath $empty -Recurse -Force }
$sample = ConvertFrom-Json -InputObject $supreme
Check ((@(Get-KmcPlanControlOwners $sample.request $sample.game.cavalierIsolatedCold) -join ',') -ceq ($sample.game.cavalierIsolatedCold.combatFixture.plan.units.owner.id + ',' + $sample.game.cavalierIsolatedCold.combatFixture.plan.units.rider.id)) 'the mounted-control owners are the foundation owner and the hire'

# The same synthetic run inside the envelope of a genuine earlier receipt (read only), through the launcher's own request and result readers.
$receipt = 'C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav03-banner-charge-02'
if (Test-Path -LiteralPath "$receipt/runtime-game-result.json") {
    $temp = Join-Path ([IO.Path]::GetTempPath()) ('kmc-plan-' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($temp)
    try {
        $request = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$receipt/runtime-request.json")); $game = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$receipt/runtime-game-result.json"))
        $units = $sample.game.cavalierIsolatedCold.combatFixture.plan.units; $run = 'cav04-plan-supreme-l20-01'
        $text = $supreme.Replace([string]$units.owner.id, [string]$request.cavalierCold.ownerId).Replace([string]$units.ownerMount.id, [string]$request.cavalierCold.petId).Replace([string]$units.main.id, [string]$request.cavalierCold.mainId).Replace('a' * 40, [string]$request.commit).Replace('b' * 64, [string]$request.dllSha256)
        $inner = ConvertFrom-Json -InputObject $text; $cold = $game.cavalierIsolatedCold
        foreach ($o in $request,$game) { $o.runId = $run; $o.scenario = 'cavalier-plan' }
        $request.evidenceRoot = 'C:\Dev\KingmakerMountedCombatLab\runtime-evidence\' + $run; Put $request 'cavalierPlan' $inner.request.cavalierPlan
        $cold.isolation.root = 'C:\Dev\KingmakerMountedCombatLab\runtime-staging\persistence-' + $run + '\Saved Games'; $cold.combatFixture = $inner.game.cavalierIsolatedCold.combatFixture
        $owner = @($cold.controlOwners | Where-Object { $_.unit -ceq $request.cavalierCold.ownerId })[0]; $hire = ConvertFrom-Json -InputObject (ConvertTo-Json $owner -Depth 6); $hire.unit = $units.rider.id
        $cold.controlOwners = @($cold.controlOwners) + $hire; $game.managedControlFactCount = 4; $game.managedHotbarSlotCount = 2 * $owner.hotbarSlots
        foreach ($field in 'nativeCastRequestCount','dispatchAcceptedCount','registeredRelationshipShellCount','relationshipProcessBindingCount') { $game.$field = $inner.game.$field }
        function Save($Request, $Game) { [IO.File]::WriteAllText("$temp/runtime-request.json", (ConvertTo-Json $Request -Depth 30)); [IO.File]::WriteAllText("$temp/runtime-game-result.json", (ConvertTo-Json $Game -Depth 40 -Compress)) }
        function Judge { Reason { $null = & (Join-Path $PSScriptRoot 'runtime/Test-RuntimeRequest.ps1') -RequestPath "$temp/runtime-request.json"
            $null = & (Join-Path $PSScriptRoot 'runtime/Test-RuntimeGameResult.ps1') -GameResultPath "$temp/runtime-game-result.json" -RequestPath "$temp/runtime-request.json" -FingerprintPath (Join-Path $root 'planning/ENVIRONMENT-FINGERPRINT.json') -ExpectedProcessId $game.processId -NotBeforeUtc ([DateTimeOffset]::Parse($game.startedAtUtc)) -RequirePass } }
        Save $request $game; $why = Judge
        Check ($null -eq $why) ('SYNTHETIC supreme-l20 inside a genuine envelope passes the launcher''s request and result readers' + $(if ($why) { ' -- ' + $why.Substring(0, [Math]::Min(500, $why.Length)) }))
        $game.nativeCastRequestCount++; Save $request $game; Check ((Judge) -clike '*nativeCastRequestCount*') 'SYNTHETIC refused by the result reader: one native request too many'; $game.nativeCastRequestCount--
        $cold.combatFixture.plan.diceReleased = $false; Save $request $game; Check ((Judge) -clike '*Native plan evidence failed*') 'SYNTHETIC refused by the result reader: the plan reader is wired in'; $cold.combatFixture.plan.diceReleased = $true
        $request.runId = 'cav04-plan-mighty-l11-01'; Save $request $game; Check ($null -ne (Judge)) 'SYNTHETIC refused by the request reader: a plan delivered to another plan''s run'
    } finally { Remove-Item -LiteralPath $temp -Recurse -Force }
} else { Write-Output '    SKIPPED the launcher''s own readers: the genuine receipt cav03-banner-charge-02 is not on this machine' }

# ---- 3. the compiled engine
if (-not $ReadersOnly) {
    $layout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $root '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
    $managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
    $dll = Join-Path $root ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
    if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw ('Built product missing: ' + $dll) }
    $script:resolving = @{}
    [AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
        $short = ($eventArgs.Name -split ',')[0]
        if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
        $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1
        if ($loaded) { return $loaded }
        $script:resolving[$short] = $true
        try { foreach ($dir in @($managed, (Join-Path $managed 'UnityModManager'))) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }; return $null } finally { $script:resolving.Remove($short) } })
    [Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll')) | Out-Null
    $kmc = [Reflection.Assembly]::LoadFile($dll)
    Add-Type -Path (Join-Path $PSScriptRoot 'cavalier\CavalierPlanProbe.cs') -ReferencedAssemblies @(@('Assembly-CSharp.dll','Assembly-CSharp-firstpass.dll','UnityEngine.CoreModule.dll','UnityEngine.dll','UnityEngine.UI.dll','Newtonsoft.Json.dll','UnityModManager/0Harmony12.dll','UnityModManager/0Harmony.dll' |
        ForEach-Object { Join-Path $managed $_ }) + @('System.Runtime.Serialization','System.Core'))
    Check ([CavalierPlanProbe]::Run($kmc) -eq 0) 'the compiled engine''s request checks, step shapes, trace and dice hold on the genuine rules'
}
Write-Output ("  Cavalier native plans: PASS=$($script:pass) FAIL=$($script:fail); offline plans, readers on synthetic runs and compiled engine, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
