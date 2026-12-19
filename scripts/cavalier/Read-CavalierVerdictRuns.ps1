# Sprint 08C: what the candidate's own readers assert about runs that are already recorded. Started by CavalierVerdict.ps1 as a process of its
# own, because the readers are those of the candidate's source (-Source, a checkout of its commit two folders below the lab), not of this tree.
# It reads the runs' evidence, writes one answer file and starts nothing.
#
# For each run: the candidate's reader of the game record and its reader of the launcher's record must accept the whole evidence again. Then the
# names of the assertions that passed are listed: a plan's and a Tactician or Banner run's own, else the named observations of the contract,
# which look at single values of a record that its reader has just accepted.
[CmdletBinding()]
param([Parameter(Mandatory = $true)][string]$Source, [Parameter(Mandatory = $true)][string]$LabRoot, [Parameter(Mandatory = $true)][string]$ContractPath,
    [Parameter(Mandatory = $true)][string]$AskPath, [Parameter(Mandatory = $true)][string]$AnswerPath)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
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
function Test-KmcVerdictObservation($Observation, $Game, [string]$Folder) {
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
                'like' { $value -is [string] -and $value -cmatch [string]$rule.Value }
                'above' { [double]$value -gt [double](Read-KmcVerdictValue $record ([string]$rule.Value)) }
                default { throw ('the contract knows no check "' + $rule.Name + '"') }
            }
            if (-not $held) { throw ($what + ' does not hold "' + $rule.Name + '"') }
        }
    }
}

$contract = [IO.File]::ReadAllText($ContractPath) | ConvertFrom-Json; $asked = [IO.File]::ReadAllText($AskPath) | ConvertFrom-Json
$answers = foreach ($ask in @($asked.runs)) {
    $run = [string]$ask.runId; $passed = New-Object 'System.Collections.Generic.List[string]'; $failed = New-Object 'System.Collections.Generic.List[string]'; $accepted = $false
    try {
        $folder = Join-Path (Join-Path $LabRoot 'runtime-evidence') $run; $requestPath = Join-Path $folder 'runtime-request.json'; $gamePath = Join-Path $folder 'runtime-game-result.json'
        $request = Read-KmcJson $requestPath; $game = Read-KmcJson $gamePath; $started = Read-KmcJson (Join-Path $folder 'orchestration.json'); $scenario = [string]$request.scenario
        # The start without the mod has no game record of the mod's own: its observer's record is judged with the launcher's.
        if (-not (Test-Path -LiteralPath (Join-Path $folder 'observer-result.json'))) {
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
        foreach ($observation in @($contract.observations | Where-Object { [string]$_.selection -ceq $scenario })) {
            try { Test-KmcVerdictObservation $observation $game $folder; $passed.Add([string]$observation.name) } catch { $failed.Add([string]$observation.name + ': ' + $_.Exception.Message) }
        }
    } catch { $accepted = $false; $passed.Clear(); $failed.Add($_.Exception.Message) }
    [ordered]@{ runId = $run; key = [string]$ask.key; accepted = $accepted; passed = $passed.ToArray(); failed = $failed.ToArray() }
}
[IO.File]::WriteAllText($AnswerPath, (ConvertTo-Json -InputObject ([ordered]@{ answers = @($answers) }) -Depth 6))
