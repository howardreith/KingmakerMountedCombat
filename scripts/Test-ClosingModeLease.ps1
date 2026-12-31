[CmdletBinding()]
param()
# The combat mode the loading run of a closing save borrows (RuntimeAutomationHost.ClosingSave.cs) through the game's own reading of its settings, which forgets it: with
# either preference, for either kind of fight, and for no other run. The production members and the whole of NativeModeTransitionProbe are compiled as they are, except
# for the probe's identity checks of the game's own assembly, which fakes cannot meet. Then the refresh handling is taken out, and the same test has to fail. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')); . (Join-Path $repo 'scripts/runtime/RuntimeHarness.Common.ps1')
$vs = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$compiler = @(& $vs -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/Roslyn/csc.exe') | Select-Object -First 1
if (-not $compiler) { throw 'Roslyn csc.exe was not found through vswhere.' }
function Get-Member([string]$Text, [string]$Signature) {
    $a = $Text.IndexOf($Signature, [StringComparison]::Ordinal); if ($a -lt 0 -or $Text.IndexOf($Signature, $a + 1, [StringComparison]::Ordinal) -ge 0) { throw "Not one production member '$Signature'." }
    $open = $Text.IndexOf('{', $a); $semi = $Text.IndexOf(';', $a); $arrow = $Text.IndexOf('=>', $a); if ($arrow -ge 0 -and $arrow -lt $open -and $semi -lt $open) { return $Text.Substring($a, $semi + 1 - $a) }
    $depth = 1; $z = $open + 1; while ($depth -and $z -lt $Text.Length) { if ($Text[$z] -ceq '{') { $depth++ } elseif ($Text[$z] -ceq '}') { $depth-- }; $z++ }
    return $Text.Substring($a, $z - $a)
}
$diagnostics = Join-Path $repo 'src/KingmakerMountedCombat/Diagnostics'
function Read-Source([string]$Name) { return [IO.File]::ReadAllText((Join-Path $diagnostics $Name)) }
$closing = Read-Source 'RuntimeAutomationHost.ClosingSave.cs'
$members = @((Get-Member $closing 'private bool ClosingReload =>'), (Get-Member $closing 'private void ClosingUnwitness()'), (Get-Member $closing 'private void ClosingLend()'), (Get-Member $closing 'private bool ClosingRefreshed()'),
    (Get-Member $closing 'private void ClosingReturn()'), (Get-Member (Read-Source 'RuntimeAutomationHost.CavalierPlan.cs') 'private JObject PlanEndMode()'), (Get-Member (Read-Source 'RuntimeAutomationHost.CavalierTacticianCombat.cs') 'private static bool TurnModeRestored('),
    (Get-Member (Read-Source 'RuntimeAutomationHost.cs') 'internal static void ReapplyDeclaredPersistenceMode()')) -join "`n"
$probe = Get-Member (Read-Source 'NativeModeTransitionProbe.cs') 'internal sealed class NativeModeTransitionProbe'
foreach ($check in 'assembly.ManifestModule.ModuleVersionId != ExpectedKingmakerMvid', 'cachedField.MetadataToken != ExpectedCachedFieldToken', 'callbackMethod.MetadataToken != ExpectedInvokeCallbackToken') {
    if ($probe.Split(@($check), [StringSplitOptions]::None).Count -ne 2) { throw "The probe no longer checks '$check' once." }; $probe = $probe.Replace($check, 'false')
}
$template = [IO.File]::ReadAllText((Join-Path $repo 'tests/ClosingSave/ClosingModeLeaseTemplate.cs')); $json = @(Get-ChildItem (Join-Path $repo 'bin/Release'), (Join-Path $repo 'packages') -Filter Newtonsoft.Json.dll -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1)
if (-not $json.Count) { $json = @(Get-Item (Join-Path ([string](Read-KmcJson (Join-Path (Get-KmcLabRoot) 'environment-intake.json')).requestedLayout.kingmakerInstallDir) 'Kingmaker_Data/Managed/Newtonsoft.Json.dll')) }
$work = Join-Path (Get-KmcLabRoot) ('analysis-cache/closing-mode-lease/' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($work)
try {
    Copy-Item -LiteralPath $json[0].FullName -Destination $work
    $call = 'if (host != null && !host.completed && host.ClosingReload)'; if ($members.Split(@($call), [StringSplitOptions]::None).Count -ne 2) { throw 'The refresh handling of the closing load is not where it was.' }
    foreach ($case in @(@('as-written', $members), @('without-it', $members.Replace($call, 'if (false)')))) {
        $source = Join-Path $work "$($case[0]).cs"; $program = Join-Path $work "$($case[0]).exe"; [IO.File]::WriteAllText($source, $template.Replace('/*PROBE*/', $probe).Replace('/*MEMBERS*/', $case[1]))
        $said = & $compiler /nologo /langversion:7.3 /nowarn:0162,0649,0414 "/r:$(Join-Path $work 'Newtonsoft.Json.dll')" "/out:$program" $source; if ($LASTEXITCODE) { throw "The test did not compile: $($said -join ' | ')" }
        $out = @(& $program); $code = $LASTEXITCODE
        if ($case[0] -ceq 'as-written') { $out; if ($code) { exit 1 } }
        elseif (-not $code -or -not @($out | Where-Object { $_ -like 'FAIL cold-turns, prefers real time*outlives*' }).Count -or -not @($out | Where-Object { $_ -like 'FAIL cold-paused, prefers turns*outlives*' }).Count) { Write-Output 'FAIL the test does not notice that the refresh handling is missing'; exit 1 }
        else { "PASS without the refresh handling the same test fails, $(@($out | Where-Object { $_ -like 'FAIL *' }).Count) cases" }
    }
} finally { Remove-Item -LiteralPath $work -Recurse -Force }
