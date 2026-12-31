[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Focused selection for a mount's own Pounce in its rider's charge (PR 179): one name for the review controller, whose gate takes a single script and keeps
# its output. The checks do not depend on each other and run side by side, each in its own Windows PowerShell; each one's whole output is printed, then one
# line for each. The whole plan suite (Test-CavalierPlan.ps1) is not among them and is run by itself.
$ErrorActionPreference = 'Stop'; $limit = 4
# The harness of the attack path compiles the product's own command and is by far the longest, so it starts first.
$checks = 'Test-MountedAlpha2AttackPathHarness.ps1','Test-MarkerOwnershipContracts.ps1','Test-MountedPounceStart.ps1','Test-MountedPounceReader.ps1','Test-CompanionAttackReader.ps1','Test-ChargeUseReader.ps1','Test-ChargeReachReader.ps1','Test-PlanStepUnits.ps1','Test-ChosenCompanionReader.ps1',
    'Test-MountedRiderFullAttack.ps1','Test-OpeningChargeCallbacks.ps1','Test-CavalierPlanTraceBinding.ps1','Test-ChargeInteractionNativeBindings.ps1','Test-MmrAttackOrdersNativeContract.ps1'
$product = Join-Path (Split-Path $PSScriptRoot -Parent) "bin/$Configuration/KingmakerMountedCombat.dll"
function Get-Hash256([string]$Path) { $sha = [Security.Cryptography.SHA256]::Create(); try { $file = [IO.File]::OpenRead($Path); try { return ([BitConverter]::ToString($sha.ComputeHash($file)) -replace '-', '').ToLowerInvariant() } finally { $file.Dispose() } } finally { $sha.Dispose() } }
$built = Get-Hash256 $product; $waiting = New-Object Collections.Queue; $running = @(); $results = @{}
foreach ($check in $checks) { if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $check) -PathType Leaf)) { throw "Missing check $check." }; $waiting.Enqueue($check) }
while ($waiting.Count -or $running.Count) {
    while ($waiting.Count -and $running.Count -lt $limit) {
        $name = $waiting.Dequeue(); $info = New-Object Diagnostics.ProcessStartInfo
        $info.FileName = Join-Path $env:SystemRoot 'System32/WindowsPowerShell/v1.0/powershell.exe'; $info.UseShellExecute = $false; $info.RedirectStandardOutput = $true; $info.RedirectStandardError = $true
        $info.Arguments = '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + (Join-Path $PSScriptRoot $name) + '"'; $info.WorkingDirectory = Split-Path $PSScriptRoot -Parent
        # A PowerShell 7 parent leaves its own module folders there, and 5.1 then lacks its own commands.
        [void]$info.EnvironmentVariables.Remove('PSModulePath')
        $process = [Diagnostics.Process]::Start($info); $running += [pscustomobject]@{ name = $name; process = $process; out = $process.StandardOutput.ReadToEndAsync(); err = $process.StandardError.ReadToEndAsync(); clock = [Diagnostics.Stopwatch]::StartNew() }
    }
    Start-Sleep -Milliseconds 100
    foreach ($one in @($running | Where-Object { $_.process.HasExited })) {
        $one.process.WaitForExit(); $results[$one.name] = [pscustomobject]@{ code = $one.process.ExitCode; seconds = [Math]::Round($one.clock.Elapsed.TotalSeconds) }
        Write-Host ('==== ' + $one.name); Write-Host $one.out.Result; if ($one.err.Result) { Write-Host $one.err.Result }
    }
    $running = @($running | Where-Object { -not $results.ContainsKey($_.name) })
}
Write-Host '==== Mounted Pounce selection'
foreach ($check in $checks) { Write-Host ("{0} {1} exit {2}, {3} s" -f $(if ($results[$check].code -eq 0) { 'PASS' } else { 'FAIL' }), $check, $results[$check].code, $results[$check].seconds) }
$failed = @($checks | Where-Object { $results[$_].code -ne 0 })
if ((Get-Hash256 $product) -cne $built) { throw 'The built product changed during the checks.' }
Write-Host "Product $built. Checks $($checks.Count), failed $($failed.Count)."
if ($failed.Count) { throw "Failed: $($failed -join ', ')" }
