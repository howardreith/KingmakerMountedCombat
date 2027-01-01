[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [switch]$UpdateManifest, [switch]$EngineContracts)
# The native plan engine's focused gate (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Offline only; nothing here is native evidence.
#  1. Every reviewed plan: its hash, vocabulary, blueprints, and refusals of malformed plans, manifests and requests.
#  2. The readers on OFFLINE runs of every plan, played by the compiled product and engine on the installed game's genuine rules
#     (scripts/cavalier/CavalierPlanWorld.cs, and CavalierOrderWorld.cs for the orders): a correct run passes; a world with one deliberate defect, and a record altered in one
#     consistent way, are each refused for the named reason.
#  3. The compiled engine's own request checks, step shapes, custody, settlement, trace and dice patch.
# -UpdateManifest rewrites only the hashes of plans already listed (their runs and review stay the author's).
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierPlanProbe.cs
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'
if ($UpdateManifest) {
    $path = Join-Path $plans 'manifest.json'; $old = ConvertFrom-Json -InputObject (Read-KmcPlanText $path)
    $rows = @($old.plans | ForEach-Object { '    {{ "name": "{0}", "sha256": "{1}", "runs": [{2}]{3} }}' -f $_.name, (Get-KmcPlanHash (Read-KmcPlanText (Join-Path $plans ($_.name + '.json')))), ((@($_.runs) | ForEach-Object { '"' + $_ + '"' }) -join ', '), $(if (Get-KmcPlanField $_ 'save') { ', "save": "' + $_.save + '"' }) })
    [IO.File]::WriteAllText($path, "{`n  `"schema`": 1,`n  `"plans`": [`n" + ($rows -join ",`n") + "`n  ]`n}`n", (New-Object Text.UTF8Encoding($false)))
}

