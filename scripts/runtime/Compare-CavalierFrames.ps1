[CmdletBinding()]
param([Parameter(Mandatory = $true)][string[]]$RunFolders, [Parameter(Mandatory = $true)][string]$Output, [switch]$Stack)
# Compares recorded windows of two builds: the folders of the runs in the order of their launches, A B A B A B. Every run is judged again by its plan's own readers, then all of them
# together by Assert-KmcFramesMatched; one that fails stops the comparison, and none is left out or replaced here. Starts no game. Writes into a new folder: runs.json with the numbers
# of each run and the median and spread of each side, and two CSVs per run for other tools: all frames, and the long ones from the same intervals. It gives no verdict on speed.
# Stack: the runs of frames-stack instead, one build by itself (A, cav08) and beside the machine's mods (B, cav07), launched A B B A A B. What differs there is the whole list of mods:
# the numbers can say that long frames follow the list, never which mod makes them, and nothing about a change inside Mounted Combat.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
foreach ($part in 'RuntimeHarness.Common.ps1','RuntimeArtifactManifestEvidence.ps1','CavalierCombatFixture.ps1') { . (Join-Path $PSScriptRoot $part) }
. (Join-Path $PSScriptRoot 'cavalier-plans/Frames.ps1')
$entries = @(foreach ($folder in $RunFolders) {
    $folder = (Resolve-Path -LiteralPath $folder).ProviderPath
    $request = Read-KmcJson (Join-Path $folder 'runtime-request.json'); $game = Read-KmcJson (Join-Path $folder 'runtime-game-result.json'); $verdict = Read-KmcJson (Join-Path $folder 'runtime-result.json')
    if (-not (Test-KmcFrameRun ([string]$request.runId))) { throw "$folder holds no recorded run." }
    $gameHash = Get-KmcSha256 (Join-Path $folder 'runtime-game-result.json'); $times = @(Assert-KmcFrameVerdict $request $game $verdict $gameHash)
    $receipt = Join-Path $folder $script:KmcFrameReceipt; if (-not (Test-Path -LiteralPath $receipt -PathType Leaf)) { throw "$folder has no receipt: its launcher did not finish the last checks." }
    Assert-KmcFrameReceipt (Read-KmcJson $receipt) $request (Get-KmcSha256 (Join-Path $folder 'runtime-result.json')) $gameHash (Get-KmcSha256 (Join-Path $folder 'runtime-artifacts.json'))
    $request.evidenceRoot = $folder; [void](Assert-KmcCavalierPlanEvidence $request $game.cavalierIsolatedCold -Game $game -PassThru)
    $plan = ConvertFrom-Json -InputObject ([string]$request.cavalierPlan.text); $steps = @($game.cavalierIsolatedCold.combatFixture.plan.steps); $row = @($steps | Where-Object { $_.id -ceq 'window' })[0]
    $file = Read-KmcFrames (Join-Path $folder 'cavalier-frames.csv') $request $row.result ([string]$row.result.workload) ([double]@($plan.steps | Where-Object { $_.id -ceq 'window' })[0].seconds)
    [pscustomobject]@{ file = $file; row = $row; platform = Get-KmcFramePlatform $game; started = $times[0]; ended = $times[1] }
})
Assert-KmcFramesMatched $entries -Stack:$Stack
$Output = [IO.Path]::GetFullPath($Output); if (Test-Path -LiteralPath $Output) { throw "$Output exists." }
[void](New-Item -ItemType Directory -Path $Output)
$told = @{ A = 0; B = 0 }
$runs = @(for ($i = 0; $i -lt $entries.Count; $i++) {
    $e = $entries[$i]; $side = $(if (-not $Stack) { @('A','B')[$i % 2] } elseif ((Get-KmcStackSide $e.file.Identity.run) -ceq 'alone') { 'A' } else { 'B' }); $told[$side]++; $label = $side + $told[$side]
    Export-KmcFrames $e.file (Join-Path $Output "$label.csv"); Export-KmcLongFrames $e.file (Join-Path $Output "$label-long.csv")
    [pscustomobject]@{ label = $label; run = $e.file.Identity.run; commit = $e.file.Identity.commit; dll = $e.file.Identity.dll; mvid = $e.file.Identity.mvid; frameFile = $e.row.result.file.sha256; mods = @($e.row.result.conditions.mods); actors = @($e.row.result.conditions.actors); units = $e.row.result.conditions.units; buffs = @($e.row.result.conditions.buffs)
        pairTicks = $e.row.result.pairTicks; camera = $e.row.result.camera; numbers = Measure-KmcFrames $e.file }
})
$sides = [ordered]@{}
foreach ($name in Get-KmcPlanNames $runs[0].numbers) {
    $both = [ordered]@{}
    foreach ($side in 'A','B') { $values = @($runs | Where-Object { $_.label[0] -ceq $side } | ForEach-Object { $_.numbers.$name }); if (@($values | Where-Object { $null -eq $_ -or $_ -is [string] }).Count) { $both[$side] = $null; continue }
        $sorted = @($values | Sort-Object); $n = $sorted.Count; $both[$side] = [ordered]@{ median = ($sorted[[int][Math]::Floor(($n - 1) / 2)] + $sorted[[int][Math]::Floor($n / 2)]) / 2; low = $sorted[0]; high = $sorted[-1] } }
    $sides[$name] = $both
}
[IO.File]::WriteAllText((Join-Path $Output 'runs.json'), (ConvertTo-Json -Depth 8 -InputObject ([ordered]@{ platform = $entries[0].platform; conditions = $entries[0].row.result.conditions; camera = $entries[0].row.result.camera; route = Get-KmcPlanField $entries[0].row.result 'route'; runs = $runs; sides = $sides })))
foreach ($name in 'median_ms','p95_ms','p99_ms','max_ms','gt33.3_per_min','gt50_per_min','gt100_per_min','collections','product_us') {
    '{0,-16} {1}' -f $name, (@($runs | ForEach-Object { $v = $_.numbers.$name; $_.label + ' ' + $(if ($null -eq $v) { 'unknown' } else { [Math]::Round($v, 2) }) }) -join '   ') }
Write-Output "Written to $Output"
