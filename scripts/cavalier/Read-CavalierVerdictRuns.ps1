# Sprint 08C: what the candidate's own readers assert about runs that are already recorded. Started by CavalierVerdict.ps1 as a process of its
# own, because the readers are those of the candidate's source (-Source, a checkout of its commit two folders below the lab), not of this tree.
# It reads the runs' evidence, writes one answer file and starts nothing.
#
# For each run: the candidate's reader of the game record and its reader of the launcher's record must accept the whole evidence again. Then the
# names of the assertions that passed are listed: a plan's and a Tactician or Banner run's own, else the named observations of the contract,
# which look at single values of a record that its reader has just accepted.
#
# The start without the mod has no game record of the mod's own. Its record is composed from the removal observer's two files by the candidate's
# observer reader, so that reader composes it again, beside the answer file, and it must come out the same. The scenario alone decides this: a
# file of the observer in any other run is refused.
#
# Dot-sourced without -AskPath it gives its functions and the source's readers, for the gate.
[CmdletBinding()]
param([Parameter(Mandatory = $true)][string]$Source, [Parameter(Mandatory = $true)][string]$LabRoot, [string]$ContractPath, [string]$AskPath, [string]$AnswerPath)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'CavalierInstalledOrder.ps1')
$runtime = Join-Path $Source 'scripts\runtime'
foreach ($leaf in @('RuntimeHarness.Common.ps1','CavalierCombatFixture.ps1','CavalierPlan.ps1','CavalierPublic.ps1')) { $path = Join-Path $runtime $leaf; if (Test-Path -LiteralPath $path) { . $path } }