# ---- 1. plans, manifest, request and registration
$manifest = Get-KmcCavalierPlanManifest
$files = @(Get-ChildItem -LiteralPath $plans -Filter '*.json' | Where-Object { $_.Name -cne 'manifest.json' } | ForEach-Object { $_.BaseName } | Sort-Object)
Check ($files.Count -gt 0 -and ($files -join ',') -ceq (@($manifest.plans | ForEach-Object { $_.name } | Sort-Object) -join ',')) 'the manifest lists exactly the plans present'
$ids = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Domain/CavalierBlueprintIds.cs'))
# The mod's own companion records (the Horse and the Riding Dog) and suits of barding, named by their GUID.
$own = @([regex]::Matches([IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Integration/HorseCompanionBlueprintService.cs')), 'const string (?:Unit|Feature|Upgrade|RidingDog\w+)Guid = "([0-9a-f]{32})"') | ForEach-Object { $_.Groups[1].Value })
$own += [regex]::Match([IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Domain/MountedRiderProfileCatalog.cs')), 'const string RidingDogBlueprintGuid = "([0-9a-f]{32})"').Groups[1].Value
$own += @([regex]::Matches([IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Domain/BardingBlueprintIds.cs')), 'BardingBlueprintId\("[A-Za-z.0-9]+", "([0-9a-f]{32})"\)') | ForEach-Object { $_.Groups[1].Value })
# And its feats that a plan gives or watches.
foreach ($feat in 'Combat','Shield') { $own += [regex]::Match([IO.File]::ReadAllText((Join-Path $root "src/KingmakerMountedCombat/Integration/HorseCompanionBlueprintService.Mounted${feat}Feat.cs")), "const string Mounted${feat}FeatureGuid = `"([0-9a-f]{32})`"").Groups[1].Value }
$native = 'C:/Dev/KingmakerBuffPlannerLab/native-blueprints-2.1.7b/extracted/Blueprints.txt'
$catalog = if (Test-Path -LiteralPath $native) { [IO.File]::ReadAllText($native) } else { $null }
# The feat lists these plans use, at the levels that offer them (CavalierProgressionTable), and the two of the one Paladin plan. The Fighter's list is not among them.
$offered = '^(1 Tactician\.Selection|2 Order\.Sword\.Honor(Alignment|Save)Selection|(6|12|18) Gendarme\.CombatSelection|8 Order\.BonusMountedFeatSelection|([3579]|1[13579]) 247a4068296e8be42890143f451b4b45)\z'
# The Druid's bond at 1 and the Ranger's at 4, each with the list of companions it opens.
# Every class chooses a feat of its own at the odd levels from the third on; the Fighter has his own list besides, at the first level and at the even ones.
$feat = '|([3579]|1[13579]) 247a4068296e8be42890143f451b4b45)\z'
$druid = '^(1 (3830f3630a33eba49b60f511b4c8f2a8|571f8434d98560c43935e132df65fe76)' + $feat; $ranger = '^(4 (b705c5184a96a84428eeb35ae2517a14|ee63330662126374e8785cc901941ac7)' + $feat
$fighter = '^((1|[2468]|1[02468]|20) 41c8486641f7d6d4283ca9dae4147a9f' + $feat
$paladin = '^(3 247a4068296e8be42890143f451b4b45|6 (6e0f3b7ac1d94f2e8a51c7d0294be163|b14c9d27e6a3480fa97e03d5c18f6a42))\z'
function Get-StrayChoices($Plan) {
    # A level taken without a word about its class is one of the class the character was last made with.
    $now = @{}; $rows = @($Plan.actors.PSObject.Properties | ForEach-Object { [pscustomobject]@{ who = $_.Name; made = $true; holder = $_.Value } })
    $rows += @($Plan.steps | ForEach-Object { [pscustomobject]@{ who = "$(if ($_.PSObject.Properties['actor']) { $_.actor })"; made = $_.PSObject.Properties['do'] -and $_.do -ceq 'retrain'; holder = $_ } })
    foreach ($row in $rows) {
        $holder = $row.holder; $class = $holder.PSObject.Properties['class']; $name = [string]$(if ($null -ne $class) { $class.Value } elseif ($row.made) { 'Cavalier' } else { $now[$row.who] })
        if ($row.made) { $now[$row.who] = $name }
        $held = $holder.PSObject.Properties['choices']; if ($null -eq $held) { continue }
        $lists = switch -CaseSensitive ($name) { 'Paladin' { $paladin } 'Druid' { $druid } 'Ranger' { $ranger } 'Fighter' { $fighter } default { $offered } }
        foreach ($level in $held.Value.PSObject.Properties) { foreach ($choice in $level.Value.PSObject.Properties) { if (($level.Name + ' ' + $choice.Name) -cnotmatch $lists) { $level.Name + ' ' + $choice.Name } } }
    }
}
$old = '{"actors":{"second":{"choices":{"6":{"41c8486641f7d6d4283ca9dae4147a9f":"ac57069b6bf8c904086171683992a92a"},"7":{"Gendarme.CombatSelection":"x"}}}},"steps":[]}' | ConvertFrom-Json
Check ((@(Get-StrayChoices $old) -join ';') -ceq '6 41c8486641f7d6d4283ca9dae4147a9f;7 Gendarme.CombatSelection') 'a choice from a list the level does not offer is found'
$made = '{"actors":{"rider":{"level":1}},"steps":[{"do":"retrain","actor":"rider","class":"Fighter"},{"do":"levelUp","actor":"rider","choices":{"2":{"41c8486641f7d6d4283ca9dae4147a9f":"x"},"3":{"41c8486641f7d6d4283ca9dae4147a9f":"x"}}},{"do":"retrain","actor":"rider"},{"do":"levelUp","actor":"rider","choices":{"2":{"41c8486641f7d6d4283ca9dae4147a9f":"x"}}}]}' | ConvertFrom-Json
Check ((@(Get-StrayChoices $made) -join ';') -ceq '3 41c8486641f7d6d4283ca9dae4147a9f;2 41c8486641f7d6d4283ca9dae4147a9f') 'a Fighter''s own list is his, and no longer the character''s once a Cavalier again'
foreach ($row in $manifest.plans) {
    $run = [string]$row.runs[0]; $selection = $null
    Check ($null -eq (Reason { Get-KmcCavalierPlanSelection $run })) "$($row.name): the reviewed hash, the vocabulary and the assertions hold"
    $selection = Get-KmcCavalierPlanSelection $run; $plan = ConvertFrom-Json -InputObject $selection.text
    $keys = @([regex]::Matches($selection.text, '"(?:blueprint|item|ability|fact|remove|archetype)": "([^"]+)"') | ForEach-Object { $_.Groups[1].Value }) + @($plan.targets.PSObject.Properties | ForEach-Object { if ($_.Value.PSObject.Properties['facts']) { $_.Value.facts } })
    $unknown = @($keys | Select-Object -Unique | Where-Object { if ($_ -cmatch '^[0-9a-f]{32}$') { $null -ne $catalog -and $own -cnotcontains $_ -and -not $catalog.Contains("`t$_`t") } else { -not $ids.Contains('CavalierBlueprintId("' + $_ + '"') } })
    Check ($unknown.Count -eq 0) ("$($row.name): every blueprint is a KMC identity or a native GUID of 2.1.7b" + $(if ($null -eq $catalog) { ' (native catalog not present: KMC identities only)' }))
    $request = [pscustomobject]@{ runId = $run; scenario = 'cavalier-plan'; cavalierPlan = (ConvertFrom-Json -InputObject (ConvertTo-Json $selection)) }
    Check ($null -eq (Reason { Assert-KmcCavalierPlanRequest $request }) -and (Get-KmcCavalierPlannedScenario $run) -ceq 'cavalier-plan') "$($row.name): its request is admitted and its run is planned"
    $stray = @(Get-StrayChoices $plan); Check ($stray.Count -eq 0) ("$($row.name): every declared choice names a list its level offers" + $(if ($stray.Count) { ': ' + ($stray -join '; ') }))
    # A frozen candidate needs fresh IDs even when its plans keep the earlier texts.
    $prefix = 'cav08-plan-' + $row.name + '-'
    $declared = @($row.runs | Where-Object { $_.StartsWith($prefix) })
    # Additional ids belong to separately reviewed experiments. The launch budget still
    # permits at most two attempts for a selection in any one batch.
    $expectedIds = switch -CaseSensitive ($row.name) {
        'mark-save' { '01','02','03','04' }
        'partner-cover' { '01','02','03','04' }
        'marks-l12' { '01','02','03','04','05','06','07','08','09','10','11','12','13','14' }
        'charge-tb' { '01','02','03','04','05','06','07','08','09','10','11' }
        'shroud-l15' { '01','02','03','04','05','06','07','08','09' }
        { $_ -cin 'flame-l5','step-tb' } { '01','02','03','04','05','06','07','08' }
        'lion-share' { '01','02','03','04','05','06','07' }
        'lion-keep' { '01','03','04','05','06','07','08','09','10','11' }
        'own-save' { '01','02','03','04','05','10','11','12','13','14','15','16','17' }
        { $_ -cin 'lion-edge','cockatrice-immune','flame-barrier' } { '01','02','03','04' }
        { $_ -cin 'supreme-l20','paw-base','glory-pair' } { '01','02','03' }
        { $_ -cin 'cockatrice-l8','paw-l15','orders-gendarme','flame-pair' } { '01','02','03','04','05','06' }
        { $_ -cin 'bond-after','flame-turns','gendarme-l20','paw-reaction','mighty-l11','lion-call','lion-shield','cockatrice-l15','paw-turns','flame-l15','flame-blaze' } { '01','02','03','04' }
        'capstone-defense' { '01','02','03','04' }
        'crowded-tb' { '03','04' }
        'crowded-rt' { '01','02','03','04' }
        'capstone-gpackets' { '01','02','03','04' }
        'sword-l20' { '01','02','03','04','05','06' }
        'flame-kills' { '01','02','03','04','05' }
        'cotw-charge' { '01','02','03','04' }
        'charge-joint' { '01','02','03','04','05','06' }
        'retrain-l1' { '01','02','03','04' }
        'charge-hold' { '01','02','03','04' }
        'charge-use' { '01','02','03','04' }
        'lion-liege' { '01','02','03','04' }
        'liege-mounted' { '01','02','03','04' }
        'liege-turns' { '01','02','03','04' }
        { $_ -cin 'horse-point','horse-grows','horse-held','horse-rear','horse-rear-large','horse-fades','horse-fades-tb' } { '01','02','03','04' }
        'mounted-archery' { '01','02','03','04' }
        { $_ -cin 'bearboar-bear-huge','bearboar-boar-stacked','bearboar-smilodon-huge','bearboar-leopard-stacked','bearboar-leopard-bodies','turnwalk-horse','mammoth-grows','mammoth-held','mammoth-fades','mammoth-rear-large','bearboar-bear-saveboth','chosen-dogs' } { @(); break }   # only with the machine's own mods (cav07)
        { $_ -cmatch '^(barding|bearboar|chosen|dwarf|left|pounce|taken|turnwalk)-|^(saddle-legs|small-saddles|small-enlarged|mount-refusals|medium-legs|world-use|restart-tb)$' } { '01','02','03','04' }
        default { '01','02' }
    }
    Check (($declared -join ',') -ceq (@($expectedIds | Where-Object { $_ } | ForEach-Object { $prefix + $_ }) -join ',')) "$($row.name): exact declared candidate and diagnostic ids"
    foreach ($id in $declared) {
        $again = [pscustomobject]@{ runId = $id; scenario = 'cavalier-plan'; cavalierPlan = $request.cavalierPlan }
        Check ($null -eq (Reason { Assert-KmcCavalierPlanRequest $again }) -and (Get-KmcCavalierPlannedScenario $id) -ceq 'cavalier-plan') "$id uses the same reviewed plan"
    }
    foreach ($unused in @('02','03','04','05','06','08','10','12','18' | Where-Object { $_ -cnotin $expectedIds })) {
        Check ($null -ne (Reason { Get-KmcCavalierPlanSelection ($prefix + $unused) })) "$($row.name): no undeclared attempt $unused"
    }
    foreach ($field in 'text','manifest','sha256','manifestSha256','name') {
        $bad = ConvertFrom-Json -InputObject (ConvertTo-Json $request -Depth 5); $bad.cavalierPlan.$field = [string]$bad.cavalierPlan.$field + ' '
        Check ($null -ne (Reason { Assert-KmcCavalierPlanRequest $bad })) "$($row.name): a request with an altered $field is refused"
    }
}
# With Call of the Wild the lasting upgrade leaves the Dog and the Monitor Lizard Medium (read from its code; the Dog seen in run 52041817370): no plan that seats
# a rider by it may claim the machine's own mods. What stays judges the live sizes alone, or seats Small riders on the animal as it is.
Check ((@($manifest.runs.Keys | Where-Object { $_ -cmatch '^cav07-plan-(bearboar-(dog|monitorlizard).*)-0\d$' } | ForEach-Object { $_ -creplace '^cav07-plan-|-0\d$', '' } | Sort-Object -Unique) -join ',') -ceq 'bearboar-dog-sizes,bearboar-monitorlizard-rigs,bearboar-monitorlizard-sizes') 'only the plans that hold with Call of the Wild''s sizes claim it for the Dog and the Monitor Lizard'
# The launcher and the product bind every declared run to the same one foundation.
$protocol = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeRequest', $true); $picks = $protocol.GetMethod('Foundation', [Reflection.BindingFlags]'Static,NonPublic'); $apart = @(); $minimal = 0
foreach ($id in @($manifest.runs.Keys)) {
    $bound = 0
    foreach ($pair in @('cav08-minimal-horse-02','4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a'), @('cav02-foundation-horse-01','eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba')) {
        $source = [Activator]::CreateInstance($kmc.GetType('KingmakerMountedCombat.Diagnostics.CavalierColdSource', $true)); $source.ProducerRunId = $pair[0]
        $source.Manual = [Activator]::CreateInstance($kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeSaveDescriptor', $true)); $source.Manual.Sha256 = $pair[1]
        $launch = [bool](Test-KmcPlanFoundation $id $pair[0] $pair[1]); if ($launch -ne [bool]$picks.Invoke($null, @([string]$id, $source))) { $apart += $id }
        $bound += [int]$launch; if ($launch -and $pair[0] -ceq 'cav08-minimal-horse-02') { $minimal++ }
    }
    if ($bound -ne 1) { $apart += $id }
}
Check ($apart.Count -eq 0 -and $minimal -gt 136) ("the launcher and the product bind each of the $($manifest.runs.Count) declared runs to the same foundation, $minimal of them to the minimal one" + $(if ($apart.Count) { ': not ' + (@($apart | Select-Object -Unique -First 4) -join ', ') }))
Check ($null -ne (Reason { Get-KmcCavalierPlanSelection 'cav04-plan-unlisted-l1-01' }) -and (Get-KmcCavalierPlannedScenario 'cav04-plan-unlisted-l1-01') -ceq '') 'an unlisted run has no plan and no scenario'

# In its own process: beside the product loaded here, it cannot compile the one file it tests.
Check ($null -eq (Reason { & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-PlanStepUnits.ps1'); if ($LASTEXITCODE -ne 0) { throw 'failed' } })) 'every step of every plan says whom it is about, a seat''s picture label included'
# The engine and this validator share one vocabulary.
$steps = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs'))
$engine = @([regex]::Matches($steps.Substring($steps.IndexOf('PlanShapes ='), $steps.IndexOf('};', $steps.IndexOf('PlanShapes =')) - $steps.IndexOf('PlanShapes =')), '\{ "([a-zA-Z]+)", "([^"]*)" \}') | ForEach-Object { $_.Groups[1].Value + ':' + (@($_.Groups[2].Value.Split(' ') | Sort-Object) -join ',') } | Sort-Object)
$reader = @($script:KmcPlanShapes.Keys | ForEach-Object { $_ + ':' + (@(@($script:KmcPlanShapes[$_][0]) + @($script:KmcPlanShapes[$_][1]) | Sort-Object) -join ',') } | Sort-Object)
Check ($engine.Count -eq 35 -and ($engine -join ';') -ceq ($reader -join ';')) 'the engine and the validator accept exactly the same steps and properties'
$trace = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/CavalierPlanTrace.cs'))
Check (($steps + $trace) -cnotmatch 'StrikeId|GetHashCode' -and [regex]::Matches($steps, 'CavalierPlanTrace\.Id\(').Count -eq 17 -and
    $steps.Contains('["order"] = CavalierPlanTrace.Id(command), ["frame"] = firstGate.Frame, ["release"] = firstGate.Release') -and
    $steps.Contains('CrowdedMoveEnd.Capture(CavalierPlanTrace.Id(lastCarrier)') -and
    $steps.Contains('["order"] = CavalierPlanTrace.Id(command), ["move"] = CavalierPlanTrace.Id(move)') -and
    $steps.Contains('? null : (int?)CavalierPlanTrace.Id(pair.LastChargeMountCommand)') -and $steps.Contains('carried = new JObject { ["command"] = CavalierPlanTrace.Id(own)') -and
    $steps.Contains('["slot"] = CavalierPlanTrace.Id(slot)')) 'every identity including crowded order, carrier, the mount''s strike and Move slot comes from the trace''s own numbers'
$kinds = @([regex]::Matches($trace, '(?:Record|Begin|BuffRow|CommandRow|Add)\("([a-z+-]+)"') | ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -cnotin @('start','act','end') } | Select-Object -Unique | Sort-Object)
Check (($kinds -join ',') -ceq (@($script:KmcPlanEventKinds | Sort-Object) -join ',')) 'the reader knows exactly the event kinds the trace writes'

# Malformed plans.
# Select the actual mutation fixture, independent of manifest order.
$mutationPlan = @($manifest.plans | Where-Object { $_.name -ceq 'mighty-l11' })
if ($mutationPlan.Count -ne 1) { throw 'Missing unique mighty-l11 mutation fixture' }
$good = (Get-KmcCavalierPlanSelection ([string]$mutationPlan[0].runs[0])).text
function Broken([scriptblock]$Edit, [string]$Name) { $plan = ConvertFrom-Json -InputObject $good; $null = & $Edit $plan; Check ($null -ne (Reason { Assert-KmcCavalierPlanDocument $plan })) "refused: $Name" }
function Put($Object, [string]$Name, $Value) { $Object | Add-Member -NotePropertyName $Name -NotePropertyValue $Value -Force }
Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject $good) })) 'the unedited plan is accepted'
# What the mount does after a mounted charge is declared for each such charge that is delivered, and for no other.
# Two sizes in one frame, and a refused click on a named animal.
foreach ($case in @('bearboar-bear-reduced','reduce','a second change of a stranger',{ param($s) $s.with.unit = 'second' }), @('bearboar-bear-reduced','reduce','a second change of the same unit',{ param($s) $s.with.unit = 'rider' }),
    @('bearboar-bear-reduced','reduce','a second change that is no fact',{ param($s) $s.with = [pscustomobject]@{ unit = 'riderMount'; hp = 1 } }), @('bearboar-bear-reduced','reduce','two second changes',{ param($s) $s.with | Add-Member fact 'b0793973c61a19744a8630468e8f4174' }),
    @('bearboar-bear-reduced','reduce','a second change beside an unseating',{ param($s) $s | Add-Member unseats $true }), @('bearboar-bear-reduced','companion','a second change on foot',{ param($s) $s | Add-Member with ([pscustomobject]@{ unit = 'riderMount'; remove = '3fca5d38053677044a7ffd9a872d3a0a' }) }),
    @('mount-refusals','strange','another''s animal to mount',{ param($s) $s.PSObject.Properties.Remove('refuse') }), @('mount-refusals','strange','a rider for a mount',{ param($s) $s.target = 'second' }),
    @('mount-refusals','strange','another''s animal called seatless',{ param($s) $s | Add-Member seatless $true }), @('mount-refusals','own','a seatless animal to mount',{ param($s) $s | Add-Member seatless $true }),
    @('mount-refusals','seatless','seatless said to be false',{ param($s) $s.seatless = $false }), @('mount-refusals','seatless','seatless as a word',{ param($s) $s.seatless = 'yes' }),
    @('mount-refusals','seatless','a traced order called seatless',{ param($s) $s | Add-Member traced $true }), @('mount-refusals','strange','a traced order to another''s animal',{ param($s) $s.PSObject.Properties.Remove('refuse'); $s | Add-Member traced $true }), @('mount-refusals','own','a traced seatless mount',{ param($s) $s | Add-Member traced $true; $s | Add-Member seatless $true })) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot "runtime/cavalier-plans/$($case[0]).json"))); $step = @($plan.steps | Where-Object { $_.id -ceq $case[1] })[0]
    Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument $plan })) "$($case[0]) is accepted as written"; $null = & $case[3] $step
    Check ([string](Reason { Assert-KmcCavalierPlanDocument $plan }) -clike "*$($case[1])*") "refused: $($case[2])"
}
foreach ($case in @('charge-tb','charge-low','a mounted charge that says nothing of the mount',{ param($s) $s.PSObject.Properties.Remove('follow') }),
    @('charge-tb','charge-low','an unknown reason for no attack of the mount',{ param($s) $s.follow = 'a newer order' }),
    @('gendarme-l20','charge-spearhit','a die for an attack the mount may not make',{ param($s) $s.dice = @($s.dice) + [pscustomobject]@{ unit = 'riderMount'; roll = 'attack'; die = '1d20'; values = @(1) } }),
    @('flame-blaze','charge-foot','an attack of the mount after a charge on foot',{ param($s) $s | Add-Member -NotePropertyName follow -NotePropertyValue 'attack' }),
    @('flame-pair','wall-plain','an attack of the mount after a refused charge',{ param($s) $s | Add-Member -NotePropertyName follow -NotePropertyValue 'attack' })) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot "runtime/cavalier-plans/$($case[0]).json"))); $step = @($plan.steps | Where-Object { $_.id -ceq $case[1] })[0]
    Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument $plan })) "$($case[0]) is accepted as written"; $null = & $case[3] $step; $why = Reason { Assert-KmcCavalierPlanDocument $plan }
    Check ($why -clike "*step $($case[1]) (charge) *mount*") "refused: $($case[2]) ($why)"
}
# An enemy's attack that throws the ridden animal down ends the pair; it must be aimed at a ridden animal, by nobody of the party.
foreach ($case in @(@('the rider himself as its target',{ param($s) $s.target = 'rider' }), @('the animal''s own rider as its attacker',{ param($s) $s.actor = 'rider' }))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/cavalier-plans/bearboar-bear-prone.json'))); $step = @($plan.steps | Where-Object { $_.id -ceq 'trip' })[0]
    Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument $plan })) 'bearboar-bear-prone is accepted as written'; $null = & $case[1] $step
    Check ($null -ne (Reason { Assert-KmcCavalierPlanDocument $plan })) "refused: a fall with $($case[0])"
}
foreach ($case in @('an empty name',''), @('a name with a blank at its end','Rex '), @('a name longer than the game''s field',('x' * 25))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/cavalier-plans/bearboar-dog-savenamed.json'))); $step = @($plan.steps | Where-Object { $_.do -ceq 'rename' })[0]
    Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument $plan })) 'bearboar-dog-savenamed is accepted as written'; $step.name = $case[1]
    Check ((Reason { Assert-KmcCavalierPlanDocument $plan }) -clike '*gives no plain name*') "refused: $($case[0])"
}
# Whose animal it is may be asked of an animal on foot alone, and only among units the plan has.
foreach ($case in @(@('an owner the plan does not have',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'strange' })[0].owners = @('second') }), @('a hostile whose owner withdraws its word',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'strange' })[0].owners = @('nobody') }),
    @('an animal that owns itself',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'own' })[0].owners = @('riderMount') }), @('the owner of a ridden animal',{ param($p) $own = @($p.steps | Where-Object { $_.id -ceq 'own' })[0]; $p.steps = @($p.steps | Where-Object { $_.id -cne 'own' } | ForEach-Object { $_; if ($_.id -ceq 'mount') { $own } }) }))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/cavalier-plans/bearboar-smilodon-owner.json')))
    Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument $plan })) 'bearboar-smilodon-owner is accepted as written'; $null = & $case[1] $plan
    Check ((Reason { Assert-KmcCavalierPlanDocument $plan }) -clike '*names no owners of an animal on foot*') "refused: $($case[0])"
}
# The Cavalier's animals: each by its exact name and no other, and a companion of another class continued only as the first level of Cavalier.
foreach ($name in 'chosen-smilodon','chosen-paw','chosen-dogs','chosen-continue','chosen-turns','chosen-window') { Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot "runtime/cavalier-plans/$name.json")))) })) "$name is accepted as written" }
foreach ($case in @(@('chosen-smilodon','an unknown animal','*no known order*',{ param($p) $p.actors.rider.mount = 'Centipede' }), @('chosen-smilodon','an animal in other letters','*no known order*',{ param($p) $p.actors.rider.mount = 'smilodon' }),
    @('bearboar-bear-arms','an animal for a Fighter','*has no use for mount*',{ param($p) @($p.steps | Where-Object { $_.do -ceq 'retrain' -and $_.class -ceq 'Fighter' })[0] | Add-Member -NotePropertyName mount -NotePropertyValue 'Pony' }),
    @('chosen-smilodon','an animal as a list','*no known order*',{ param($p) $p.actors.rider.mount = @('Smilodon') }), @('chosen-smilodon','an unknown animal among the tries','*no known order*',{ param($p) $p.actors.rider.tries[0].mount = 'Continue' }),
    @('chosen-window','a window for a Cavalier','*needs a Fighter on foot*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'fighter' }) }), @('chosen-window','a window with an unknown order','*needs a Fighter on foot*',{ param($p) @($p.steps | Where-Object { $_.do -ceq 'window' })[0].order = 'Paw' }),
    @('chosen-smilodon','no try at all','*tries nothing*',{ param($p) $p.actors.rider.tries = @() }), @('chosen-paw','a human Paw','*without its halfling*',{ param($p) $p.actors.rider.race = 'human' }),
    @('chosen-smilodon','a refused mount of a rider who rides','*refused to a rider on foot*',{ param($p) $p.steps = @($p.steps | ForEach-Object { $_; if ($_.id -ceq 'mount') { [pscustomobject]@{ id = 'mount-more'; do = 'mount'; actor = 'rider'; refuse = $true } } }) }),
    @('chosen-continue','a new animal beside another class''s','*continues no companion*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'level' })[0].mount = 'Wolf' }), @('chosen-continue','two levels at once','*continues no companion*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'level' })[0].to = 6 }),
    @('chosen-continue','a first level of Cavalier for a Cavalier','*continues no companion*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'take' }) }), @('chosen-smilodon','an order at a later level','*at a later level*',{ param($p) $p.steps | Where-Object { $_.id -ceq 'level' } | ForEach-Object { $_ | Add-Member order 'Lion' } }))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot "runtime/cavalier-plans/$($case[0]).json"))); $null = & $case[3] $plan
    $why = Reason { Assert-KmcCavalierPlanDocument $plan }; Check ($null -ne $why -and $why -clike $case[2]) "refused: $($case[1])$(if ($why -cnotlike $case[2]) { ' - said: ' + $why })"
}
Broken { param($p) $p.cases = @() } 'a plan with zero cases'
Broken { param($p) $p.steps = @() } 'a plan with no steps'
Broken { param($p) Put $p 'grant' 1 } 'an unknown plan property'
Broken { param($p) $p.steps[1].do = 'grant' } 'a step outside the vocabulary'
Broken { param($p) Put $p.steps[1] 'free' $true } 'an unknown step property'
Broken { param($p) $p.steps[1].id = $p.steps[0].id } 'a repeated step ID'
Broken { param($p) $p.steps[2].actor = 'second' } 'an actor the plan does not have'
Broken { param($p) $p.actors.rider.level = 21 } 'level 21'
Broken { param($p) $p.actors.rider.order = 'Paw' } 'a human Paw'
Broken { param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'arena' }) } 'a lane without an arena'
Broken { param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'remove' }) } 'a third living hostile'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'charge' })[0].dice[0].values = @(21) } 'a d20 of 21'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'charge' })[0].dice[0].die = 20 } 'a die without its number of dice'
Broken { param($p) $d = @($p.steps | Where-Object { $_.do -ceq 'charge' })[0].dice[0]; $d.die = '3d6'; $d.values = @(2) } 'three dice that show 2'
Broken { param($p) $p.steps = @($p.steps | Select-Object -Skip 1) } 'a plan that leaves the combat mode to the installation'
Broken { param($p) Put $p.targets.plain.fit 'HP' 3 } 'a fit of something else'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'charge' })[0].dice[0].unit = 'nobody' } 'dice of an unknown unit'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'levelUp' })[0].to = 10 } 'a level-up that does not raise the level'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'toggle' })[0].on = 'yes' } 'a toggle state that is not a boolean'
Broken { param($p) @($p.steps | Where-Object { $_.do -ceq 'toggle' })[0].ability = 'trip toggle' } 'a blueprint that is neither a key nor a GUID'

$kept = $good; $good = (Get-KmcCavalierPlanSelection 'cav05-plan-cockatrice-l8-01').text
function Of($Plan, [string]$Id) { return @($Plan.steps | Where-Object { $_.id -ceq $Id })[0] }
Broken { param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'stop' }) } 'an order held to the end of the plan'
Broken { param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'running' }) } 'a stop without a held order'
Broken { param($p) Put (Of $p 'crit-running') 'hold' $true } 'an order held by a unit on foot'
Broken { param($p) (Of $p 'crit-running').actor = 'rider' } 'another order for the pair whose order is held'
Broken { param($p) (Of $p 'crit-both').also = 'rider' } 'an order in company for a mounted rider'
Broken { param($p) (Of $p 'answer-first').since = 'crit-both' } 'a count from a later step'
Broken { param($p) (Of $p 'settle-first').PSObject.Properties.Remove('count') } 'a wait for no number of seconds'
$good = (Get-KmcCavalierPlanSelection 'cav05-plan-lion-call-01').text
Broken { param($p) $s = Of $p 'spawn-other'; $s.min = 1.8; $s.max = 3.0 } 'a hostile nearer to the rider than the fixture allows'
Broken { param($p) (Of $p 'spawn-other').max = 21 } 'a hostile farther than the fixture allows'
Broken { param($p) (Of $p 'spawn-other').of = 'main' } 'a hostile measured from somebody else than the rider who meets it'
Broken { param($p) (Of $p 'spawn-turns').lane = 2 } 'a hostile at the rider''s feet'
Broken { param($p) (Of $p 'spawn-turns').lane = 12 } 'a lane distance beyond the checked arena'
Broken { param($p) $s = Of $p 'near-main'; $s.min = 1.8; $s.max = 2.0 } 'a band narrower than the grid'
$near = $good.Replace('"of": "rider", "min": 3.2, "max": 4.8', '"of": "rider", "min": 1.8, "max": 3.0')
Check ($near -cne $good -and (Reason { [CavalierChassisProbe]::PlayOrderPlan($kmc, $near, '') }) -clike '*spawn-other: the hostile*outside the bounded rider-relative range*') 'OFFLINE the world refuses the same spawn by the fixture''s own rule'
$good = $kept

# Malformed manifests, in a private copy.
$copy = Join-Path ([IO.Path]::GetTempPath()) ('kmc-plan-' + [Guid]::NewGuid().ToString('N'))
Copy-Item -LiteralPath $plans -Destination $copy -Recurse
try {
    $run = [string]$mutationPlan[0].runs[0]; $name = [string]$mutationPlan[0].name; $mf = Join-Path $copy 'manifest.json'; $pf = Join-Path $copy ($name + '.json'); $text = [IO.File]::ReadAllText($mf); $body = [IO.File]::ReadAllText($pf)
    [IO.File]::WriteAllText($pf, (Read-KmcPlanText $pf).Replace("`n", "`r`n")); Check ($null -eq (Reason { Get-KmcCavalierPlanSelection $run $copy })) 'a checkout with CRLF line endings keeps the reviewed hash'
    [IO.File]::WriteAllText($pf, $body.Replace('"values": [17]', '"values": [16]')); Check ((Reason { Get-KmcCavalierPlanSelection $run $copy }) -clike '*reviewed hash*') 'an altered plan is refused'
    [IO.File]::WriteAllText($pf, $body); Remove-Item -LiteralPath (Join-Path $copy ($name + '.assert.ps1')); Check ((Reason { Get-KmcCavalierPlanSelection $run $copy }) -clike '*no assertions*') 'a plan without assertions is refused'
    [IO.File]::WriteAllText($mf, $text.Replace($run, 'cav04-plan-other-01')); Check ($null -ne (Reason { Get-KmcCavalierPlanManifest $copy })) 'a run that does not name its plan is refused'
    [IO.File]::WriteAllText($mf, $text.Replace([string]$mutationPlan[0].runs[1], $run)); Check ($null -ne (Reason { Get-KmcCavalierPlanManifest $copy })) 'a run listed twice is refused'
} finally { Remove-Item -LiteralPath $copy -Recurse -Force }

# Every launcher and reader list that names the party save run names the plan beside it, and the plan never writes a save.
foreach ($rel in 'Invoke-KingmakerRuntimeScenario.ps1','RuntimeHarness.Common.ps1','CavalierDisplay.ps1','PersistenceProfileProtection.ps1','Recover-KmcPersistenceProfile.ps1','Test-RuntimeGameResult.ps1','Test-RuntimeRequest.ps1','Test-RuntimeResult.ps1') {
    $source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "runtime/$rel"))
    $lists = [regex]::Matches($source, "'cavalier-banner-(?:charge|aura)','cavalier-party-save'(,'cavalier-plan')?")
    Check ($lists.Count -gt 0 -and @($lists | Where-Object { -not $_.Groups[1].Success }).Count -eq 0) "$rel names the plan scenario in each of its $($lists.Count) combat list(s)"
    Check (-not $source.Contains("'cavalier-strike-save','cavalier-party-save','cavalier-plan'")) "$rel gives the plan no save"
}

# The launch itself: the request the game is pinned to still carries the tracked plan, whatever replaced the file since its validation.
$temp = Join-Path ([IO.Path]::GetTempPath()) ('kmc-plan-' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($temp)
try {
    $run = [string]$mutationPlan[0].runs[0]; $file = Join-Path $temp 'runtime-request.json'
    function Launch($Plan) {
        [IO.File]::WriteAllText($file, (ConvertTo-Json ([ordered]@{ runId = $run; scenario = 'cavalier-plan'; cavalierPlan = $Plan }) -Depth 6))
        $started = @{ count = 0 }
        $why = Reason { & {
            function Assert-KmcRecoveryLeafNoLinks { }; function New-KmcCavalierDisplayPreflight { return [ordered]@{ planHash = 'p' } }; function Write-KmcJsonCreateNewDurable { param($Path, $Value) [IO.File]::WriteAllText($Path, 'x') }
            Invoke-KmcCavalierDisplayStart ([ordered]@{ planHash = 'p' }) $null $null 's' $file (Get-KmcSha256 $file) { $started.count++ } } }
        Remove-Item -LiteralPath (Join-Path $temp 'cavalier-display-start.json') -ErrorAction SilentlyContinue
        return [pscustomobject]@{ why = $why; started = $started.count }
    }
    $ok = Launch (Get-KmcCavalierPlanSelection $run); Check ($null -eq $ok.why -and $ok.started -eq 1) ('the reviewed plan of the run is launched' + $(if ($ok.why) { ' -- ' + $ok.why }))
    # A different plan with its own correct hashes and a manifest that lists it for this run: everything the game itself can check.
    $other = Get-KmcCavalierPlanSelection $run; $before = $other.sha256; $other.text = $other.text.Replace('"values": [17]', '"values": [16]'); $other.sha256 = Get-KmcPlanHash $other.text
    $other.manifest = $other.manifest.Replace($before, $other.sha256); $other.manifestSha256 = Get-KmcPlanHash $other.manifest
    $no = Launch $other; Check ($other.sha256 -cne $before -and $no.started -eq 0 -and $no.why -clike '*is not the reviewed one*') 'a consistent replacement of the request after its validation is refused before the game starts'
} finally { Remove-Item -LiteralPath $temp -Recurse -Force }
$launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1')).Replace("`r", '')
Check ($launcher -match 'Write-KmcJsonAtomic \$requestPath \$request\n[^\n]*\n\s*\$validatedRequestHash=Get-KmcSha256 \$requestPath\n\s*& \(Join-Path \$repoRoot ''scripts\\runtime\\Test-RuntimeRequest\.ps1''\)' -and
    $launcher -match '\$requestHash=Get-KmcSha256 \$requestPath\n\s*if\(\$requestHash-cne\$validatedRequestHash\)\{throw') 'the launcher pins exactly the request bytes its reader validated'
$host1 = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlan.cs')).Replace("`r", '')
. (Join-Path $PSScriptRoot 'cavalier/CavalierLionCustodyCases.ps1')
$saveStep = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.BearBoarSave.cs')).Replace("`r", '')
# The custody of every plan sequence is checked in CavalierLionCustodyCases.ps1; this is the Bear and Boar plans' one write.
Check ([regex]::Matches($saveStep, 'planSaving = (true|false);').Count -eq 2 -and $saveStep -match 'planSaving = true;\n\s*WriteCavalierCheckpoint\([^\n]*\n\s*yield return PlanWait\(\(\) => PlanSaveEnded\(game, graph\), 60, "the native save"\);\n\s*planSaving = false;\n\s*PlanLive\(\);' -and
    [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierOwn.cs')).Replace("`r", '') -match 'private bool PlanWriting\(\)\n\s*\{\n\s*if \(!planSaving\) return false;\n\s*if \(!coldIsolation\.RuntimeAuthorityHeld \|\| [^\n]*\) throw ') 'a Bear and Boar plan''s one write waits under its own bound authority, and the whole admission is asked again after it'
Check ($host1 -match 'yield return PlanStep\(game, graph, step, result\);\n[^\n]*\n[^\n]*\n\s*if \(planTrace\.Unused != 0\) throw') 'a declared value a step did not use ends the run at that step'

# ---- 2. the readers on offline runs
# The focused engine check still runs the reviewed manifest, malformed requests, genuine
# envelope controls and the compiled probe. The default also runs all class feature worlds.
if ($EngineContracts) { $supreme = New-KmcPlanSample $kmc 'cav04-plan-supreme-l20-01' } else {
$mighty = New-KmcPlanSample $kmc 'cav04-plan-mighty-l11-01'; $supreme = New-KmcPlanSample $kmc 'cav04-plan-supreme-l20-01'; $gendarme = New-KmcPlanSample $kmc 'cav04-plan-gendarme-l20-01'
function Read-Sample([string]$Json, [scriptblock]$Edit) {
    $o = ConvertFrom-Json -InputObject $Json; $p = $o.game.cavalierIsolatedCold.combatFixture.plan
    if ($Edit) { $null = & $Edit $p $o.game.cavalierIsolatedCold.combatFixture $o }
    return Reason { Assert-KmcCavalierPlanEvidence $o.request $o.game.cavalierIsolatedCold -Game $o.game; Assert-KmcPlanFinalControls $o.game $o.request }
}
function Accept([string]$Json, [string]$Name) { $why = Read-Sample $Json $null; $reports = @((ConvertFrom-Json -InputObject $Json).reports); Check ($null -eq $why -and $reports.Count -eq 0) ("OFFLINE ${Name}: the product, the trace and the reader agree on a correct run" + $(if ($why) { ' -- ' + $why.Substring(0, [Math]::Min(700, $why.Length)) } elseif ($reports.Count) { ' -- ' + $reports[0] })) }
function Refused([string]$Got, [string]$Why, [string]$Name) { Check ($Got -and $Got -clike "*$Why*") ("OFFLINE refused ($Why): $Name" + $(if (-not $Got) { ' -- ACCEPTED' } elseif ($Got -cnotlike "*$Why*") { ' -- ' + $Got.Substring(0, [Math]::Min(400, $Got.Length)) })) }
function Refuse([string]$Json, [string]$Why, [string]$Name, [scriptblock]$Edit) { Refused (Read-Sample $Json $Edit) $Why $Name }
# A run of the whole chain with one defect in the world itself.
function Defect([string]$Plan, [string]$Fault, [string]$Why, [string]$Name) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav04-plan-$Plan-01" $Fault) $null) $Why "a world where $Name" }
function At($Plan, [string]$Step, [string]$Kind) { return @($Plan.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind })[0] }
function Row($Plan, [string]$Step) { return @($Plan.steps | Where-Object { $_.id -ceq $Step })[0] }
# Adds damage to one chunk of a step's strike and everything that follows from it: the calculation, the delivery and the target's hit points.
function Grow($Plan, [string]$Step, [scriptblock]$Which, [int]$By) {
    $c = @((At $Plan $Step 'calc').chunks | Where-Object $Which)[0]; $c.before += $By; $c.after += $By; $d = At $Plan $Step 'deal'
    foreach ($f in 'withoutReduction','beforeDifficulty','damage') { $d.$f += $By }; $d.hp -= $By; @((Row $Plan $Step).after | Where-Object { $_.unit -ceq $d.to })[0].hp -= $By; return $c
}
Accept $mighty 'mighty-l11'; Accept $supreme 'supreme-l20'; Accept $gendarme 'gendarme-l20'
Refuse $mighty 'steps:' 'a missing step' { param($p) $p.steps = @($p.steps | Select-Object -SkipLast 1) }
Refuse $mighty 'lacks exact restoration of withdrawnExact' 'missing level-up publication' { param($p) ($p.steps | Where-Object do -CEQ 'levelUp').result.PSObject.Properties.Remove('publication') }
Refuse $mighty 'lacks exact restoration of withdrawnExact' 'a changed class list after the level-up' { param($p) ($p.steps | Where-Object do -CEQ 'levelUp').result.publication.withdrawnExact = $false }
Refuse $mighty 'lacks exact restoration of autoLevelRestored' 'auto-level not restored' { param($p) ($p.steps | Where-Object do -CEQ 'levelUp').result.publication.autoLevelRestored = $false }
Refuse $mighty 'lacks exact restoration of autoLevelRestored' 'a quoted auto-level verdict' { param($p) ($p.steps | Where-Object do -CEQ 'levelUp').result.publication.autoLevelRestored = 'true' }
Refuse $mighty 'steps:' 'two steps exchanged' { param($p) $x = $p.steps[0]; $p.steps[0] = $p.steps[1]; $p.steps[1] = $x }
Refuse $mighty 'steps:' 'a step that never ended' { param($p) $p.steps[3].PSObject.Properties.Remove('done') }
Refuse $mighty 'steps:' 'an order that was refused' { param($p) (Row $p 'charge-trip').result.acted = $false }
Refuse $mighty 'steps:' 'an unrecorded injection' { param($p) (Row $p 'spawn-trip').result.PSObject.Properties.Remove('injected') }
Refuse $mighty 'steps:' 'a native order marked as injected' { param($p) Put (Row $p 'charge-trip').result 'injected' $true }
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
Refuse $mighty 'dice:' 'a declared 1d20 that answered another formula' { param($p) (At $p 'charge-trip' 'die').rolls = 2 }
Refuse $mighty 'dice:' 'a confirmation that was never rolled' { param($p) (At $p 'charge-off' 'roll').confirmRoll = 2 }
Refuse $mighty 'orders:' 'a command that acted twice' { param($p) $c = @($p.events | Where-Object { $_.step -ceq 'charge-trip' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' }); $c[1].command = $c[0].command }
Refuse $mighty 'orders:' 'the wrong actor' { param($p) (At $p 'charge-trip' 'command').unit = 'main' }
Refuse $mighty 'orders:' 'an attack outside any order' { param($p) $e = At $p 'charge-trip' 'attack'; $e.step = 'spawn-trip' }
Refuse $mighty 'orders:' 'a blow of the mount inside a charge' { param($p) $e = At $p 'charge-trip' 'attack'; $e.by = 'riderMount' }
# Shared evidence boundaries on a complete run.
foreach ($key in 'runId','candidate','dll','sourceRun','sourceSha256','rider','horse','control') {
    Refuse $mighty 'identity:' ("array for " + $key) { param($p,$f) $f.$key=@() }
}
foreach ($key in 'hostile','noLoot','noXp') {
    Refuse $mighty 'disposable hostile' ("array for " + $key) { param($p) (Row $p 'spawn-trip').result.target.$key=@() }
}
Refuse $mighty 'removed exactly' 'array for disposal' { param($p) (Row $p 'clear-trip').result.removed=@() }
Refuse $mighty 'disposable hostile' 'a different creature in both receipts' { param($p)
    (Row $p 'spawn-trip').result.target.blueprint = $p.units.'t-trip'.blueprint = 'Other:63276a7a516ffbf4abc8b94d0874200a'
}
Refuse $mighty 'disposable hostile' 'no unit blueprint' { param($p) $p.units.'t-trip'.blueprint=@() }
Refuse $mighty 'disposable hostile' 'a wrapped spawn blueprint' { param($p) $t=(Row $p 'spawn-trip').result.target; $t.blueprint=@($t.blueprint) }
$pawRetrain = New-KmcPlanSample $kmc 'cav08-plan-paw-base-01'
Accept $pawRetrain 'paw-base publication'
Refuse $pawRetrain 'lacks exact restoration of withdrawnExact' 'retraining left the class published' { param($p) (Row $p 'retrain').result.publication.withdrawnExact=$false }
Refuse $pawRetrain 'lacks exact restoration of autoLevelRestored' 'retraining omitted auto level restoration' { param($p) (Row $p 'retrain').result.publication.PSObject.Properties.Remove('autoLevelRestored') }
Refuse $mighty 'mounted pair' 'another actor owns the mount' { param($p) (Row $p 'mount-11').result.pair.mount=$p.units.ownerMount.id }
Refuse $mighty 'mounted pair' 'another rider' { param($p) (Row $p 'mount-11').result.pair.rider=$p.units.owner.id }
Refuse $mighty 'mounted pair' 'a zero pair identity' { param($p) (Row $p 'mount-11').result.pair.id=[guid]::Empty.ToString() }
Refuse $mighty 'mounted pair' 'array for a scalar generation' { param($p) (Row $p 'mount-11').result.pair.generation=@(1) }
Refuse $mighty 'mounted pair' 'no generation' { param($p) (Row $p 'mount-11').result.pair.generation=0 }
Refuse $mighty 'private publication' 'array withdrawal at hire' { param($p) $p.publication.withdrawnExact=@() }
Refuse $mighty 'private publication' 'text for restored auto-level' { param($p) $p.publication.autoLevelRestored='true' }
Refuse $mighty 'did not finish' 'array selection flag' { param($p) $p.finish.selection=@() }
Refuse $mighty 'did not finish' 'array mark count' { param($p) $p.finish.marks=@(0) }
Refuse $mighty 'did not finish' 'text mounted count' { param($p) $p.finish.mounted='0' }
Refuse $mighty 'dice patch' 'text release flag' { param($p) $p.diceReleased='true' }
Refuse $mighty 'turn-based preference' 'array restore flag' { param($p) $p.finish.mode.autoEndRestored=@() }
Refuse $mighty 'turn-based preference' 'a wrapped preference' { param($p) $p.finish.mode=@($p.finish.mode) }
Refuse $mighty 'final outcome' 'a reroll cannot restore the attacker' { param($p) $e=At $p 'charge-trip' 'attack'; $e.by='riderMount'; Put $e 'final' ([pscustomobject]@{by='rider'}) }
Refuse $mighty 'final outcome' 'partial roll' { param($p) Put (At $p 'charge-trip' 'roll') 'final' ([pscustomobject]@{d20=20}) }
Refuse $mighty 'final outcome' 'a wrapped roll outcome' { param($p) Put (At $p 'charge-trip' 'roll') 'final' @() }
Refuse $mighty 'arithmetic:' 'an altered total' { param($p) (At $p 'charge-trip' 'deal').damage++ }
Refuse $mighty 'arithmetic:' 'an altered chunk' { param($p) $c = (At $p 'charge-trip' 'calc').chunks[0]; $c.bonus++ }
Refuse $mighty 'arithmetic:' 'a natural die counted down to nothing' { param($p) @($p.events | Where-Object { $_.step -ceq 'charge-trip' -and $_.k -ceq 'die' -and $_.roll -ceq 'damage' })[0].rolls = -1 }
Refuse $mighty 'arithmetic:' 'a hit the numbers do not give' { param($p) (At $p 'charge-trip' 'roll').ac = 60 }
Refuse $mighty 'arithmetic:' 'a reduction the delivery does not show' { param($p) $c = (At $p 'charge-trip' 'calc').chunks[0]; $c.reduction = 5; $c.after -= 5 }
Refuse $mighty 'hostiles:' 'a target that was not removed' { param($p) @($p.steps | Where-Object { $_.do -ceq 'remove' })[0].result.removed = $false }
Refuse $mighty 'hires:' 'a rider of another level' { param($p) $p.actors.rider.sheet.level = 11 }
Refuse $mighty 'units:' 'a rider that is the foundation owner' { param($p) $p.units.rider.id = $p.units.owner.id }
Refuse $mighty 'restored:' 'a dice patch left in place' { param($p) $p.diceReleased = $false }
Refuse $mighty 'could not clear away' 'something of the test that stayed behind' { param($p) $p | Add-Member leftBehind 'InvalidOperationException: the saddler' }
Refuse $mighty 'restored:' 'combat that did not end' { param($p) $p.finish.peace = $false }
Refuse $mighty 'restored:' 'a selection that did not return' { param($p) $p.finish.selection = $false }
Refuse $mighty 'restored:' 'a faulted cleanup' { param($p, $f) $f.cleanup.errors = @('x') }
Refuse $mighty 'native control count' 'one dispatch too many' { param($p) $p.finish.controls.requests++ }
# One native chain of one first strike, to the intended target, and nothing else.
Defect 'mighty-l11' 'redirected' 'is not its attack''s own on t-trip' 'the damage goes to somebody else'
Defect 'mighty-l11' 'second-swing' 'not exactly one attack of rider' 'the charge strikes twice'
foreach ($case in @('follow-lost','lacks an order for riderMount','the mount makes no attack after the charge'), @('follow-twice','made 2 attacks after charge-ten','the mount attacks twice after the charge'), @('follow-uncharged','lacks an order for riderMount','the mount''s strike is no charge attack'),
    @('follow-unpaid','cost no standard action','the mount''s attack costs it nothing'), @('follow-unplanned','does not show the mount''s Pounce when its strike began','the mount''s strike says nothing of its plan'), @('follow-silent','does not show how its mount''s part ended','the product says nothing of the mount''s part')) { Defect 'mighty-l11' $case[0] $case[1] $case[2] }
Defect 'gendarme-l20' 'follow-reaches' 'riderMount attacked in the step charge-spearhit' 'the mount attacks a foe out of its reach'
Defect 'gendarme-l20' 'follow-other' 'The mount''s part of charge-spearhit ended as' 'the mount''s attack is skipped for another reason'
# Alpha.2: the mount strikes beside the rider. An attack after the charge is no joint strike, and a joint one is no attack after it.
Refuse $mighty 'did not strike beside the rider in charge-trip' 'a joint strike that began before the rider''s' { param($p) $r = (Row $p 'charge-trip').result
    $e = @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'start' -and $_.command -in $r.order, $r.alsoOrder }); $n = $e[0].command; $e[0].command = $e[1].command; $e[1].command = $n; $u = $e[0].unit; $e[0].unit = $e[1].unit; $e[1].unit = $u }
Refuse $mighty 'began before the charge of charge-trip had ended' 'a joint strike the product does not call one' { param($p) (Row $p 'charge-trip').result.follow.together = $false }
# One single paid attack of the mount, and a whole standard action for the charge itself.
function MountAct($Plan) { $o = (Row $Plan 'charge-trip').result.alsoOrder; return @($Plan.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $o })[0] }
function MountBlow($Plan) { return @($Plan.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'charge-trip' -and $_.by -ceq 'riderMount' })[0] }
function ShellAct($Plan) { $o = (Row $Plan 'charge-trip').result.command; return @($Plan.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $o })[0] }
Refuse $mighty 'not one single attack' 'a mount that opens a full attack in the charge' { param($p) (MountBlow $p).full = $true }
Refuse $mighty 'was planned for 1 blows, but its blows say 3' 'a mount whose strike is one of three' { param($p) (MountBlow $p).count = 3 }
Refuse $mighty 'not one single attack' 'a mount whose one strike is a full attack' { param($p) (MountBlow $p).full = $true }
Refuse $mighty 'was free of charge' 'a free strike of the mount' { param($p) (MountAct $p).free = $true }
Refuse $mighty 'that debt is not its own' 'a debt the mount had before its strike' { param($p) (MountAct $p).paid[0] = 2.0 }
Refuse $mighty 'not a whole standard action' 'a charge ability that cost nothing' { param($p) (ShellAct $p).paid[0] = 0.0 }
Refuse $mighty 'not a whole standard action' 'a free charge ability' { param($p) (ShellAct $p).free = $true }
function RiderAct($Plan) { $o = (Row $Plan 'charge-trip').result.order; return @($Plan.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $o })[0] }
Refuse $mighty 'charged rider a second time' 'a rider''s strike that is charged as well' { param($p) (RiderAct $p).free = $false }
Refuse $mighty 'charged rider a second time' 'a rider who waits as long after his strike as after a new action' { param($p) (RiderAct $p).paid[0] = 6.0; (ShellAct $p).paid[0] = 5.6 }
# What each command left to wait tells as well when a recording does not say which of them was free.
Refuse $mighty 'charged rider a second time' 'a second charge in a recording that never says what was free' { param($p) (RiderAct $p).paid[0] = 6.0; (ShellAct $p).paid[0] = 5.6
    foreach ($e in @((RiderAct $p), (ShellAct $p))) { $e.PSObject.Properties.Remove('free') } }
Refuse $mighty 'charged rider a second time' 'a rider''s strike that alone does not say whether it was free' { param($p) Put (ShellAct $p) 'free' $false; (RiderAct $p).PSObject.Properties.Remove('free') }
Refuse $mighty 'in different modes of combat' 'a mount''s strike that begins in one mode of combat and lands in the other' { param($p) $act = MountAct $p; Put $act 'attackAge' 0.5
    if ($null -ne $act.PSObject.Properties['turn'] -and $null -ne $act.turn) { $act.PSObject.Properties.Remove('turn') } else { Put $act 'turn' @(1, 'rider', 0) } }
Refuse $mighty 'who has no Pounce' 'a charging rider with a full attack and no Pounce' { param($p) (At $p 'charge-trip' 'attack').count = 2 }
Accept (New-KmcPlanSample $kmc 'cav04-plan-gendarme-l20-01' 'spear-far') 'gendarme-l20 with the longspear''s charges ending out of the mount''s reach'
Defect 'mighty-l11' 'follow-misread' 'does not measure the mount''s reach' 'the measured reach contradicts its own distance'
Defect 'mighty-l11' 'extra-delivery' 'holds 2 deliveries of its attack' 'the strike deals damage twice'
Refuse $mighty 'hit points' 'a delivery that cost no hit points' { param($p) $r = Row $p 'charge-trip'; @($r.after | Where-Object { $_.unit -ceq 't-trip' })[0].hp = 3000 }
Refuse $mighty 'not the first of its own order' 'a follow-up attack credited as the strike' { param($p) $e = At $p 'charge-trip' 'attack'; $e.first = $false; $e.number = 1 }
Refuse $mighty 'not the first of its own order' 'the strike of another order' { param($p) (At $p 'charge-trip' 'attack').order = 7 }
Refuse $mighty 'qualifying strike' 'a strike the product did not mark' { param($p) (At $p 'charge-trip' 'attack').qualifies = $false }
# A charge the plan has him ride and the record calls one on foot, consistently: the strike unmarked, its request missing from every count.
function Unseat($Plan, $Holder, [string]$Step, [bool]$Mounted) { $by = $(if ($Mounted) { 1 } else { -1 }); (Row $Plan $Step).result.mounted = $Mounted; (At $Plan $Step 'attack').qualifies = $Mounted; foreach ($f in 'requests','accepted') { $Plan.finish.controls.$f += $by }; foreach ($f in 'nativeCastRequestCount','dispatchAcceptedCount') { $Holder.game.$f += $by } }
Refuse $gendarme 'Step charge-spearmiss mounted charge' 'a charge on foot where the plan has him ride, in every count' { param($p, $f, $o) Unseat $p $o 'charge-spearmiss' $false }
Refuse $gendarme 'charge-spearmiss qualifying strike' 'a mounted charge whose strike alone is unmarked' { param($p) (At $p 'charge-spearmiss' 'attack').qualifies = $false }
Refuse $mighty 'native control count requests' 'a mounted charge missing from the counts alone' { param($p) $p.finish.controls.requests-- }
Refuse $mighty 'owner of the declared attack die' 'a declared die that decided another roll' { param($p) $d = At $p 'charge-trip' 'die'; $d.rule = 5 }
foreach ($pair in @('mighty-l11','charge-tripmiss'), @('supreme-l20','charge-critical'), @('gendarme-l20','charge-critical')) {
    $world = New-KmcPlanSample $kmc "cav04-plan-$($pair[0])-01" 'unlinked-delivery'; $got = Read-Sample $world $null
    Refused $got "Step $($pair[1]) holds a delivery of 5 by rider that no attack made" "a world where $($pair[0]) deals a second damage without an attack roll"
    Check ($got -and $got -notlike '*arithmetic:*' -and $got -notlike '*hit points*') "OFFLINE $($pair[0]): that damage is otherwise consistent, its own natural die and hit points included"
}
# Sprint 04A.
foreach ($state in 'stopped','lost') { foreach ($case in 'case C04A-2 a target immune','case C04A-2 a miss','case C04A-1 an ordinary attack') { Defect 'mighty-l11' "$state-preference" $case "the preference was $state before the strike" } }
foreach ($step in 'charge-trip','charge-tripfails','strike-ordinary','charge-tripimmune','charge-tripmiss','charge-rush','charge-rushimmune','charge-rushmiss') {
    Refuse $mighty "$step preference at the strike" "$step with a preference switched on that did not run" { param($p) (At $p $step 'attack').toggles[0][2] = $false }
}
Refuse $mighty 'charge-after preference at the strike' 'a preference still running after it was switched off' { param($p) (At $p 'charge-after' 'attack').toggles = @(,@('CavalierMightyChargeBullRushToggle:89ef64ef7634f5488f1e265b08ee635f', $false, $true)) }
Refuse $mighty 'ran in turn-based combat' 'a step in the wrong combat mode' { param($p) Put (At $p 'charge-trip' 'attack') 'turn' @(1, 'rider') }
Refuse $mighty 'preference was not returned' 'a combat mode that did not return' { param($p) $p.finish.mode.modeRestored = $false }
Defect 'mighty-l11' 'any-doubled' 'case C04A-1 level 10' 'every attack has the doubled range'
Defect 'mighty-l11' 'any-doubled' 'case C04A-1 an ordinary attack' 'an ordinary attack has the doubled range'
Defect 'mighty-l11' 'no-immunity' 'case C04A-2 a target immune' 'the immune target is pushed'
Defect 'mighty-l11' 'refund' 'case C04A-2 Bull Rush' 'the maneuver returns the action'
Defect 'mighty-l11' 'free-move' 'case C04A-2 Bull Rush' 'the maneuver moves the pair, which then stays there'
Defect 'mighty-l11' 'reduction' 'reduction is ''5'', not ''0''' 'the target has damage reduction 5 (seen only after its own handlers)'
Refuse $mighty 'case C04A-1 level 11' 'a charge strike with the native range' { param($p) (At $p 'charge-off' 'roll').edge = 19 }
Refuse $mighty 'case C04A-2 Trip' 'a trip that knocked nobody down' { param($p) (At $p 'charge-trip' 'prone').unit = 'main' }
Refuse $mighty 'case C04A-2 a target immune' 'a trip of an immune target' { param($p) (At $p 'charge-trip' 'maneuver').step = 'charge-tripimmune' }
Refuse $mighty 'case C04A-2 a miss' 'a maneuver after a miss with Bull Rush on' { param($p) (At $p 'charge-rush' 'maneuver').step = 'charge-rushmiss' }
Refuse $mighty 'rider moved with the bull rush' 'a rider that follows the pushed target later' { param($p) @((Row $p 'seen-rush').result.units | Where-Object { $_.unit -ceq 'rider' })[0].at[0] += 1.6 }
Refuse $mighty 'The target moved' 'a target that was not pushed' { param($p) $m = At $p 'charge-rush' 'maneuver'; @((Row $p 'seen-rush').result.units | Where-Object { $_.unit -ceq 't-rush' })[0].at[0] = $m.before.'t-rush'[0] }
Refuse $mighty 'got an action back' 'an action returned after the maneuver' { param($p) @((Row $p 'charge-rush').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[0] = 0 }
Refuse $mighty 'case C04A-2 the two preferences' 'both preferences on' { param($p) $s = @((Row $p 'rush-on').after | Where-Object { $_.unit -ceq 'rider' })[0]; $s.toggles = @($s.toggles) + 'CavalierMightyChargeTripToggle:ec6d76d48e70963ed378f2716e4797ed' }
# Both riders of the Order of the Sword have Mounted Mastery since Sprint 05: their mount's Strength, 6 here beside the rider's own 4, once on every
# qualifying charge and on nothing else. The Gendarme of the Lion has nothing of the kind.
foreach ($plan in @('mighty-l11','charge-ten','1d8+10'), @('supreme-l20','charge-critical','1d8+10')) {
    Defect $plan[0] 'mastery-none' "$($plan[1]) lacks the damage $($plan[2]) Physical" "$($plan[0]) without the mount's Strength"
    Defect $plan[0] 'mastery-twice' "$($plan[1]) lacks the damage $($plan[2]) Physical" "$($plan[0]) with the mount's Strength twice"
    Defect $plan[0] 'mastery-rider' "$($plan[1]) lacks the damage $($plan[2]) Physical" "$($plan[0]) with the rider's Strength in its place"
    Defect $plan[0] 'mastery-always' 'strike-ordinary lacks the damage 1d8+4 Physical' "$($plan[0]) with it on an ordinary attack too"
}
Defect 'gendarme-l20' 'mastery-rider' 'charge-hit lacks the damage 1d8+4 Physical' 'a Gendarme of another order has a charge damage that his weapon does not give'
Refuse $mighty 'Mounted Mastery of rider at 10' 'a rider of the Sword without the feature' { param($p) $p.actors.rider.sheet.features = @($p.actors.rider.sheet.features | Where-Object { [string]$_ -cnotlike 'CavalierMountedMasteryFeature:*' }) }
Refuse $gendarme 'Mounted Mastery of rider at 20' 'a Lion with the feature of the Sword' { param($p) $s = (Row $p 'level-20').result.sheet; $s.features = @($s.features) + 'CavalierMountedMasteryFeature:736c725e71be0b2aa099faf413b5fc9c:1' }
# Sprint 04B and 04C: consistent records of wrong damage.
Defect 'supreme-l20' 'other-capstone' 'case C04B-1 a hit doubles' 'the base path multiplies as a Gendarme'
Defect 'gendarme-l20' 'other-capstone' 'case C04C-3 a hit triples' 'the Gendarme multiplies as the base path'
# A real second fire die now leaves a declared 1d6 unconsumed, so the strike refuses it before the packet check.
Defect 'supreme-l20' 'double-fire' 'charge-nineteen lacks the declared damage die of rider' 'the flaming weapon rolls 2d6'
# Keep the independent packet refusal too. A 2d6 roll can show the same 3, leaving the arithmetic and HP unchanged.
Refuse $supreme 'not ''1d8 Physical, 1d6 Fire''' 'the prepared and delivered fire roll changed to 2d6' {
    param($p)
    (At $p 'charge-hit' 'roll').prepared[1][0] = '2d6'
    (At $p 'charge-hit' 'weapon').damage[1][0] = '2d6'
    $calc = At $p 'charge-hit' 'calc'
    @($calc.chunks | Where-Object type -ceq 'Fire')[0].dice = '2d6'
    @($p.events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $calc.id -and $_.die -eq 6 })[0].rolls = 2
}
Defect 'supreme-l20' 'extra-damage' 'deals damage nothing prepared' 'the strike gains an unprepared die'
Defect 'gendarme-l20' 'target-bonus' 'beside its own dice and bonus' 'a chunk carries a bonus against the target'
Refuse $gendarme 'case C04C-3 a confirmed critical' 'five more on the extra weapon dice, as a bonus against the target' { param($p) $c = Grow $p 'charge-critical' { -not $_.weapon -and $_.type -ceq 'Physical' -and -not $_.precision } 5; $c.bonusTarget = 5 }
Refuse $gendarme 'case C04C-3 a confirmed critical' 'extra weapon dice that were never rolled' { param($p) $e = At $p 'charge-critical' 'calc'; $c = @($e.chunks | Where-Object { -not $_.weapon -and $_.type -ceq 'Physical' -and -not $_.precision })[0]; $c.preRolled = $c.rolled
    $own = @($p.events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $e.id -and $_.die -eq 8 }); $own[$own.Count - 1].roll = 'none' }
Refuse $gendarme 'lacks the damage 1d8' 'no extra roll on a critical' { param($p) $e = At $p 'charge-critical' 'calc'; $c = @($e.chunks | Where-Object { -not $_.weapon -and $_.type -ceq 'Physical' -and -not $_.precision })[0]; $null = Grow $p 'charge-critical' { $_.weapon } 0
    $d = At $p 'charge-critical' 'deal'; foreach ($f in 'withoutReduction','beforeDifficulty','damage') { $d.$f -= $c.after }; $d.hp += $c.after; @((Row $p 'charge-critical').after | Where-Object { $_.unit -ceq $d.to })[0].hp += $c.after; $e.chunks = @($e.chunks | Where-Object { $_ -ne $c }) }
Refuse $supreme 'lacks the damage 1d8+10 Physical' 'a weapon bonus counted once more' { param($p) $c = Grow $p 'charge-hit' { $_.weapon } 8; $c.rolled += 8; $c.bonus += 4 }
Refuse $supreme 'case C04B-1 a hit doubles' 'a tripled hit' { param($p) $c = (At $p 'charge-hit' 'calc').chunks[0]; $c.critical = 3 }
Refuse $supreme 'multiplier left on the damage' 'an ordinary hit that the game would announce as a critical' { param($p) (At $p 'charge-hit' 'calc').chunks[0].kept = 2 }
Refuse $supreme 'multiplies damage beside the weapon' 'multiplied precision damage' { param($p) @((At $p 'charge-hit' 'calc').chunks | Where-Object { $_.precision })[0].critical = 2 }
Refuse $supreme 'multiplies damage beside the weapon' 'multiplied fire' { param($p) @((At $p 'charge-critical' 'calc').chunks | Where-Object { $_.type -ceq 'Fire' })[0].critical = 3 }
Defect 'supreme-l20' 'no-condition' 'did not become Stunned' 'the target takes the buff and not the condition'
Defect 'supreme-l20' 'brief-condition' 'did not last its rounds' 'the condition ends at once'
foreach ($expiry in @('natural-expiry','a one-round Staggered that runs out within the step'),@('late-expiry','one that the engine ends a tick late')) {
    $json = New-KmcPlanSample $kmc 'cav04-plan-supreme-l20-01' $expiry[0]; Accept $json $expiry[1]
    $events = (ConvertFrom-Json -InputObject $json).game.cavalierIsolatedCold.combatFixture.plan.events
    Check (@($events | Where-Object { $_.step -ceq 'charge-resisted' -and $_.k -ceq 'buff-' }).Count -eq 1 -and @($events | Where-Object { $_.step -ceq 'charge-resisted' -and $_.k -ceq 'cond' -and -not $_.on }).Count -eq 1) "OFFLINE $($expiry[0]): that run really holds the expiry"
}
Defect 'supreme-l20' 'suppressed-condition' 'did not end once, with its buff' 'the condition is suppressed after one second and its buff removed on time'
Defect 'supreme-l20' 'late-suppression' 'did not end once, with its buff' 'the condition ends half a second before its buff'
Defect 'supreme-l20' 'early-removal' 'did not last its rounds' 'the condition and its buff are removed together half a second early'
Defect 'supreme-l20' 'clipped-condition' 'will not last its rounds' 'the buff''s remaining time is half a second short'
Defect 'supreme-l20' 'permanent-condition' 'will not last its rounds' 'the buff is made permanent just before it would expire'
Defect 'supreme-l20' 'shortened-condition' 'will not last its rounds' 'the buff''s remaining time is shortened'
Defect 'supreme-l20' 'surviving-condition' 'did not end once, with its buff' 'the condition outlives its buff'
Refuse $supreme 'case C04B-2 a failed save' 'a stun of the wrong length' { param($p) (At $p 'charge-critical' 'buff+').seconds = 18 }
Refuse $supreme 'is not one d4' 'a duration of 2d4' { param($p) @($p.events | Where-Object { $_.step -ceq 'charge-critical' -and $_.k -ceq 'die' -and $_.roll -ceq 'dice' })[0].rolls = 2 }
Refuse $supreme 'case C04B-2 a failed save' 'the wrong difficulty' { param($p) (At $p 'charge-critical' 'save').dc = 29 }
Refuse $supreme 'case C04B-2 a passed save' 'a stun after a passed save' { param($p) (At $p 'charge-resisted' 'buff+').buff = 'Stunned:09d39b38bb7c6014394b6daced9bacd3' }
Refuse $supreme 'case C04B-2 a passed save' 'a target that is also stunned' { param($p) $s = @((Row $p 'charge-resisted').after | Where-Object { $_.unit -ceq 't-resisted' })[0]; $s.conditions = @($s.conditions) + 'Stunned' }
Refuse $supreme 'arithmetic:' 'a rerolled save whose outcome does not follow from the new die' { param($p) $e = At $p 'charge-critical' 'save'; Put $e 'final' ([pscustomobject]@{ d20 = 1; total = 1; passed = $true }) }
Refuse $supreme 'that was never rolled' 'a rerolled save whose new die was never rolled' { param($p) $e = At $p 'charge-critical' 'save'; Put $e 'final' ([pscustomobject]@{ d20 = 20; total = 20; passed = $true }) }
Refuse $supreme 'case C04B-2 only' 'a save after an unconfirmed threat' { param($p) (At $p 'charge-critical' 'save').step = 'charge-unconfirmed' }
Refuse $supreme 'case C04B-3' 'a save after an ordinary critical' { param($p) (At $p 'charge-critical' 'save').step = 'strike-ordinary' }
Refuse $supreme 'case C04B-1 the base path' 'both capstones on the base path' { param($p) (Row $p 'level-20').result.sheet.features += 'CavalierTransfixingChargeFeature:x:1' }
Refuse $gendarme 'case C04C-1' 'a Tactician on the Gendarme path' { param($p) $p.actors.rider.sheet.features += 'CavalierTacticianFeature:x:1' }
foreach ($uses in 0, 3) { foreach ($at in 19, 20) { Refuse $gendarme "The Tactician pool remains at $at" "a hidden Tactician pool with $uses uses at level $at" { param($p)
    $sheet = if ($at -eq 19) { $p.actors.rider.sheet } else { (Row $p 'level-20').result.sheet }; $sheet.resources = @($sheet.resources) + "CavalierTacticianResource:6fcc16a6de4db5a16f804dfad3dcc7d8:$uses" } } }
Refuse $gendarme 'case C04C-3 no strike stuns' 'a target stunned without any buff' { param($p) @((Row $p 'charge-critical').after | Where-Object { $_.unit -ceq 't-critical' })[0].conditions = @('Stunned') }
Refuse $gendarme 'case C04C-3 no strike stuns' 'a stunning buff' { param($p) $e = At $p 'charge-critical' 'command'; $e.k = 'buff+'; Put $e 'buff' 'Stunned:09d39b38bb7c6014394b6daced9bacd3' }
# Zero, missing or extra cases.
$holder = ConvertFrom-Json -InputObject $mighty; $empty = Join-Path ([IO.Path]::GetTempPath()) ('kmc-plan-' + [Guid]::NewGuid().ToString('N')); Copy-Item -LiteralPath $plans -Destination $empty -Recurse
try {
    $assert = Join-Path $empty 'mighty-l11.assert.ps1'; $original = [IO.File]::ReadAllText($assert)
    foreach ($variant in @(@('param($Run)','zero cases'), @(($original + "`r`nCase 'extra' { }"),'an undeclared case'))) {
        [IO.File]::WriteAllText($assert, $variant[0])
        Check ((Reason { Assert-KmcCavalierPlanEvidence $holder.request $holder.game.cavalierIsolatedCold -Root $empty }) -clike '*cases: the assertions ran*') "OFFLINE refused (cases:): assertions with $($variant[1])"
    }
} finally { Remove-Item -LiteralPath $empty -Recurse -Force }
}
$sample = ConvertFrom-Json -InputObject $supreme
Check ((@(Get-KmcPlanControlOwners $sample.request $sample.game.cavalierIsolatedCold) -join ',') -ceq ($sample.game.cavalierIsolatedCold.combatFixture.plan.units.owner.id + ',' + $sample.game.cavalierIsolatedCold.combatFixture.plan.units.rider.id)) 'the mounted-control owners are the foundation owner and the hire'
# One retrained out of the class owns a mount at the end only where his next first level of Cavalier continued the companion of a Druid or Ranger.
foreach ($endCase in @(
    @('a Ranger whose first level of Cavalier continues his companion','owner,rider',@(@{ do = 'retrain'; class = 'Ranger' }, @{ do = 'levelUp'; class = 'Cavalier'; mount = 'Continue' })),
    @('a Ranger who takes no Cavalier','owner',@(,@{ do = 'retrain'; class = 'Ranger' })), @('a Fighter','owner',@(,@{ do = 'retrain'; class = 'Fighter' })),
    @('a Druid with an animal companion','owner,rider',@(,@{ do = 'retrain'; class = 'Druid'; choices = @{ '1' = @{ '3830f3630a33eba49b60f511b4c8f2a8' = '571f8434d98560c43935e132df65fe76' } } })),
    @('a Druid with a domain','owner',@(,@{ do = 'retrain'; class = 'Druid'; choices = @{ '1' = @{ '3830f3630a33eba49b60f511b4c8f2a8' = 'ffffffffffffffffffffffffffffffff' } } })), @('a Druid who chose nothing','owner',@(,@{ do = 'retrain'; class = 'Druid' })),
    @('a Druid with an animal companion, then made a Fighter','owner',@(@{ do = 'retrain'; class = 'Druid'; choices = @{ '1' = @{ '3830f3630a33eba49b60f511b4c8f2a8' = '571f8434d98560c43935e132df65fe76' } } }, @{ do = 'retrain'; class = 'Fighter' })),
    @('a Ranger with another later level','owner',@(@{ do = 'retrain'; class = 'Ranger' }, @{ do = 'levelUp' })),
    @('one who continued and was then made a Fighter','owner',@(@{ do = 'retrain'; class = 'Ranger' }, @{ do = 'levelUp'; class = 'Cavalier'; mount = 'Continue' }, @{ do = 'retrain'; class = 'Fighter' })))) {
    $endSteps = @($endCase[2] | ForEach-Object { $_['id'] = 'x'; $_['actor'] = 'rider'; [pscustomobject]$_ }) + @([pscustomobject]@{ id = 'end'; do = 'observe'; units = @('rider') })
    $endAsked = [pscustomobject]@{ scenario = 'cavalier-plan'; cavalierPlan = [pscustomobject]@{ text = (ConvertTo-Json -Depth 6 -InputObject ([ordered]@{ actors = [ordered]@{ rider = [ordered]@{ level = 4 } }; steps = $endSteps })) } }
    $endHeld = [pscustomobject]@{ owner = [pscustomobject]@{ id = 'owner' }; combatFixture = [pscustomobject]@{ rider = 'owner'; plan = [pscustomobject]@{ units = [pscustomobject]@{ rider = [pscustomobject]@{ id = 'rider' } }; steps = @() } } }
    Check ((@(Get-KmcPlanControlOwners $endAsked $endHeld) -join ',') -ceq $endCase[1]) "mounted-control owners at the end: $($endCase[0])"
}

# The same offline run inside the envelope of a genuine earlier receipt (read only), through the launcher's own request and result readers.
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
        # The retained Banner receipt is from 0.2.22. Only the synthetic copies in
        # the temporary folder model the version required by this checkout.
        $current = [string](Read-KmcJson (Join-Path $root 'version.json')).productVersion
        $historical = $request.productVersion
        Check ($historical -ceq '0.2.22' -and $game.productVersion -ceq $historical -and $game.expectedProductVersion -ceq $historical) 'OFFLINE the source Banner receipt retains its original version'
        $stale = if ($current -ceq $historical) { '0.0.0' } else { $historical }
        $request.productVersion = $stale; Save $request $game
        Check ((Judge) -ceq 'Runtime request product version is not exact.') 'OFFLINE the request reader rejects a stale product version'
        $request.productVersion = $current
        $game.productVersion = $current; $game.expectedProductVersion = $current
        Save $request $game; $why = Judge
        Check ($null -eq $why) ('OFFLINE supreme-l20 in the current synthetic envelope passes the launcher''s request and result readers' + $(if ($why) { ' -- ' + $why.Substring(0, [Math]::Min(500, $why.Length)) }))
        $game.productVersion = $stale; Save $request $game
        Check ((Judge) -ceq 'Game result identity mismatch: productVersion') 'OFFLINE the result reader rejects a stale game version'
        $game.productVersion = $current
        $game.nativeCastRequestCount++; Save $request $game; Check ((Judge) -clike '*nativeCastRequestCount*') 'OFFLINE refused by the result reader: one native request too many'; $game.nativeCastRequestCount--
        $cold.combatFixture.plan.diceReleased = $false; Save $request $game; Check ((Judge) -clike '*Native plan evidence failed*') 'OFFLINE refused by the result reader: the plan reader is wired in'; $cold.combatFixture.plan.diceReleased = $true
        $request.runId = 'cav04-plan-mighty-l11-01'; Save $request $game; Check ($null -ne (Judge)) 'OFFLINE refused by the request reader: a plan delivered to another plan''s run'
    } finally { Remove-Item -LiteralPath $temp -Recurse -Force }
} else { Write-Output '    SKIPPED the launcher''s own readers: the genuine receipt cav03-banner-charge-02 is not on this machine' }

# Sprint 05, the orders.
if (!$EngineContracts) {
function Order([string]$Plan, [string]$Fault, [string]$Why, [string]$Name) { try { $json = New-KmcPlanSample $kmc "cav05-plan-$Plan-01" $Fault } catch { Check $false "OFFLINE a world where $Name does not play: $($_.Exception.Message)"; return }; Refused (Read-Sample $json $null) $Why "a world where $Name" }
$sword = New-KmcPlanSample $kmc 'cav05-plan-sword-l20-01'; $call = New-KmcPlanSample $kmc 'cav05-plan-lion-call-01'; $shield = New-KmcPlanSample $kmc 'cav05-plan-lion-shield-01'; $cock = New-KmcPlanSample $kmc 'cav05-plan-cockatrice-l8-01'; $moment = New-KmcPlanSample $kmc 'cav05-plan-cockatrice-l15-01'
Accept $sword 'sword-l20'; Accept $call 'lion-call'; Accept $shield 'lion-shield'; Accept $cock 'cockatrice-l8'; Accept $moment 'cockatrice-l15'
Order 'sword-l20' 'honor-all' 'second Will save' 'By My Honor helps a rider of another alignment'
Order 'sword-l20' 'mastery-twice' 'case C05A-2 on a charge' 'the mount''s Strength is added twice, and to every attack'
Order 'sword-l20' 'knights-attack-none' 'case C05A-3 Knight''s Challenge adds' 'Knight''s Challenge is listed and takes no effect on the attack'
Order 'sword-l20' 'uses-kept' 'knights-15 after is' 'a challenge costs no use'
Order 'sword-l20' 'unlinked-delivery' 'that no attack made' 'the charge deals a second damage without an attack roll'
Order 'lion-call' 'second-die-always' 'The save of doom-main rolled 2 dice' 'every save under the call is rolled twice'
Order 'lion-call' 'dodge-all' 'case C05B-1 the dodge bonus' 'the dodge bonus counts against everybody'
Order 'lion-call' 'called-twice' 'call-first reached' 'the call reaches each ally twice'
Order 'lion-call' 'rounds-doubled' 'case C05B-2 For the King ends' 'For the King lasts a round longer'
Order 'lion-call' 'uses-kept' 'uses after' 'For the King costs no use'
Order 'lion-shield' 'shield-everywhere' 'case C05B-3 an adjacent ally' 'the shield bonus has no limit of distance'
Order 'lion-shield' 'shield-everywhere' 'case C05B-3 a stronger real shield' 'it adds to a real shield'
Order 'lion-shield' 'uses-kept' 'case C05B-2 a second use' 'For the King can be used again in the same fight'
Order 'lion-shield' 'not-renewed' 'case C05B-2 the use returns' 'the use does not return with the next fight'
Order 'lion-shield' 'rounds-doubled' 'lasted longer than its rounds' 'For the King lasts twelve seconds'
Order 'lion-shield' 'rounds-clipped' 'did not last its rounds' 'For the King ends half a second early'
Order 'lion-call' 'rounds-clipped' 'did not last its rounds' 'the calls end half a second early'
Refuse $call 'is not running out its own time' 'a call that became permanent' { param($p) @((Row $p 'seen-after').result.units[0].buffs | Where-Object { [string]$_.buff -clike 'CavalierLionCallBuff:*' })[0].seconds = $null }
Refuse $call 'is not running out its own time' 'a call with a second cut from its time' { param($p) @((Row $p 'seen-after').result.units[0].buffs | Where-Object { [string]$_.buff -clike 'CavalierLionCallBuff:*' })[0].seconds -= 1 }
Order 'cockatrice-l15' 'rounds-clipped' 'The moment did not last its rounds' 'the moment ends half a second early'
Refuse $call 'did not end with a turn' 'For the King removed in a stranger''s turn' { param($p) @($p.events | Where-Object { $_.k -ceq 'buff-' -and $_.unit -ceq 'main' -and [string]$_.buff -clike 'CavalierLionKingBuff:*' })[0].turn[1] = 't-turns' }
Order 'cockatrice-l8' 'always-alone' 'the damage over a shared foe' 'the damage bonus stays beside another threat'
Order 'cockatrice-l8' 'braggart-none' 'the attack bonus against the demoralized foe' 'the bonus against a demoralized foe is listed and takes no effect'
Order 'cockatrice-l8' 'glory-unlimited' 'case C05C-2 without an opportunity' 'Steal Glory needs no opportunity'
Order 'cockatrice-l8' 'glory-doubled' 'opportunity attacks, not the rider''s four' 'one critical is answered twice'
Order 'cockatrice-l8' 'unlinked-delivery' 'deliveries:' 'damage without an attack falls in an ally''s attack'
Order 'cockatrice-l15' 'triumph-costs' 'case C05C-3 in real time' 'the moment costs movement'
Order 'cockatrice-l15' 'uses-kept' 'triumph-real uses after' 'the moment costs no use'
Order 'cockatrice-l15' 'rounds-doubled' 'case C05C-3 in turn-based combat' 'the moment lasts into his next turn'
Order 'cockatrice-l15' 'glory-doubled' 'opportunity attacks of the party' 'the ally''s critical is answered twice in his turn'
Refuse $sword 'The attack of attack-foot holds 3 Morale' 'the mounted bonus still there on foot' { param($p) $r = At $p 'attack-foot' 'roll'; $r.modifiers = @($r.modifiers) + [pscustomobject]@{ v = 3; d = 'Morale'; s = 'CavalierSwordChallengeFeature:x' } }
Refuse $sword 'hides CavalierByMyHonorFeature' 'a higher morale bonus in the save' { param($p) $r = At $p 'hold-rider' 'save'; $r.modifiers = @($r.modifiers) + [pscustomobject]@{ v = 3; d = 'Morale'; s = 'Other:x' } }
Check ((At (ConvertFrom-Json -InputObject $sword).game.cavalierIsolatedCold.combatFixture.plan 'attack-unmarked' 'roll').confirmBonus -eq 1) 'OFFLINE the hire carries the builder''s own +1 to confirm'
foreach ($bonus in @(1,'no bonus to confirm'), @(4,'a 4 that replaces what he had'), @(6,'the Charisma bonus in place of the 4')) { Refuse $sword 'charge-knight confirmation bonus over' $bonus[1] { param($p) (At $p 'charge-knight' 'roll').confirmBonus = $bonus[0] } }
Refuse $sword 'rider Will save' 'another bonus in the save that no trait explains' { param($p) (At $p 'hold-rider' 'save').stat += 1 }
Refuse $sword 'or refuses none' 'a slot that refused nothing' { param($p) @($p.actors.rider.levels | Where-Object { $_.nextLevel -eq 8 })[0].CavalierBonusMountedFeatSelectionIllegalAttempts = @() }
Refuse $sword 'accepted a feat it does not offer' 'a slot that took a refused feat' { param($p) @($p.actors.rider.levels | Where-Object { $_.nextLevel -eq 8 })[0].CavalierBonusMountedFeatSelectionIllegalAttempts[0].accepted = $true }
Refuse $sword 'case C05A-2 with every mounted feat' 'a Weapon Focus without its weapon' { param($p) $p.actors.second.sheet.features = @($p.actors.second.sheet.features | ForEach-Object { ([string]$_).Replace(':Longsword', '') }) }
Refuse $call 'fear-second dice kept' 'one die where two are due' { param($p) (At $p 'fear-second' 'save').d20 = 20 }
Refuse $call 'was not turn-based' 'a turn-based step outside any turn' { param($p) (At $p 'attack-king' 'attack').PSObject.Properties.Remove('turn') }
Refuse $shield 'attack log' 'a shield bonus the attack log does not show' { param($p) @($p.events | Where-Object { $_.step -ceq 'strike-near' -and $_.k -ceq 'roll' -and $_.by -ceq 't-one' })[0].acSources = @() }
Refuse $shield 'still carried his own shield' 'an ally who kept his starting shield' { param($p) $r = @($p.events | Where-Object { $_.step -ceq 'strike-far' -and $_.k -ceq 'roll' -and $_.by -ceq 't-one' })[0]; $r.acModifiers = @($r.acModifiers) + [pscustomobject]@{ v = 2; d = 'Shield'; s = $null } }
Refuse $cock 'orders:' 'a held order that another unit fought' { param($p) @($p.events | Where-Object { $_.step -ceq 'settle-running' -and $_.k -ceq 'attack' })[0].by = 'owner' }
Refuse $cock 'orders:' 'a rider who attacked without an order' { param($p) $a = @($p.events | Where-Object { ($_.step -ceq 'answer-first' -or $_.step -ceq 'crit-first') -and $_.k -ceq 'attack' -and $_.by -ceq 'rider' })[0]; $a.opportunity = $false }
Refuse $cock 'opportunity attacks, not the rider''s four' 'an answer by somebody else' { param($p) @($p.events | Where-Object { $_.k -ceq 'aoo' })[0].unit = 'owner' }
Refuse $moment 'confirms with a die that was never rolled' 'a confirmation that was neither rolled nor automatic' { param($p) (At $p 'attack-real' 'roll').autoConfirm = $false }
Refuse $moment 'automatic confirmation' 'an automatic confirmation that shows a die' { param($p) (At $p 'attack-real' 'roll').confirmRoll = 12 }

# Review r01 of the Sprint 05 plans: what each finding named is refused.
Order 'sword-l20' 'mark-leaks' 'the attack bonus against another foe' 'the mounted bonus counts against every foe while one is marked'
Refuse $sword 'what the slot offers' 'a slot that also offers a combat feat' { param($p) $r = @($p.actors.rider.levels | Where-Object { $_.nextLevel -eq 8 })[0]; $r.CavalierBonusMountedFeatSelectionOffered = @($r.CavalierBonusMountedFeatSelectionOffered) + 'PowerAttackFeature' }
Refuse $sword 'rank before' 'a feat the rider already had' { param($p) @($p.actors.rider.levels | Where-Object { $_.nextLevel -eq 8 })[0].CavalierBonusMountedFeatSelectionRankBefore = 1 }
Refuse $sword 'taking the feat twice' 'a feat taken twice' { param($p) @($p.actors.rider.levels | Where-Object { $_.nextLevel -eq 8 })[0].CavalierBonusMountedFeatSelectionDuplicateAccepted = $true }
Refuse $sword 'once at rank 1' 'a second rank' { param($p) $p.actors.second.sheet.features = @($p.actors.second.sheet.features | ForEach-Object { ([string]$_).Replace('bf8ac7e:1:', 'bf8ac7e:2:') }) }
Refuse $sword 'swift action' 'a second mark refused only for the swift action' { param($p) @((Row $p 'challenge-second').before | Where-Object { $_.unit -ceq 'rider' })[0].actions[2] = 3 }
Order 'lion-call' 'grant-short' 'CavalierLionCallBuff of call-first on' 'Lion''s Call is granted a round short'
Order 'lion-call' 'grant-short' 'CavalierLionKingBuff of king-turns on' 'For the King is granted short'
Order 'cockatrice-l15' 'grant-short' 'The moment of triumph-turns was not given for 6 s' 'the moment is granted short'
Order 'lion-call' 'pet-omitted' 'call-first reached' 'the companions in reach are left out'
Order 'lion-shield' 'pet-omitted' 'king-one reached' 'For the King leaves the companions out'
Order 'lion-call' 'first-no-reroll' 'The save of fear-first rolled 1 dice' 'the stronger Lion''s call asks for no second die'
Order 'lion-call' 'second-inert' 'the other Lion''s bonus to the save' 'the weaker Lion''s call does nothing'
Refuse $call 'fear-both dice kept' 'a third die under both calls' { param($p) (At $p 'fear-both' 'save').d20 = @(20, 3, 20, 20) }
Refuse $call 'lacks 4 Dodge' 'a bonus of another type in the armor class' { param($p) @(@($p.events | Where-Object { $_.step -ceq 'mark-strikes' -and $_.k -ceq 'roll' -and $_.by -ceq 't-caster' })[0].acModifiers | Where-Object { [string]$_.s -clike 'CavalierLionChallengeFeature:*' })[0].d = 'Morale' }
Order 'lion-shield' 'second-free' 'uses after the second fight''s call' 'the second fight''s call costs no use'
Order 'lion-shield' 'ability-lost' 'king-again is not the refusal of a held ability' 'the ability is gone when it should be refused'
Order 'cockatrice-l15' 'ability-lost' 'triumph-again is not the refusal of a held ability' 'the ability is gone when it should be refused'
Order 'lion-shield' 'other-condition' 'king-again is not the refusal of a held ability' 'another condition keeps it from being used'
Refuse $sword 'was not refused for its empty pool' 'a refusal with a use left' { param($p) (Row $p 'knights-spent').result.pool[1] = 1 }
Refuse $shield 'strike-rider armor class' 'a riding Lion who shields himself' { param($p) (At $p 'strike-rider' 'roll').ac += 3 }
Order 'cockatrice-l8' 'braggart-any' 'the attack bonus against it' 'the bonus counts against every shaken foe'
Check (@((ConvertFrom-Json -InputObject $cock).game.cavalierIsolatedCold.combatFixture.plan.events | Where-Object { $_.step -ceq 'display' -and $_.k -ceq 'buff+' -and [string]$_.buff -clike 'ShakenSystemCondition:*' }).Count -eq 1) 'OFFLINE the game''s own marker of a shaken foe stands in the correct run, as in the native record of cockatrice-l8-01'
Refuse $cock 'is not his own one' 'a marker of a shaken foe that the rider gave' { param($p) @($p.events | Where-Object { $_.step -ceq 'display' -and $_.k -ceq 'buff+' -and [string]$_.buff -clike 'ShakenSystemCondition:*' })[0].caster = 'rider' }
Refuse $cock 'The foe took' 'another effect in the place of the marker' { param($p) @($p.events | Where-Object { $_.step -ceq 'display' -and $_.k -ceq 'buff+' -and [string]$_.buff -clike 'ShakenSystemCondition:*' })[0].buff = 'Sickened:4e42460798665fd4cb9173ffa7ada323' }
Refuse $cock 'the Dazzling Display feat' 'a rider without the feat itself' { param($p) $p.actors.rider.sheet.features = @($p.actors.rider.sheet.features | Where-Object { [string]$_ -cnotlike 'DazzlingDisplayFeature:*' }) }
Refuse $moment 'without a start and without a blow' 'an order that the game finished before its first blow' { param($p) $p.events = @($p.events | Where-Object { $_.step -cne 'attack-turns' -or ($_.k -ceq 'command' -and $_.phase -ceq 'end') }) }
# The sentence the launcher adds to a game that failed on such an order, on the shape of the native record of cockatrice-l15-01 (3.066 s of walking) and of an interruption.
function Halted([double]$Moved, [bool]$Turns, [bool]$Started) {
    $events = @(@{ step = 'attack-turns'; k = 'command'; phase = 'end'; command = 45; unit = 'rider'; ability = $null; type = 'UnitAttack' }); if ($Started) { $events += @{ step = 'attack-turns'; k = 'command'; phase = 'start'; command = 45; unit = 'rider'; ability = $null; type = 'UnitAttack' } }
    return (ConvertTo-Json -Depth 12 @{ cavalierIsolatedCold = @{ combatFixture = @{ plan = @{ steps = @(@{ id = 'attack-turns'; stopped = @{ turnBased = $Turns; units = @(@{ unit = 'rider'; actions = @(0, $Moved, 0, 1) }) } }); events = $events } } } } | ConvertFrom-Json)
}
Check ((Get-KmcPlanStopNote (Halted 3.066 $true $false)) -clike '*attack-turns*rider*3.07 s, above one move action*') 'a failed game names the walk that used up the turn'
Check ((Get-KmcPlanStopNote (Halted 0 $true $false)) -clike '*used 0 s, within one move action, so the walk is not the reason*') 'and does not blame the walk for an interruption without movement'
Check ((Get-KmcPlanStopNote (Halted 3.066 $true $true)) -ceq '' -and (Get-KmcPlanStopNote $null) -ceq '' -and (Get-KmcPlanStopNote ([pscustomobject]@{ status = 'FAIL' })) -ceq '') 'and says nothing about an order that began or a record without such a step'
Refuse $call 'was still shaken in doom-main' 'a save that still holds the penalty of the game''s own marker, with every number to match' { param($p) $s = At $p 'doom-main' 'save'; $s.modifiers = @($s.modifiers) + [pscustomobject]@{ s = 'ShakenSystemCondition:54754f00bb628d547a089d7c94ee3c68'; v = -2; d = 'FearPenalty' } }
function Swings($Plan) { return @($Plan.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq 'rider' -and -not $_.opportunity -and $_.step -cin @('running','crit-running','answer-running','settle-running') }) }
function Reacts($Plan, [string]$Kind) { return @($Plan.events | Where-Object { $_.k -ceq $Kind -and $(if ($Kind -ceq 'command') { $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' } else { $_.opportunity }) }) }
Refuse $cock 'between two swings of one full attack' 'two separate single attacks around the answer' { param($p) (Swings $p)[1].order = 999999 }
Refuse $cock 'orders:' 'two swings with the same number' { param($p) (Swings $p)[1].number = 0 }
Refuse $cock 'orders:' 'a first swing that already ended its command' { param($p) $s = (Swings $p)[0]; @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $s.order })[0].result = 'Success' }
Order 'cockatrice-l8' 'paid-again' 'paid again at swing' 'every swing of a full attack pays'
Order 'cockatrice-l8' 'unpaid' 'did not pay at its first swing' 'a full attack pays nothing'
# A duration is held to five recorded milliseconds, at the size of a native clock: from its start, and by what was left when it was given.
foreach ($off in -0.006,-0.005,0.005,0.006) {
    $long = [pscustomobject]@{ t = 43214.897; seconds = 6 + $off; end = [Math]::Round(43220.897 + $off, 3) }; $left = [pscustomobject]@{ t = 43214.897; seconds = 6 + $off; end = 43220.897 }
    $turn = [pscustomobject]@{ turn = @(2, 'rider', 43214.897); t = 43214.997; seconds = 5.9 + $off; end = [Math]::Round(43220.897 + $off, 3) }
    foreach ($given in @($long, 'a duration'), @($left, 'a rest'), @($turn, 'a duration of a turn')) { Check (($null -eq (Reason { Assert-KmcPlanGiven $given[0] 6 'It' })) -eq ([Math]::Abs($off) -lt 0.0055)) "$($given[1]) $off s off is $(if ([Math]::Abs($off) -lt 0.0055) { 'accepted' } else { 'refused' })" }
}
# paw-base-02 command 74 took 1.277s from order to act and paid 5.2s. Its native clock was
# unrecorded. This synthetic observation tests an independent 0.8s attack after an approach.
$clockStart = [pscustomobject]@{ type = 'MountedPairAttackCommand'; t = 43223.926 }
$clockAct = [pscustomobject]@{ type = $clockStart.type; t = 43225.203 }
Check (-not (Test-KmcPlanFirstSwing $clockStart $clockAct 5.2)) 'the old unobserved paired attack clock is insufficient'
$clockAct | Add-Member -NotePropertyName attackAge -NotePropertyValue 0.8
Check (Test-KmcPlanFirstSwing $clockStart $clockAct 5.2) 'only the native attack age discounts a paired full attack'
foreach ($cost in @(0,4.723,5.6,6)) { Check (-not (Test-KmcPlanFirstSwing $clockStart $clockAct $cost)) "refuse a paired first payment of $cost for a 0.8s attack" }
foreach ($age in @(-0.1,2.0,'0.8')) { $clockAct.attackAge = $age; Check (-not (Test-KmcPlanFirstSwing $clockStart $clockAct (6 - [double]$age))) "refuse a paired attack clock of $age" }
$clockAct.type = $clockStart.type = 'UnitAttack'; $clockAct.attackAge = 0.8
Check ((Test-KmcPlanFirstSwing $clockStart $clockAct 4.723) -and -not (Test-KmcPlanFirstSwing $clockStart $clockAct 5.2)) 'the ordinary full attack continues to use the command start'
Order 'cockatrice-l8' 'display-free' 'did not cost a standard action' 'the display costs nothing'
Refuse $cock 'does not show what it paid' 'a full attack without its payment' { param($p) $s = (Swings $p)[0]; foreach ($e in @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $s.order })) { $e.PSObject.Properties.Remove('paid') } }
Refuse $mighty 'no charged attack' 'a charge that ended in an ordinary attack' { param($p) (At $p 'charge-trip' 'attack').charge = $false }
Refuse $cock 'answers' 'both answers to the first of two criticals' { param($p) $a = Reacts $p 'command'; $a[2].cause = $a[1].cause }
Refuse $cock 'is not the one answer of' 'an opportunity attack that another rule gave' { param($p) (Reacts $p 'command')[0].source = $null }
Refuse $cock 'answers something else' 'one more answer for no critical' { param($p) (Reacts $p 'command')[3].cause = 0 }
Refuse $cock 'opportunities after' 'an answer in the full attack that cost nothing' { param($p) @((Row $p 'answer-running').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[3] += 1 }
foreach ($i in 0..3) { Refuse $cock 'still open' ('a plan that ended with ' + @('a command','a queued command','a maintained order','a waiting reaction')[$i]) { param($p) $p.finish.drained[$i] = 1 } }
$frozen = [IO.File]::ReadAllText((Join-Path $plans 'cockatrice-l15.json')).Replace('"for": "idle", "unit": "rider", "count": 30, "within": 20', '"for": "seconds", "unit": "rider", "count": 1')
Check ((Reason { [CavalierChassisProbe]::PlayOrderPlan($kmc, $frozen, '') }) -clike '*settle-turns waited in vain*') 'OFFLINE a wait for game time inside a turn never ends'

. (Join-Path $PSScriptRoot 'cavalier/Test-SprintSixPlans.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-BreadthPlans.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-ActionPlans.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-RetrainPlan.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-ChargeHoldPlan.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-MountChargePlan.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-LiegePlan.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-LiegeRidingPlans.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-PlanAttackOwnership.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Test-CapstonePackets.ps1')

# R5 controls. These records exercise the compiled product offline. The wall is a
# line in the synthetic ground. Only the guarded native plan can prove a barrier.
$edge = New-KmcPlanSample $kmc 'cav08-plan-lion-edge-01'
Accept $edge 'two visible allies across the edge of the same call'
# The engine takes any free point of a band. Both ends must satisfy the reader for a body of 0.5 m, with 0.01 m to spare.
$bands = @((ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans 'lion-edge.json')))).steps | Where-Object do -CEQ 'place'); $limit = 60 * 0.3048 + 0.5
Check ($bands.Count -eq 2 -and $bands[0].id -ceq 'inside' -and $bands[0].beside -ceq $bands[0].of -and $limit - $bands[0].least -le 0.37 -and $limit - $bands[0].most -ge 0.05 -and $bands[1].id -ceq 'outside' -and $bands[1].beside -ceq $bands[1].of -and $bands[1].least - $limit -ge 0.05 -and $bands[1].most - $limit -le 0.37) 'every point the lion-edge bands allow lies within the reader''s margins'
Refuse $edge '60 foot edge' 'a nearby ally that says nothing about the boundary' { param($p) $field=(Row $p 'call').result.field; ($field | Where-Object { $_[0] -ceq 'main' })[1] = 5.0 }
Refuse $edge 'in sight' 'an outside ally hidden from view' { param($p) $field=(Row $p 'call').result.field; ($field | Where-Object { $_[0] -ceq 'owner' })[3] = $false }
Refuse $edge 'owner attack bonus' 'a bonus past the limit' { param($p) ((Row $p 'after').result.units | Where-Object unit -ceq 'owner').stats.AdditionalAttackBonus++ }
Refuse $edge 'recorded position' 'a field distance disconnected from the ally position' { param($p) ((Row $p 'before').result.units | Where-Object unit -ceq 'main').at[2]+=2 }
Refuse $edge 'case Q06' 'a visible ally just inside the limit recorded as outside' { param($p) $field=(Row $p 'call').result.field; ($field | Where-Object { $_[0] -ceq 'main' })[1] = 19.0 }
$immune = New-KmcPlanSample $kmc 'cav08-plan-cockatrice-immune-01'
Accept $immune 'Moment of Triumph on matched natural twenties with and without native critical immunity'
Refuse $immune 'native immunity fact' 'the immune foe without its immunity source' { param($p) (Row $p 'spawn-immune').result.target.features=@() }
Refuse $immune 'critical immunity' 'an immunity fact that did not protect the attack roll' { param($p) (At $p 'attack-immune' 'roll').immuneCritical=$false }
Refuse $immune 'Triumph active' 'an attack with the automatic confirmation switched off' { param($p) (At $p 'attack-immune' 'roll').autoConfirm=$false }
Refuse $immune 'case Q07' 'a confirmed critical through immunity' { param($p) (At $p 'attack-immune' 'roll').confirmed=$true }
Refuse $immune 'case Q07' 'the ordinary threat that did not confirm' { param($p) (At $p 'attack-plain' 'roll').confirmed=$false }
$barrier = New-KmcPlanSample $kmc 'cav08-plan-flame-barrier-01'
Accept $barrier 'an obstructed mounted charge then a clear charge under the same Blaze'
Refuse $barrier 'from another frame' 'a stale trace' { param($p) (Row $p 'blocked').result.line.frame=0 }
Refuse $barrier 'clear of creatures' 'a creature in the measured line' { param($p) (Row $p 'blocked').result.line.freeOfOthers=$false }
Refuse $barrier 'free landing' 'a creature blocking the goal' { param($p) (Row $p 'blocked').result.line.landingBlocked=$true }
Refuse $barrier 'native obstruction' 'a different refusal' { param($p) (Row $p 'blocked').result.policy='Another creature blocks the charge landing point.' }
Refuse $barrier 'interior native barrier' 'an unbroken forward trace' { param($p) $line=(Row $p 'blocked').result.line; $line.forward=$line.to }
Refuse $barrier 'interior native barrier' 'an unbroken reverse trace' { param($p) $line=(Row $p 'blocked').result.line; $line.reverse=$line.from }
Refuse $barrier 'traced a different line' 'misplaced target' { param($p) (Row $p 'blocked').result.line.to[2]++ }
Refuse $barrier 'walkable ends' 'an unreachable endpoint' { param($p) (Row $p 'blocked').result.line.walkable=$false }
Refuse $barrier 'native charge range' 'a foe out of range' { param($p) (Row $p 'blocked').result.range=5 }
Refuse $barrier 'refused admissions' 'an admitted order' { param($p) (Row $p 'blocked').result.admissions=1 }
Refuse $barrier 'unspent' 'a refused order that cost the rider his action' { param($p) ((Row $p 'blocked').after | Where-Object unit -ceq 'rider').actions[0]=6 }
Refuse $barrier 'Control line is obstructed' 'a control with no clear lane' { param($p) $line=(Row $p 'clear').result.line; $line.forward=$line.from }
Refuse $barrier 'under the same Blaze' 'a charge outside the activated buff' { param($p) ((Row $p 'blocked').before | Where-Object unit -ceq 'rider').buffs=@() }
# End R5 controls.
. (Join-Path $PSScriptRoot 'cavalier/CavalierFlamePlanCases.ps1')
}

# ---- the assertions of charge-joint on a small record made by hand: no offline world plays its two openings. The generic reader is not in it.
function Test-Joint([scriptblock]$Edit) {
    $steps = @(); $events = @(); $n = 0
    foreach ($id in 'charge-foot-running','charge-foot-paused','charge-foot-combat','charge-running','charge-paused','charge-combat','charge-rush','charge-turn') {
        $n += 10; $r = [ordered]@{ command = $n; order = $n + 1; alsoOrder = $n + 2; follow = [pscustomobject]@{ together = $true }; start = [pscustomobject]@{ click = @(100, 10.0, 5.0); resume = @(200, 12.0, 5.0); move = @(203, 12.05, 5.05); initiative = $id -clike 'charge-foot*' } }
        if ($id -cnotlike '*paused') { $r.start.move = @(103, 10.05, 5.05) }; if ($id -clike '*running' -or $id -clike '*paused') { $r.opening = $true; $r.pausedInput = $id -clike '*paused' }
        $steps += [pscustomobject]@{ id = $id; result = [pscustomobject]$r }
        if ($id -clike 'charge-foot*') { continue }
        $e = { param($at, $k, $with) $with.n = $n * 10 + $at; $with.k = $k; $with.step = $id; $with.t = 5.0 + $at / 10; [pscustomobject]$with }; $pair = 'MountedPairAttackCommand'; $turn = if ($id -ceq 'charge-turn') { @{ turn = @(1, 'rider', 'x') } } else { @{} }
        $events += & $e 1 'command' @{ command = $n; phase = 'act'; paid = @(6.0, 3.0, 0.0) }
        $events += & $e 2 'command' (@{ command = $n + 2; phase = 'start'; type = $pair } + $turn)
        $events += & $e 3 'attack' @{ by = 'rider' }; $events += & $e 4 'command' @{ command = $n + 1; phase = 'act'; paid = @(5.5, 3.0, 0.0) }
        $events += & $e 7 'attack' @{ by = 'riderMount' }; $events += & $e 8 'command' (@{ command = $n + 2; phase = 'act'; type = $pair; attackAge = 0.5; paid = @(5.5, 0.0, 0.0) } + $turn)
        if ($id -ceq 'charge-rush') { $events += & $e 9 'maneuver' @{ type = 'BullRush'; to = 't-rush'; success = $true; before = [pscustomobject]@{ 't-rush' = @(9.0, 0.0) } } }
    }
    $steps += [pscustomobject]@{ id = 'seen-rush'; after = @([pscustomobject]@{ unit = 't-rush'; at = @(10.6, 0.0, 0.0) }); result = [pscustomobject]@{} }
    $made = [pscustomobject]@{ steps = $steps; events = $events }; if ($Edit) { $null = & $Edit $made }
    # Of the bound strike these assertions read its step, its attack and its maneuvers.
    function Get-KmcPlanStrike($Run, [string]$Step) { [pscustomobject]@{ step = Get-KmcPlanRow $Run $Step; attack = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'rider' })[0]; maneuvers = @(Get-KmcPlanEvents $Run $Step 'maneuver') } }
    $script:jointCases = 0; function Case([string]$Name, [scriptblock]$Body) { $script:jointCases++; & $Body }
    return Reason { . (Join-Path $plans 'charge-joint.assert.ps1') $made }
}
$why = Test-Joint $null; Check ($null -eq $why -and $script:jointCases -eq 3) "charge-joint: its assertions accept a right record$(if ($why) { ' -- ' + $why })"
foreach ($case in @(
    @('moved after', 'a mounted charge that starts late', { param($r) (Get-KmcPlanRow $r 'charge-combat').result.start.move = @(250, 12.5, 7.5) }),
    @('moved after', 'one that starts a dozen frames late', { param($r) (Get-KmcPlanRow $r 'charge-paused').result.start.move = @(215, 12.25, 5.25) }),
    @('initiative when it moved', 'a pair that waits for the mount''s initiative', { param($r) (Get-KmcPlanRow $r 'charge-running').result.start.initiative = $true }),
    @('does not time its start', 'a start without its end of the pause', { param($r) (Get-KmcPlanRow $r 'charge-paused').result.start.resume = $null }),
    @('struck together', 'an attack after the charge', { param($r) (Get-KmcPlanRow $r 'charge-turn').result.follow.together = $false }),
    @('The rider paid', 'a rider who pays twice', { param($r) @(Get-KmcPlanEvents $r 'charge-combat' 'command' @{ command = 60; phase = 'act' })[0].paid = @(12.0, 3.0, 0.0) }),
    @('The mount paid', 'a mount that pays twice', { param($r) @(Get-KmcPlanEvents $r 'charge-turn' 'command' @{ command = 82; phase = 'act' })[0].paid = @(12.0, 0.0, 0.0) }),
    @('The mount paid', 'a mount that pays nothing', { param($r) @(Get-KmcPlanEvents $r 'charge-rush' 'command' @{ command = 72; phase = 'act' })[0].paid = @(0.0, 0.0, 0.0) }),
    @('came before one of the two blows', 'a bull rush between the two blows', { param($r) @(Get-KmcPlanEvents $r 'charge-rush' 'maneuver')[0].n = 705 }))) {
    $why = Test-Joint $case[2]; Check ($why -and $why -clike "*$($case[0])*") "charge-joint refuses $($case[1])$(if (-not $why) { ' -- ACCEPTED' } elseif ($why -cnotlike "*$($case[0])*") { ' -- ' + $why })"
}

