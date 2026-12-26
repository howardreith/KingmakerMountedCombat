[CmdletBinding()]
param([Parameter(Mandatory = $true)][string]$RunFolder, [string]$SessionLog)
# Reads one recorded native plan run again with this checkout's readers: the general plan checks, the native control counts and the plan's own cases.
# It starts no game and writes nothing. -SessionLog is a copy of the game's mod log (UnityModManager/Log.txt) of that run, for a plan that reads it.
# This is not the launcher's whole verdict: identity, restoration and artifacts of the run stay with Test-RuntimeGameResult.ps1.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
foreach ($part in 'RuntimeHarness.Common.ps1','RuntimeArtifactManifestEvidence.ps1','CavalierCombatFixture.ps1') { . (Join-Path $PSScriptRoot $part) }
$folder = (Resolve-Path -LiteralPath $RunFolder).ProviderPath
$request = Read-KmcJson (Join-Path $folder 'runtime-request.json'); $game = Read-KmcJson (Join-Path $folder 'runtime-game-result.json')
if ([string]$request.scenario -cne 'cavalier-plan') { throw 'This run is no native plan run.' }
$request.evidenceRoot = $folder
if ($SessionLog) { $request | Add-Member -NotePropertyName sessionLog -NotePropertyValue (Resolve-Path -LiteralPath $SessionLog).ProviderPath }
Write-Output "$($request.runId): game status $($game.status), commit $($game.commit), DLL $($game.dllSha256)"
try { $passed = Assert-KmcCavalierPlanEvidence $request $game.cavalierIsolatedCold -Game $game -PassThru }
catch {
    $text = $_.Exception.Message; $at = $text.IndexOf(': ')
    if ($at -lt 0 -or -not $text.StartsWith('Native plan evidence failed')) { Write-Output "  FAIL $text" } else { foreach ($line in $text.Substring($at + 2) -split ' \|\| ') { Write-Output "  FAIL $line" } }
    exit 1
}
foreach ($line in $passed) { Write-Output "  PASS $line" }