# A value by its path: names, [0] and [-1] for a place in a list, [name=value] for the one row with that value. Anything missing is refused.
function Read-KmcVerdictValue($Record, [string]$Path) {
    $value = $Record
    foreach ($part in [regex]::Matches($Path, '[^.\[\]]+|\[[^\]]*\]')) {
        $name = $part.Value
        if ($name[0] -ne '[') {
            $member = $(if ($null -ne $value) { $value.PSObject.Properties[$name] })
            if ($null -eq $member) { throw ('the record lacks ' + $Path) }
            $value = $member.Value; continue
        }
        $name = $name.Substring(1, $name.Length - 2); $rows = @($value)
        if ($name -cmatch '^-?[0-9]+$') { $place = [int]$name; if ($place -lt 0) { $place += $rows.Count }; if ($place -lt 0 -or $place -ge $rows.Count) { throw ('the record lacks ' + $Path) }; $value = $rows[$place] }
        else {
            $pair = $name -split '=', 2; $found = @($rows | Where-Object { $null -ne $_ -and $null -ne $_.PSObject.Properties[$pair[0]] -and [string]$_.($pair[0]) -ceq $pair[1] })
            if ($found.Count -ne 1) { throw ('the record has ' + $found.Count + ' rows ' + $Path) }; $value = $found[0]
        }
    }
    return ,$value
}
function ConvertTo-KmcVerdictText($Value) { return (ConvertTo-Json -InputObject $Value -Depth 6 -Compress) }
# Q12. The UMM versions at the human hire must still match the hash-bound
# native loader inventory. Missing versions leave this observation open.
function Test-KmcVerdictVersions($Public, $Inventory, $Version) {
    if ($Public.mods -isnot [array] -or !$Public.mods.Count -or $Public.modVersions -isnot [array] -or
        $Public.modVersions.Count -ne $Public.mods.Count -or $Inventory -isnot [array] -or $Version -isnot [string]) { return $false }
    $expected = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($entry in $Inventory) {
        if ($null -eq $entry -or $entry -is [array]) { return $false }
        $id = $entry.id
        if ($id -isnot [string] -or [string]::IsNullOrWhiteSpace($id) -or $id -cmatch '[\x00-\x1f\x7f]' -or !$seen.Add($id) -or
            $entry.active -isnot [bool] -or $entry.enabled -isnot [bool]) { return $false }
        if (!$entry.active) { continue }
        if (!$entry.enabled -or $entry.version -isnot [string] -or [string]::IsNullOrWhiteSpace($entry.version) -or
            $entry.version -cmatch '[\x00-\x1f\x7f]') { return $false }
        $expected[$id] = $entry.version
    }
    if ($expected.Count -ne $Public.mods.Count -or !$expected.ContainsKey('KingmakerMountedCombat') -or
        ![string]::Equals($expected['KingmakerMountedCombat'],$Version,[StringComparison]::Ordinal)) { return $false }
    for ($i = 0; $i -lt $Public.mods.Count; $i++) {
        $name = $Public.mods[$i]; $row = $Public.modVersions[$i]
        if ($name -isnot [string] -or !$expected.ContainsKey($name) -or $null -eq $row -or $row -is [array] -or
            $row.id -isnot [string] -or ![string]::Equals($row.id,$name,[StringComparison]::Ordinal) -or
            $row.version -isnot [string] -or ![string]::Equals($row.version,$expected[$name],[StringComparison]::Ordinal)) { return $false }
        [void]$expected.Remove($name)
    }
    return $expected.Count -eq 0
}
function Test-KmcVerdictObservation($Observation, $Game, [string]$Folder) {
    if (@($Observation.checks).Count -eq 0 -or @($Observation.checks | Where-Object { $null -eq $_ -or @($_.PSObject.Properties | Where-Object { $_.Name -cnotin @('at','file','call') }).Count -eq 0 }).Count -ne 0) { throw 'the contract names no check for it' }
    foreach ($check in @($Observation.checks)) {
        $record = $(if ($null -ne $check.PSObject.Properties['file']) { Read-KmcJson (Join-Path $Folder ([string]$check.file)) } else { $Game })
        $value = Read-KmcVerdictValue $record ([string]$check.at); $what = [string]$check.at
        if ($null -ne $check.PSObject.Properties['call']) { $value = & ([string]$check.call) $value }
        foreach ($rule in @($check.PSObject.Properties | Where-Object { $_.Name -cnotin @('at','file','call') })) {
            $held = switch -CaseSensitive ($rule.Name) {
                'is' { (ConvertTo-KmcVerdictText $value) -ceq (ConvertTo-KmcVerdictText $rule.Value) }
                'count' { $value -is [array] -and $value.Count -eq [int]$rule.Value }
                'least' { $value -is [array] -and $value.Count -ge [int]$rule.Value }
                'has' { $value -is [array] -and $value -ccontains $rule.Value }
                'once' { $value -is [array] -and @($value | Where-Object { $_ -ceq $rule.Value }).Count -eq 1 }
                'activeVersions' {
                    $loader = Read-KmcJson (Join-Path $Folder 'runtime-loader-inventory.json')
                    $rule.Value -is [bool] -and $rule.Value -and (Test-KmcVerdictVersions $value $loader.observations.modEntries $Game.productVersion)
                }
                'installedOrder' {
                    $loader = Read-KmcJson (Join-Path $Folder 'runtime-loader-inventory.json')
                    $rule.Value -is [bool] -and $rule.Value -and (Test-KmcCavalierInstalledOrder $loader.observations ([string]$Game.productVersion))
                }
                'like' { $value -is [string] -and $value -cmatch [string]$rule.Value }
                'above' { [double]$value -gt [double](Read-KmcVerdictValue $record ([string]$rule.Value)) }
                default { throw ('the contract knows no check "' + $rule.Name + '"') }
            }
            if (-not $held) { throw ($what + ' does not hold "' + $rule.Name + '"') }
        }
    }
}
function Assert-KmcVerdictObserved([string]$Runtime, [string]$Folder, $Game, $Started, [string]$Scratch) {
    $files = @('observer-request.json','observer-result.json' | ForEach-Object { Join-Path $Folder $_ }); foreach ($path in $files) { if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw ('the observer''s ' + (Split-Path -Leaf $path) + ' is missing') } }
    if ((Get-KmcSha256 $files[0]) -cne [string]$Game.observerRequestSha256 -or (Get-KmcSha256 $files[1]) -cne [string]$Game.observerResultSha256) { throw 'the record was composed from other observer files' }
    try {
        $null = & (Join-Path $Runtime 'Test-KmcObserverResult.ps1') -ObserverResultPath $files[1] -RequestPath (Join-Path $Folder 'runtime-request.json') -ObserverRequestPath $files[0] -GameResultPath $Scratch -ExpectedProcessId ([int]$Started.kingmakerProcessId) -NotBeforeUtc ([DateTimeOffset]$Started.startedAtUtc) -SourceArchivePath ([string]$Game.archiveMembers.sourcePath)
        if ((ConvertTo-Json -InputObject (Read-KmcJson $Scratch) -Depth 30 -Compress) -cne (ConvertTo-Json -InputObject $Game -Depth 30 -Compress)) { throw 'the observer''s files give another record than the preserved one' }
    } finally { if (Test-Path -LiteralPath $Scratch) { [IO.File]::Delete($Scratch) } }
}
if (-not $AskPath) { return }