# The mount's standard action at the rider's first swing of a charge: untouched before its own act, exactly that act's payment after it.
function Test-MountPaid([double]$Left, [int]$ActAt, [double]$Paid, [bool]$Turns, [scriptblock]$Edit) {
    $act = [ordered]@{ n = $ActAt; t = 10.0; step = 'charge'; k = 'command'; unit = 'riderMount'; command = 3; phase = 'act'; paid = @($Paid, 0.0, 0.0) }; if ($Turns) { $act.turn = @(1, 'rider', 0) }
    $made = [pscustomobject]@{ steps = @([pscustomobject]@{ id = 'charge'; before = @([pscustomobject]@{ unit = 'riderMount'; actions = @(0.0, 0.0, 1.5, 1) }); result = [pscustomobject]@{ order = 2; alsoOrder = 3 } }); events = @([pscustomobject]$act) }
    $swing = [pscustomobject]@{ n = 5; t = 10.1; by = 'rider'; standing = [pscustomobject]@{ rider = @(0.0, 0.0, 6.0); riderMount = @(0.0, 0.0, $Left, 0.0, 0.0, 1) } }
    if ($Edit) { & $Edit $made $swing }
    return Reason { Assert-KmcPlanMountPaid $made 'charge' $swing }
}
foreach ($case in @(@('a mount that strikes later', 0, 7, 5.9, $false), @('a mount that owes a Move action for its walk in turn-based combat', 6, 3, 6, $true, { param($r) $r.events[0].paid = @(6.0, 3.0, 1.5) }), @('a mount that struck first in real time', 5.4, 3, 5.5, $false), @('a mount that struck first in turn-based combat', 6, 3, 6, $true))) {
    $why = Test-MountPaid $case[1] $case[2] $case[3] $case[4] $(if ($case.Count -gt 5) { $case[5] }); Check ($null -eq $why) "the payment at the rider's swing accepts $($case[0])$(if ($why) { ' -- ' + $why })"
}
foreach ($case in @(@('of the mount before its own attack', 'a mount that paid before its own attack', 5.5, 7, 5.5, $false, $null), @('is ''11''', 'a mount that paid twice', 11.0, 3, 5.5, $false, $null), @('is ''0''', 'a payment given back', 0, 3, 5.5, $false, $null), @('paid ''11''', 'two actions in one act', 11.0, 3, 11.0, $false, $null), @('paid ''11''', 'two actions in one later act', 0, 7, 11.0, $false, $null), @('paid ''2''', 'a third of an action', 2.0, 3, 2.0, $false, $null),
    @('is ''5.4''', 'a payment that runs off in turn-based combat', 5.4, 3, 6, $true, $null), @('paid ''0''', 'an attack that cost nothing', 0, 3, 0, $false, $null), @('names no order', 'no order of the mount', 0, 7, 5.5, $false, { param($r) $r.steps[0].result.alsoOrder = $null }),
    @('no single act', 'an act of somebody else', 5.4, 3, 5.5, $false, { param($r) $r.events[0].unit = 'other' }), @('no single act', 'two acts', 5.4, 3, 5.5, $false, { param($r) $r.events += $r.events[0] }),
    @('left 5.5/3/0', 'a Move action paid with it', 5.4, 3, 5.5, $false, { param($r) $r.events[0].paid = @(5.5, 3.0, 0.0) }), @('left 5.5/0/6', 'a Swift action paid with it', 5.4, 3, 5.5, $false, { param($r) $r.events[0].paid = @(5.5, 0.0, 6.0) }),
    @('left 5.5/0', 'an act without its third counter', 5.4, 3, 5.5, $false, { param($r) $r.events[0].paid = @(5.5, 0.0) }))) {
    $why = Test-MountPaid $case[2] $case[3] $case[4] $case[5] $case[6]; Check ([string]$why -clike "*$($case[0])*") "the payment at the rider's swing refuses $($case[1])$(if ([string]$why -cnotlike "*$($case[0])*") { ' -- ' + $why })"
}

