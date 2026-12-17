[CmdletBinding()]
param([string]$LauncherPath = (Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))

# Read a frozen launcher without running its preflight or touching Steam, saves or the workflow ledger.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$path = (Get-Item -LiteralPath $LauncherPath).FullName
$tokens = $null
$parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($path, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw 'The launcher must parse before checking offline-cloud admission.' }

$message = '-BootstrapOfflineCloudEvidence is restricted to the no-save mod-load-smoke scenario.'
$guards = @($ast.EndBlock.Statements | Where-Object {
    $_ -is [Management.Automation.Language.IfStatementAst] -and $_.Clauses.Count -eq 1 -and !$_.ElseClause -and
    $_.Clauses[0].Item2.Statements.Count -eq 1 -and $_.Clauses[0].Item2.Statements[0] -is [Management.Automation.Language.ThrowStatementAst] -and
    $_.Clauses[0].Item2.Statements[0].Extent.Text -ceq ("throw '" + $message + "'")
})
if ($guards.Count -ne 1) { throw 'Expected one top-level guard with the exact bootstrap rejection.' }
$source = $ast.Extent.Text
foreach ($boundary in @('Request-KmcWorkflowAdmission','Assert-KmcSteamSafety $SteamPath')) {
    if ($source.IndexOf($boundary, [StringComparison]::Ordinal) -lt $guards[0].Extent.EndOffset) {
        throw "The bootstrap guard must precede $boundary."
    }
}
$predicate = [scriptblock]::Create($guards[0].Clauses[0].Item1.Extent.Text)
$predicate.CheckRestrictedLanguage([string[]]@(), [string[]]@('BootstrapOfflineCloudEvidence','Scenario'), $false)
$sets = @((Get-Command $path).Parameters['Scenario'].Attributes | Where-Object { $_ -is [Management.Automation.ValidateSetAttribute] })
if ($sets.Count -ne 1 -or $sets[0].ValidValues -cnotcontains 'mod-load-smoke' -or $sets[0].ValidValues.Count -lt 2) {
    throw 'Missing the launcher scenario set or its mod-load control.'
}
foreach ($Scenario in $sets[0].ValidValues) {
    foreach ($BootstrapOfflineCloudEvidence in @($false,$true)) {
        $observed = & $predicate
        $expected = $BootstrapOfflineCloudEvidence -and $Scenario -cne 'mod-load-smoke'
        if ($observed -isnot [bool] -or $observed -ne $expected) {
            throw "Unexpected bootstrap rejection for $Scenario with switch $BootstrapOfflineCloudEvidence."
        }
    }
}

# Retain the strict Steam checks at the WhatIf, live preflight and postflight call sites.
if (!$source.Contains('if($BootstrapOfflineCloudEvidence){[void](Assert-KmcSteamSafety $SteamPath -AllowMissingCurrentSessionCloudState)}') -or
    !$source.Contains('Assert-KmcSteamSafety $SteamPath -AllowMissingCurrentSessionCloudState:$BootstrapOfflineCloudEvidence') -or
    !$source.Contains('try{if($processExited){[void](Assert-KmcSteamSafety $SteamPath)}}') -or
    [regex]::Matches($source, 'Assert-KmcSteamSafety \$SteamPath').Count -ne 3) {
    throw 'Unexpected Steam-safety call scope or postflight.'
}
Write-Host ("PASS offline-cloud guard for {0} declared scenarios with the switch off and on, and all three Steam checks." -f $sets[0].ValidValues.Count)
