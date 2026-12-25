[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$ProductDll = '', [switch]$ChallengeOnly)
# Cavalier Sprint 01 chassis gate (charter 01A, C01A-1 to C01A-3). The compiled product's own CavalierClassBlueprints.Register
# and CavalierClassService run on genuine Kingmaker 2.1.7b objects created without the engine: the native class, stat
# progression, proficiency, selection, race, prerequisite and fact types of the installed Assembly-CSharp. Only the engine
# boundary is substituted (object creation, Unity names, the blueprint library's two collections and the units' fact lists).
# The native prerequisites decide eligibility through their own Check methods. Not covered here: the native level-up
# preview, the level-up UI and a game process (the native demonstration is a separate, guarded run). Offline only.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab = [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))
$layout = (Get-Content -Raw -LiteralPath (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
$dll = if ([string]::IsNullOrWhiteSpace($ProductDll)) { Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll') } else { [IO.Path]::GetFullPath($ProductDll) }
if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw ('Built product missing: ' + $dll) }
if ((Get-FileHash (Join-Path $managed 'Assembly-CSharp.dll')).Hash.ToLowerInvariant() -cne '3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb') { throw 'Installed native identity changed.' }

$script:resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
    $short = ($eventArgs.Name -split ',')[0]
    if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1
    if ($loaded) { return $loaded }
    $script:resolving[$short] = $true
    try {
        foreach ($dir in @($managed, (Join-Path $managed 'UnityModManager'))) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }
        return $null
    } finally { $script:resolving.Remove($short) } })
$game = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll'))
$kmc = [Reflection.Assembly]::LoadFile($dll)

Add-Type -Path (Join-Path $PSScriptRoot 'cavalier\CavalierProbe.cs') -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), (Join-Path $managed 'UnityModManager/0Harmony12.dll'), (Join-Path $managed 'UnityModManager/0Harmony.dll'), 'System.Runtime.Serialization', 'System.Core')
if ($ChallengeOnly) {
    try { exit ([CavalierChassisProbe]::RunChallenge($kmc)) }
    catch { Write-Output $_.Exception.ToString(); exit 1 }
}

# Source facts the compiled probe cannot see: the class list has one writer, and no ordinary path calls the private publication.
$sourceRoot = Join-Path $repoRoot 'src\KingmakerMountedCombat'
$writers = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs | Where-Object { (Get-Content -Raw -LiteralPath $_.FullName) -match 'CharacterClasses\s*=(?!=)' } | ForEach-Object { $_.Name })
$serviceText = Get-Content -Raw -LiteralPath (Join-Path $sourceRoot 'Integration\CavalierClassService.cs')
$serviceCalls = [regex]::Matches($serviceText, 'PublishPrivately\(').Count
$classAssignments = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs | ForEach-Object { [regex]::Matches((Get-Content -Raw -LiteralPath $_.FullName), 'CharacterClasses\s*(\[[^\]]*\]\s*)?=(?!=)|CharacterClasses\s*\.\s*SetValue') }).Count
$updateBody = [regex]::Match($serviceText, 'internal void Update\(\)[\s\S]*?internal bool PublishPrivately').Value
$updateTouchesClasses = [string]::IsNullOrEmpty($updateBody) -or $updateBody -match 'PublishPrivately\(|CharacterClasses'
$publicationCallers = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs | Where-Object { $_.Name -ne 'CavalierClassService.cs' -and $_.Name -ne 'RuntimeAutomationHost.CavalierPublication.cs' -and $_.Name -ne 'RuntimeAutomationHost.CavalierOutfit.cs' -and $_.Name -ne 'RuntimeAutomationHost.CavalierIsolatedCreate.cs' -and $_.Name -ne 'RuntimeAutomationHost.CavalierIsolatedCreate.Paw.cs' -and $_.Name -ne 'RuntimeAutomationHost.CavalierIsolatedCreate.Paladin.cs' -and $_.Name -ne 'RuntimeAutomationHost.CavalierDemandingOverlap.cs' -and $_.Name -ne 'RuntimeAutomationHost.CavalierChallengeFixture.cs' -and $_.Name -ne 'RuntimeAutomationHost.CavalierTactician.cs' -and (Get-Content -Raw -LiteralPath $_.FullName) -match 'PublishPrivately' } | ForEach-Object { $_.Name })