# A named companion after a reload: the same name on the same unit in every record, and nothing asked of a save that never recorded one.
function Test-ReloadedNames([scriptblock]$Edit) {
    $unit = { param($Name, $Custom) [pscustomobject]@{ name = $Name; customName = $Custom } }; $state = { [pscustomobject]@{ rider = & $unit 'Valeria' $null; mount = & $unit 'Biscuit' 'Biscuit' } }
    $at = & $state; $cold = [pscustomobject]@{ first = [pscustomobject]@{ state = & $state }; later = [pscustomobject]@{ state = & $state }; final = [pscustomobject]@{ state = & $state } }
    if ($Edit) { $null = & $Edit $at $cold }; return Reason { Assert-KmcBearBoarNames $at $cold }
}
Check ($null -eq (Test-ReloadedNames $null)) 'a companion that kept its name through the reload is accepted'
Check ($null -eq (Test-ReloadedNames { param($at, $cold) $at.mount = [pscustomobject]@{ id = 'x' } })) 'a save of before the names were recorded is accepted'
foreach ($case in @(@('a name lost by the load', { param($at, $cold) $cold.first.state.mount.name = 'Dog'; $cold.first.state.mount.customName = $null }), @('a name lost by the area change', { param($at, $cold) $cold.later.state.mount.customName = $null }),
    @('a name gone at the end', { param($at, $cold) $cold.final.state.mount.name = 'Dog' }), @('a name that passed to the rider', { param($at, $cold) $cold.first.state.rider.customName = 'Biscuit' }), @('a cold record without names', { param($at, $cold) $cold.first.state.mount = [pscustomobject]@{ id = 'x' } }))) {
    Check ((Test-ReloadedNames $case[1]) -clike 'In the * record the * has the *') "a reload is refused for $($case[0])"
}
# The same name judged at the save, by the reader itself and under the real nesting of Case and Step, which have a parameter $Name of their own.
function Test-SavedName([string]$Verdict, [string]$After) {
    $said = New-Object System.Collections.ArrayList
    function Step([string]$Name, [scriptblock]$Body) { try { $null = & $Body } catch { [void]$said.Add("${Name}: $($_.Exception.Message)") } }
    function Case([string]$Name, [scriptblock]$Body) { if ($Name -clike 'the companion has the name*') { Step ('case ' + $Name) $Body } }
    $run = [pscustomobject]@{ steps = @([pscustomobject]@{ id = 'name'; result = [pscustomobject]@{ injected = $true; before = 'Dog'; verdict = $Verdict; refusal = $null; writes = 1; after = $After; customName = $After } },
        [pscustomobject]@{ id = 'save'; result = [pscustomobject]@{ atSave = [pscustomobject]@{ rider = [pscustomobject]@{ name = 'Valeria' }; mount = [pscustomobject]@{ name = $After; customName = $After } } } }) }
    . (Join-Path $PSScriptRoot 'runtime/Assert-BarebackSave.ps1') $run 'Dog' 'x' 'medium-humanoid-dog-v1' 'Biscuit'; return $said -join '; '
}
$why = Test-SavedName 'Accepted' 'Biscuit'; Check (!$why) "the save's name case accepts the name the player gave$(if ($why) { ' -- ' + $why })"
Check ((Test-SavedName 'Accepted' 'Dog') -clike "*The companion was called*") 'the save''s name case refuses a companion that kept its old name'
Check ((Test-SavedName 'Refused' 'Biscuit') -clike "*(Refused*") 'the save''s name case refuses a rename the product did not accept'
Check ($steps -cmatch 'PlanRename\(UnitEntityData unit[^}]*result\["injected"\] = true') 'the engine marks a rename as the plan''s own doing'
# Which sizes must be larger than the first: all of them, but not the Monitor Lizard's lasting upgrade where Call of the Wild gives it.
$grown = & { function Case { }; . (Join-Path $PSScriptRoot 'runtime/Assert-BarebackSizes.ps1') ([pscustomobject]@{ id = 'x' }) 'Dog' 'x' 'medium-humanoid-dog-v1'
    foreach ($q in @(@('cav08-plan-x-01','Monitor Lizard'), @('cav07-plan-x-04','Monitor Lizard'), @('cav07-plan-x-04','Dog'))) { (Get-BarebackGrown $q[0] $q[1] 'upgraded' @('both','growth')) -join ',' }; '[' + ((Get-BarebackGrown 'cav07-plan-x-04' 'Monitor Lizard' 'small-upgraded' @()) -join ',') + ']' }
