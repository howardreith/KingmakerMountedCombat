[CmdletBinding()]
param(
    [string]$EvidenceRoot = 'C:\Dev\KingmakerMountedCombatLab\runtime-evidence',
    [string]$BaselineCommit = '8a37f976'
)
# Read-only replay of the intact game-PASS Sprint 02 strike receipts through the Challenge fixture reader
# (Assert-KmcCavalierCombatFixtureEvidence) of the baseline commit (the readers before the Sprint 03B Banner term, extracted from git
# into a temporary directory) and of this working tree. Each receipt's runtime-request.json and runtime-game-result.json are only read.
# Prints one line per receipt with both verdicts; exits 1 if any verdict differs, a receipt is missing or a reader cannot load.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$receipts = @('cav02-strike-base-01','cav02-strike-company-01','cav02-strike-dual-01','cav02-strike-foot-01','cav02-strike-foot-02',
    'cav02-strike-high-01','cav02-strike-horse-01','cav02-strike-low-01','cav02-strike-miss-01','cav02-strike-pounce-01',
    'cav02-strike-ranger-07','cav02-strike-rider-02','cav02-strike-save-01','cav02-strike-save-02','cav02-strike-save-03',
    'cav02-strike-save-04','cav02-strike-save-05','cav02-strike-stop-01')
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$baseline = Join-Path ([IO.Path]::GetTempPath()) ('kmc-strike-replay-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $baseline | Out-Null
try {
    $archive = Join-Path $baseline 'scripts.tar'
    & git -C $repoRoot archive --format=tar -o $archive $BaselineCommit scripts
    if ($LASTEXITCODE -ne 0) { throw "git archive of $BaselineCommit failed" }
    & (Join-Path $env:SystemRoot 'System32\tar.exe') -x -f $archive -C $baseline
    if ($LASTEXITCODE -ne 0) { throw 'Baseline extraction failed' }
    $runner = {
        param([string]$Scripts, [string]$Root, [string[]]$Ids)
        $ErrorActionPreference = 'Stop'
        Set-StrictMode -Version Latest
        . (Join-Path $Scripts 'runtime/RuntimeHarness.Common.ps1')
        . (Join-Path $Scripts 'runtime/CavalierCombatFixture.ps1')
        foreach ($id in $Ids) {
            $dir = Join-Path $Root $id
            $game = [IO.File]::ReadAllText((Join-Path $dir 'runtime-game-result.json')) | ConvertFrom-Json
            $request = [IO.File]::ReadAllText((Join-Path $dir 'runtime-request.json')) | ConvertFrom-Json
            if ([string]$game.status -cne 'PASS') { "$id`tGAME-NOT-PASS"; continue }
            try { Assert-KmcCavalierCombatFixtureEvidence $request $game.cavalierIsolatedCold; "$id`tPASS" }
            catch { $m = $_.Exception.Message; "$id`tFAIL " + $m.Substring(0, [Math]::Min(120, $m.Length)) }
        }
    }
    function Invoke-Replay([string]$Scripts) {
        $ps = [PowerShell]::Create()
        try {
            $null = $ps.AddScript($runner.ToString()).AddArgument($Scripts).AddArgument($EvidenceRoot).AddArgument($receipts)
            $out = @($ps.Invoke() | ForEach-Object { [string]$_ })
            if ($out.Count -ne $receipts.Count) { throw ('Reader load failed: ' + ($ps.Streams.Error | Select-Object -First 1)) }
            return ,$out
        } finally { $ps.Dispose() }
    }
    foreach ($id in $receipts) { foreach ($leaf in 'runtime-game-result.json','runtime-request.json') { if (-not (Test-Path -LiteralPath (Join-Path (Join-Path $EvidenceRoot $id) $leaf))) { throw "Missing $id\$leaf" } } }
    $old = Invoke-Replay (Join-Path $baseline 'scripts')
    $new = Invoke-Replay (Join-Path $repoRoot 'scripts')
    $differ = 0
    for ($i = 0; $i -lt $receipts.Count; $i++) {
        $o = ($old[$i] -split "`t", 2)[1]; $n = ($new[$i] -split "`t", 2)[1]
        $same = $o -ceq $n
        if (!$same) { $differ++ }
        Write-Output ("{0}`t{1}`t{2}`t{3}" -f $receipts[$i], $(if ($same) { 'SAME' } else { 'DIFFERENT' }), $o, $n)
    }
    Write-Output ("REPLAY receipts=$($receipts.Count) different=$differ baseline=$BaselineCommit head=" + (& git -C $repoRoot rev-parse --short=8 HEAD))
    if ($differ -ne 0) { exit 1 }
} finally {
    Remove-Item -LiteralPath $baseline -Recurse -Force -ErrorAction SilentlyContinue
}
