[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [ValidateSet('LiegeFoot')][string]$Reader = 'LiegeFoot')
# The offline worlds and altered records of ONE plan reader, by themselves. The default Test-CavalierPlan.ps1 plays every plan and takes longer than an
# ordinary check may; its -EngineContracts leaves these readers out. This takes the same helpers and the same case file from there and changes none of them.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$clock = [Diagnostics.Stopwatch]::StartNew()
function Get-Parsed([string]$Path) {
    $tokens = $null; $errors = $null; $tree = [Management.Automation.Language.Parser]::ParseFile($Path, [ref]$tokens, [ref]$errors)
    if (@($errors).Count) { throw ('Not readable: ' + $Path) }; return $tree
}
$whole = Get-Parsed (Join-Path $PSScriptRoot 'Test-CavalierPlan.ps1')
$here = "'" + $PSScriptRoot.Replace("'", "''") + "'"
# Its opening lines, to the one that loads the built mod and compiles the offline worlds.
$opening = @($whole.EndBlock.Statements); $last = 0..($opening.Count - 1) | Where-Object { $opening[$_].Extent.Text -clike '*Load-CavalierProbe.ps1*' } | Select-Object -First 1
if ($null -eq $last) { throw 'Test-CavalierPlan.ps1 no longer loads the probe in its opening lines.' }
foreach ($statement in $opening[0..$last]) { if ($statement.Extent.Text -cnotlike '*Start-CavalierGate.ps1*') { . ([scriptblock]::Create($statement.Extent.Text.Replace('$PSScriptRoot', $here))) } }
# The functions the case file uses, from that script and from the two case files before it.
foreach ($file in 'Test-CavalierPlan.ps1','cavalier/Test-LiegePlan.ps1','cavalier/Test-LiegeRidingPlans.ps1') {
    foreach ($function in (Get-Parsed (Join-Path $PSScriptRoot $file)).FindAll({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] }, $false)) { . ([scriptblock]::Create($function.Extent.Text)) }
}
$script:pass = 0; $script:fail = 0
. (Join-Path $PSScriptRoot 'cavalier/Test-LiegeFootPlan.ps1')
Write-Output ("  Cavalier plan reader $Reader`: PASS=$($script:pass) FAIL=$($script:fail) in $([int]$clock.Elapsed.TotalSeconds) s; offline checks only")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