Check (($grown -join '|') -ceq 'upgraded,both,growth|both,growth|upgraded,both,growth|[]') "the sizes that must have grown: $($grown -join '|')"
# The orders counted at the end of a plan with one mount order that outlived the animal's size: the mod is bound to it only once it acts.
function Test-LateOrder([bool]$Acted, [int]$Shells, [int]$Bindings, [int]$Rejected, [string]$Said = 'This Dog is Medium now. The mount must be at least one size category larger than its rider.') {
    $counted = [pscustomobject]@{ shells = $Shells; bindings = $Bindings; requests = 1; accepted = 0; rejected = $Rejected }
    $run = [pscustomobject]@{ steps = @([pscustomobject]@{ id = 'late'; result = [pscustomobject]@{ orderActed = $Acted; counted = $counted; refusal = $(if ($Rejected) { $Said }) } }); finish = [pscustomobject]@{ controls = $counted } }
    $game = [pscustomobject]@{ cavalierIsolatedCold = [pscustomobject]@{ combatFixture = [pscustomobject]@{ plan = $run } }
        registeredRelationshipShellCount = $Shells; relationshipProcessBindingCount = $Bindings; nativeCastRequestCount = 1; dispatchAcceptedCount = 0; dispatchRejectedCount = $Rejected }
    return Reason { Assert-KmcPlanFinalControls $game ([pscustomobject]@{ cavalierPlan = [pscustomobject]@{ text = '{"steps":[{"id":"late","do":"mount","loses":"size"}]}' } }) }
}
foreach ($case in @(@('that the game dropped before it began', $false, 0, 0, 0), @('that began and was ended before it acted', $false, 1, 0, 0), @('that acted and was refused', $true, 1, 1, 1))) {
    $why = Test-LateOrder $case[1] $case[2] $case[3] $case[4]; Check ($null -eq $why) "the final count accepts a late mount order $($case[0])$(if ($why) { ' -- ' + $why })"
}
foreach ($case in @(@('bound to the mod without having acted', $false, 1, 1, 0), @('that acted without the mod', $true, 1, 0, 0), @('refused without having acted', $false, 1, 0, 1), @('bound without ever having begun', $true, 0, 1, 0))) {
    Check ((Test-LateOrder $case[1] $case[2] $case[3] $case[4]) -clike 'The late mount order late was counted as*') "the final count refuses a late mount order $($case[0])"
}
Check ((Test-LateOrder $true 1 1 1 'Move next to your companion before mounting.') -clike 'The late mount order late was rejected for another reason than the size:*') 'the final count refuses a late mount order that was rejected for the distance'