# The probe (shared with Test-CavalierBond.ps1): scripts/cavalier/CavalierProbe.cs.

# The one diagnostic caller: the lab-only Cavalier publication scenarios, dispatched only from the host's schema-v1 no-save
# branch for their own scenario names (a guarded runtime request), and bound only when a runtime request exists.
$hostText = Get-Content -Raw -LiteralPath (Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.cs')
$rootText = Get-Content -Raw -LiteralPath (Join-Path $sourceRoot 'CompositionRoot.cs')
$protocolText = Get-Content -Raw -LiteralPath (Join-Path $sourceRoot 'Diagnostics\RuntimeProtocol.cs')
$scenarioFile = Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierPublication.cs'
if (Test-Path -LiteralPath $scenarioFile) {
    $dispatches = [regex]::Matches($hostText, 'UpdateCavalierPublication\(\)').Count
    if ($dispatches -ne 1 -or $hostText -notmatch 'if \(IsCavalierPublicationScenario\(request\.Scenario\)\)\s*\{\s*UpdateCavalierPublication\(\);') { $publicationCallers += 'MISSING: the host dispatches the Cavalier publication scenario other than once for its own scenario names' }
    if ($rootText -notmatch 'if \(runtimeAutomation != null\) runtimeAutomation\.CavalierClass = cavalierClass;') { $publicationCallers += 'MISSING: the class service is bound to the runtime host outside a runtime request' }
    if ($protocolText -notmatch 'ValidateLegacyNoSaveRequest[\s\S]*!IsCavalierPublicationScenario\(Scenario\) &&\s*!IsCavalierIsolatedCreateScenario\(Scenario\) && !IsCavalierIsolatedColdScenario\(Scenario\)\)') { $publicationCallers += 'MISSING: the Cavalier publication scenarios are not admitted only as schema-v1 no-save requests' }
}
# The outfit pictures (cavalier-outfit-photo): a publication run that keeps the class listed while the creation screen is open. Reached only
# from the publication's own update for its own scenario name; one guarded publication; every finish gives the screen and the clothes back
# before it withdraws the class. The photo switch of the private build stays off.
$outfitText = [IO.File]::ReadAllText((Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierOutfit.cs'))
$scenarioText = [IO.File]::ReadAllText($scenarioFile)
if ([regex]::Matches($outfitText, 'PublishPrivately\(').Count -ne 1 -or
    $outfitText -notmatch 'OpenGuardedAuthorization\(request\.EvidenceRoot, request\.RunId, request\.TransactionToken\)[\s\S]*PublishPrivately\(out var publishError, \(\) => LockStillHeld\(request\.EvidenceRoot\) && LaunchPhaseHeld\(request\.EvidenceRoot\)\)' -or
    [regex]::Matches($hostText + $scenarioText, 'UpdateCavalierOutfit\(').Count -ne 1 -or !$scenarioText.Contains('if (request.Scenario == RuntimeRequest.CavalierOutfitScenario) { UpdateCavalierOutfit(); return; }') -or
    $scenarioText -notmatch 'if \(cavalierFinished\) return;\s*EndCavalierOutfit\(\);\s*while \(service != null && service\.PrivatelyPublished') { $publicationCallers += 'MISSING: the outfit pictures publish other than once inside the guarded authorization of their own scenario' }
if (![IO.File]::ReadAllText((Join-Path $sourceRoot 'Integration\CavalierOutfitPhoto.cs')).Contains('internal static readonly bool PhotoBuild = false;')) { $publicationCallers += 'MISSING: the photo switch is on' }
# The public offer (08A): one caller, behind the one switch, only while the services run, and in a guarded automation run only while the
# Sprint 08 admission stands (CavalierPublicOffer; Test-CavalierPublic.ps1 plays every way it can fall).
if ([regex]::Matches($rootText, 'cavalierClass\.Offer\(').Count -ne 1 -or $rootText -notmatch 'if \(!IsEnabled\)\s*\{\s*return;\s*\}\s*(//[^\n]*\n\s*)+if \(CavalierClassService\.OfferedInOrdinaryPlay && \(runtimeAutomation == null \|\| runtimeAutomation\.IsManualReview \|\| runtimeAutomation\.AdmitsPublicOffer\)\) cavalierClass\.Offer\(\);' -or
    @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs | Where-Object { $_.Name -ne 'CompositionRoot.cs' -and (Get-Content -Raw -LiteralPath $_.FullName) -match 'avalierClass\.Offer\(|service\.Offer\(' }).Count -ne 0) { $publicationCallers += 'MISSING: the public offer is made other than once, behind its switch, with the services on, outside a guarded run or under the Sprint 08 admission' }
$admission = Get-Content -Raw -LiteralPath (Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierPublic.cs')
if ([regex]::Matches($admission, 'PublishPrivately').Count -ne 0 -or $admission -notmatch 'internal bool AdmitsPublicOffer => publicOffer != null && publicOffer\.Admits\(\);' -or
    @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs | Where-Object { (Get-Content -Raw -LiteralPath $_.FullName) -match 'publicOffer\.Open\(\)' }).Count -ne 1 -or [regex]::Matches($admission, 'publicOffer\.Open\(\)').Count -ne 1) { $publicationCallers += 'MISSING: the Sprint 08 runs do more than open their one admission' }
# The second diagnostic caller (Cavalier native milestone): the isolated-create scenario, dispatched once from the same schema-v1
# no-save branch for its own scenario name, and publishing only inside its guarded builder operation.
$createFile = Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierIsolatedCreate.cs'
if (Test-Path -LiteralPath $createFile) {
    $createText = Get-Content -Raw -LiteralPath $createFile
    if ([regex]::Matches($hostText, 'UpdateCavalierIsolatedCreate\(\)').Count -ne 1 -or $hostText -notmatch 'if \(IsCavalierIsolatedCreateScenario\(request\.Scenario\)\)\s*\{\s*UpdateCavalierIsolatedCreate\(\);') { $publicationCallers += 'MISSING: the host dispatches the isolated-create scenario other than once for its own name' }
    if ([regex]::Matches($createText, 'PublishPrivately\(').Count -ne 1 -or $createText -notmatch 'OpenGuardedAuthorization\(request\.EvidenceRoot, request\.RunId, request\.TransactionToken\)[\s\S]*PublishPrivately\(out var publishError, \(\) => LockStillHeld\(request\.EvidenceRoot\) && LaunchPhaseHeld\(request\.EvidenceRoot\)\)') { $publicationCallers += 'MISSING: the isolated-create scenario publishes other than once, inside the held authorization and its write guard' }
}
# Its Paw stages (the separately selected cavalier-isolated-paw case of the same lab-only route, stages 10-16, reached only through its case-guarded default dispatch): one guarded
# publication for the Paw builder operation and its level-ups, withdrawn by its own end or the run's finish.
$pawFile = Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierIsolatedCreate.Paw.cs'
if (Test-Path -LiteralPath $pawFile) {
    $pawText = Get-Content -Raw -LiteralPath $pawFile
    # The comparison has its own guarded Paladin stages and ordinary class offer.
    $comparison = Get-Content -Raw -LiteralPath (Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierComparison.cs')
    if ($comparison -cmatch 'PublishPrivately' -or
        !$comparison.Contains('private bool MammothComparison => request?.Scenario == CavalierPublic.Comparison || request?.Scenario == CavalierPublic.CompareCold;') -or
        [regex]::Matches($hostText + $createText, 'UpdateComparison\(').Count -ne 2 -or
        $createText -cnotmatch 'case 40: case 41: case 60:\s*if \(MammothComparison\) UpdateComparison\(service, game\);\s*else UpdateCavalierPublicCreate\(service, game\);\s*return;') {
        $publicationCallers += 'MISSING: the Mammoth comparison dispatch is not confined to its public case'
    }
    if ([regex]::Matches($pawText, 'PublishPrivately\(').Count -ne 1 -or $pawText -notmatch 'OpenGuardedAuthorization\(request\.EvidenceRoot, request\.RunId, request\.TransactionToken\)[\s\S]*PublishPrivately\(out var publishError, \(\) => LockStillHeld\(request\.EvidenceRoot\) && LaunchPhaseHeld\(request\.EvidenceRoot\)\)' -or
        $createText -cnotmatch 'default:\s*if \(MammothComparison && createStage >= 20 && createStage <= 28\) \{ UpdateComparison\(service, game\); return; \}\s*if \(CreatePaladinCase && createStage >= 20\) \{ UpdateCavalierPaladin\(service, game\); return; \}\s*if \(!CreatePawCase\) \{ createFailures\.Add\("Unknown isolated create stage " \+ createStage \+ "\."\); return; \}\s*UpdateCavalierPaw\(service, game\);' -or [regex]::Matches($hostText + $createText, 'UpdateCavalierPaw\(').Count -ne 1) {
        $publicationCallers += 'MISSING: the Paw stages publish other than once inside the guarded authorization of the isolated-create scenario'
    }
}
# The Paladin stages (the separately selected cavalier-isolated-paladin case, stages 20-34, reached only through the case-guarded
# default dispatch): one guarded publication for the two Cavalier builder operations, withdrawn by its own end or the run's finish.
$paladinFile = Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierIsolatedCreate.Paladin.cs'
if (Test-Path -LiteralPath $paladinFile) {
    $paladinText = Get-Content -Raw -LiteralPath $paladinFile
    if ([regex]::Matches($paladinText, 'PublishPrivately\(').Count -ne 1 -or $paladinText -notmatch 'OpenGuardedAuthorization\(request\.EvidenceRoot, request\.RunId, request\.TransactionToken\)[\s\S]*PublishPrivately\(out var publishError, \(\) => LockStillHeld\(request\.EvidenceRoot\) && LaunchPhaseHeld\(request\.EvidenceRoot\)\)' -or
        [regex]::Matches($hostText + $createText, 'UpdateCavalierPaladin\(').Count -ne 1) {
        $publicationCallers += 'MISSING: the Paladin stages publish other than once inside the guarded authorization of the isolated-create scenario'
    }
}
# A second private Cavalier hire is available only in the two declared two-caster routes.
$overlapText = [IO.File]::ReadAllText((Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierDemandingOverlap.cs'))
$fixtureText = [IO.File]::ReadAllText((Join-Path $sourceRoot 'Diagnostics\RuntimeAutomationHost.CavalierChallengeFixture.cs'))
if ([regex]::Matches($overlapText, 'PublishPrivately\(').Count -ne 1 -or
    $overlapText -notmatch 'OpenGuardedAuthorization\(request\.EvidenceRoot, request\.RunId, request\.TransactionToken\)[\s\S]*PublishPrivately\(out var error, \(\) => LockStillHeld\(request\.EvidenceRoot\) && LaunchPhaseHeld\(request\.EvidenceRoot\)\)' -or
    $overlapText -notmatch 'WithdrawCreatePublication\(service\);\s*if \(withdrawn\) authorization\.Dispose\(\); else cavalierHeldAuthorization = authorization;' -or
    [regex]::Matches($fixtureText, 'PrepareDemandingSecondPair\(').Count -ne 1 -or
    !(Get-Content -LiteralPath (Join-Path $sourceRoot 'Diagnostics\CavalierCombatFixtureAdmission.cs') -Raw).Contains('internal bool SecondCavalier => OverlapSelection || Dual;') -or
    !(Get-Content -LiteralPath (Join-Path $sourceRoot 'Diagnostics\CavalierCombatFixtureAdmission.cs') -Raw).Contains('internal bool Dual => request.Scenario == "cavalier-strike-dual";') -or
    $fixtureText -notmatch 'if \(fixtureAdmission\.SecondCavalier && !overlapPrepared\)\s*\{\s*challengeRulesSequence = PrepareDemandingSecondPair\(game, graph\);') {
    $publicationCallers += 'MISSING: the second Cavalier hire is not bounded by its two-caster selection and held publication authorization'
}
# A fixture's level gets the same guarded offer, for that one call, and only where none is open.
$levelOffer = [regex]::Match($fixtureText, 'private JObject WhileOffered\([\s\S]*?\n        \}').Value -replace '\s+', ' '
$levelBody = 'private JObject WhileOffered(CavalierClassGraph graph, Func<JObject> level) { var service = CavalierClass; if (service.PrivatelyPublished) return level(); var classes = BlueprintRoot.Instance.Progression; var original = classes.CharacterClasses.ToArray(); if (original.Contains(graph.Class)) throw new InvalidOperationException("The class is listed without an offer"); var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken); if (authorization == null) throw new InvalidOperationException("Missing private level authority"); try { if (!service.PublishPrivately(out var error, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot)) || !classes.CharacterClasses.SequenceEqual(original.Concat(new[] { graph.Class }))) throw new InvalidOperationException("Guarded level publication failed: " + error); return level(); } finally { var withdrawn = WithdrawCreatePublication(service); if (withdrawn) authorization.Dispose(); else cavalierHeldAuthorization = authorization; if (!withdrawn || !classes.CharacterClasses.SequenceEqual(original)) throw new InvalidOperationException("Level visibility leak"); } }'
if ($levelOffer -cne $levelBody -or [regex]::Matches($fixtureText, 'PublishPrivately\(').Count -ne 1 -or [regex]::Matches($fixtureText, 'WhileOffered\(').Count -ne 2 -or
    [regex]::Matches($fixtureText, 'CommitOwnLevel\(').Count -ne 1 -or -not $fixtureText.Contains('row["builder"] = WhileOffered(graph, () => builder.CommitOwnLevel(unit));')) {
    $publicationCallers += 'MISSING: a fixture level is not bounded by its guarded, withdrawn publication'
}
# Other mods' proficiency extensions: stub assemblies with the installed mods' assembly names, type names and field shapes only
# (TweakOrTreat, CallOfTheWild) and an impostor carrying a TweakOrTreat type name, compiled fresh for this run. No mod code.
$stubParent = Join-Path $repoRoot 'obj\cavalier-foreign-stubs'
# Earlier runs' stubs are removed when no process holds them any more (a loaded stub stays locked until its process exits).
if (Test-Path -LiteralPath $stubParent) { Get-ChildItem -LiteralPath $stubParent -Directory | ForEach-Object { try { Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction Stop } catch { } } }
$stubRoot = Join-Path $stubParent ([Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stubRoot)
$stubReferences = @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'))
$owned = 'Kingmaker.Blueprints.OwnedGameLogicComponent<Kingmaker.UnitLogic.UnitDescriptor>'
$stubSources = [ordered]@{
    'TweakOrTreat' = "namespace TweakOrTreat { public class AddProficienciesIfFeature : $owned { public Kingmaker.Blueprints.Classes.BlueprintFeature feature; public Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup[] ArmorProficiencies; public Kingmaker.Enums.WeaponCategory[] WeaponProficiencies; } public class AddFactIfFeature : $owned { public Kingmaker.Blueprints.Classes.BlueprintFeature feature; public Kingmaker.Blueprints.Facts.BlueprintUnitFact fact; public bool added; } }"
    'CallOfTheWild' = "namespace CallOfTheWild.HoldingItemsMechanics { public class CanHoldIn1Hand : $owned { public Kingmaker.Enums.WeaponCategory category; public Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType[] except_types; public bool require_full_proficiency; } } namespace CallOfTheWild { public static class WeaponsFix { public class FullProficiency : $owned { public Kingmaker.Enums.WeaponCategory category; public Kingmaker.Blueprints.Classes.BlueprintRace race; } } }"
    'Impostor' = "namespace TweakOrTreat { public class AddFactIfFeature : $owned { public Kingmaker.Blueprints.Classes.BlueprintFeature feature; public Kingmaker.Blueprints.Facts.BlueprintUnitFact fact; public bool added; } }"
    # A second assembly named TweakOrTreat (its own folder) whose condition field is retyped and whose fact field is renamed.
    'retyped\TweakOrTreat' = "namespace TweakOrTreat { public class AddProficienciesIfFeature : $owned { public Kingmaker.Blueprints.Facts.BlueprintUnitFact feature; public Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup[] ArmorProficiencies; public Kingmaker.Enums.WeaponCategory[] WeaponProficiencies; } public class AddFactIfFeature : $owned { public Kingmaker.Blueprints.Classes.BlueprintFeature feature; public Kingmaker.Blueprints.Facts.BlueprintUnitFact grantedFact; public bool added; } }"
}
$stubs = foreach ($name in $stubSources.Keys) {
    $path = Join-Path $stubRoot ($name + '.dll')
    [void][IO.Directory]::CreateDirectory((Split-Path $path))
    Add-Type -TypeDefinition $stubSources[$name] -ReferencedAssemblies $stubReferences -OutputAssembly $path -OutputType Library
    [Reflection.Assembly]::LoadFile($path)
}
[CavalierChassisProbe]::ForeignStubs = [Reflection.Assembly[]]@($stubs)
exit ([CavalierChassisProbe]::RunChassis($kmc, [string[]]$writers, [string[]]$publicationCallers, [int]$serviceCalls, [int]$classAssignments, [bool]$updateTouchesClasses))