$contract = [IO.File]::ReadAllText($ContractPath) | ConvertFrom-Json; $asked = [IO.File]::ReadAllText($AskPath) | ConvertFrom-Json
$answers = foreach ($ask in @($asked.runs)) {
    $run = [string]$ask.runId; $passed = New-Object 'System.Collections.Generic.List[string]'; $failed = New-Object 'System.Collections.Generic.List[string]'; $accepted = $false
    try {
        $folder = Join-Path (Join-Path $LabRoot 'runtime-evidence') $run; $requestPath = Join-Path $folder 'runtime-request.json'; $gamePath = Join-Path $folder 'runtime-game-result.json'
        $request = Read-KmcJson $requestPath; $game = Read-KmcJson $gamePath; $started = Read-KmcJson (Join-Path $folder 'orchestration.json'); $scenario = [string]$request.scenario
        if ($scenario -ceq 'cavalier-removal-absent') { Assert-KmcVerdictObserved $runtime $folder $game $started ($AnswerPath + '.observed.json') }
        else {
            if (@('observer-request.json','observer-result.json' | Where-Object { Test-Path -LiteralPath (Join-Path $folder $_) }).Count -ne 0) { throw 'the run holds a file of the removal observer, which did not watch it' }
            $null = & (Join-Path $runtime 'Test-RuntimeGameResult.ps1') -GameResultPath $gamePath -RequestPath $requestPath -FingerprintPath (Join-Path $Source 'planning\ENVIRONMENT-FINGERPRINT.json') -ExpectedProcessId ([int]$started.kingmakerProcessId) -NotBeforeUtc ([DateTimeOffset]$started.startedAtUtc) -RequirePass -PackagePath ([string]$asked.packagePath)
        }
        $null = & (Join-Path $runtime 'Test-RuntimeResult.ps1') -ResultPath (Join-Path $folder 'runtime-result.json') -RequestPath $requestPath -PackagePath ([string]$asked.packagePath)
        $accepted = $true
        $reader = switch -CaseSensitive ($scenario) {
            'cavalier-plan' { 'Assert-KmcCavalierPlanEvidence' }
            { $_ -cin @('cavalier-tactician-share','cavalier-tactician-swift') } { 'Assert-KmcCavalierTacticianEvidence' }
            'cavalier-tactician-life' { 'Assert-KmcCavalierTacticianLifeEvidence' }
            'cavalier-tactician-combat' { 'Assert-KmcCavalierTacticianCombatEvidence' }
            'cavalier-banner-aura' { 'Assert-KmcCavalierBannerEvidence' }
            'cavalier-banner-charge' { 'Assert-KmcCavalierBannerChargeEvidence' }
            default { '' }
        }
        if ($reader) { $names = & $reader $request $game.cavalierIsolatedCold -PassThru; foreach ($name in @($names)) { $passed.Add([string]$name) }; if ($passed.Count -eq 0) { $accepted = $false; $failed.Add('its reader asserted nothing') } }
        $route = if ($scenario -ceq 'cavalier-own-cold' -and $run -cmatch '^cav08-mark-cold-0[1-4]\z') { 'mark/reload' } elseif ($scenario -ceq 'cavalier-own-cold' -and $run -cmatch '^cav08-peace-cold-0[12]\z') { 'peace/reload' } elseif ($scenario -ceq 'cavalier-own-cold' -and $run -cmatch '^cav08-transfer-cold-0[12]\z') { 'transfer/reload' } else { $scenario }
        foreach ($observation in @($contract.observations | Where-Object { [string]$_.selection -ceq $route })) {
            try { Test-KmcVerdictObservation $observation $game $folder; $passed.Add([string]$observation.name) } catch { $failed.Add([string]$observation.name + ': ' + $_.Exception.Message) }
        }
    } catch { $accepted = $false; $passed.Clear(); $failed.Add($_.Exception.Message) }
    [ordered]@{ runId = $run; key = [string]$ask.key; accepted = $accepted; passed = $passed.ToArray(); failed = $failed.ToArray() }
}
[IO.File]::WriteAllText($AnswerPath, (ConvertTo-Json -InputObject ([ordered]@{ answers = @($answers) }) -Depth 6))