# ---- 3. the compiled engine
# A gate restarts itself once with the arguments it was given, before its first check; the restarted run's exit code is the gate's.
$temp = Join-Path ([IO.Path]::GetTempPath()) ('kmc-plan-' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($temp); $optimized = $env:COMPLUS_JITMinOpts
try {
    $gate = Join-Path $temp 'Test-Restarted.ps1'; $seen = Join-Path $temp 'seen.txt'
    [IO.File]::WriteAllText($gate, "param([string]`$Configuration = 'Release', [switch]`$UpdateManifest, [int]`$Code)`r`n[IO.File]::AppendAllText('$seen', 'start;')`r`n. '$(Join-Path $PSScriptRoot 'cavalier/Start-CavalierGate.ps1')'`r`n[IO.File]::AppendAllText('$seen', ('run ' + `$Configuration + ' ' + `$UpdateManifest + ' ' + `$env:COMPLUS_JITMinOpts + ';'))`r`nexit `$Code`r`n")
    foreach ($code in 0, 7) {
        $env:COMPLUS_JITMinOpts = $null; [IO.File]::WriteAllText($seen, ''); & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $gate -UpdateManifest -Configuration Debug -Code $code; $got = $LASTEXITCODE
        Check ($got -eq $code -and [IO.File]::ReadAllText($seen) -ceq 'start;start;run Debug True 1;') "a restarted gate runs once, with -UpdateManifest and its configuration, and exits with $code"
    }
    $env:COMPLUS_JITMinOpts = $null; [IO.File]::WriteAllText($seen, ''); & powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "& '$gate' -Code 0"; Check ([IO.File]::ReadAllText($seen) -ceq 'start;run Release False ;') 'a gate called from a session runs there, unrestarted'
} finally { $env:COMPLUS_JITMinOpts = $optimized; Remove-Item -LiteralPath $temp -Recurse -Force }
$gates = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'Test-*.ps1' | Where-Object { [IO.File]::ReadAllText($_.FullName) -match '(?m)^\. [^\r\n]*Load-CavalierProbe\.ps1' })
# -or and -and bind alike in PowerShell, from left to right: the two conditions stand apart.
function Test-Restarts([string]$Text) { $call = [regex]::Match($Text, '(?m)^\. [^\r\n]*Start-CavalierGate\.ps1'); $first = [regex]::Match($Text, '(?m)^\s*(Check|Assert|Add-Type|foreach)\b'); return $call.Success -and ((-not $first.Success) -or ($call.Index -lt $first.Index)) }
$restart = ". (Join-Path `$PSScriptRoot 'cavalier\Start-CavalierGate.ps1')`r`n"; $check = "Check `$true 'a check'`r`n"
Check ((Test-Restarts ($restart + $check)) -and -not (Test-Restarts $check) -and -not (Test-Restarts ($check + $restart)) -and -not (Test-Restarts ('# ' + $restart + $check))) 'the restart audit takes an early call and refuses a missing, a late and a commented one'
$late = @($gates | Where-Object { -not (Test-Restarts ([IO.File]::ReadAllText($_.FullName))) } | ForEach-Object { $_.Name })
Check ($gates.Count -ge 11 -and $late.Count -eq 0) "every probe gate restarts before its first check$(if ($late.Count) { ': ' + ($late -join ', ') })"
Check ([CavalierPlanProbe]::Run($kmc) -eq 0) 'the compiled engine''s request checks, step shapes, custody, settlement, trace and dice hold on the genuine rules'
Write-Output ("  Cavalier native plans: PASS=$($script:pass) FAIL=$($script:fail); engine contracts only=$EngineContracts, offline checks only")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
