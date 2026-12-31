[CmdletBinding()]
param([ValidateRange(1,8)][int]$Parallel=4)
# The older test scripts that had stopped working on their own material, each run to its last check. They went stale unseen because nothing that is run for an
# ordinary change selects them; this list is what selects them. Each must end with its own full number of passed checks: a script that stops early, or runs
# fewer checks than it did, fails here. Two more need a recording of the game. Where the recording is absent they must say so, and never pass.
$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
$rows=@(
    @('chunk7/Test-Chunk7RepeatedWorldProtocol.ps1','PASS=12 FAIL=0'),
    @('chunk7/Test-Chunk7AreaRestorePreflightAdapter.ps1','PASS=15 FAIL=0'),
    @('chunk7/Test-Chunk7ObservationLifetime.ps1','PASS=76 FAIL=0'),
    @('chunk7/Test-Chunk7NativeBootstrapEvidence.ps1','PASS=135 FAIL=0'),
    @('chunk7/Test-Chunk7PersistenceProtocol.ps1','PASS=107 FAIL=0'),
    @('chunk7/Test-Chunk7SaveBoundaryProtocol.ps1','PASS=2 FAIL=0'),
    @('chunk7/Test-Chunk7PersistenceCleanupAdapter.ps1','PASS=105 FAIL=0'),
    @('chunk7/Test-Chunk7NativeMoveCallback.ps1','TOTAL PASS 20 FAIL 0'),
    @('chunk7/Test-Chunk7SmallProtocol.ps1','PASS=59 FAIL=0'),
    @('chunk7/Test-Chunk7SixPairFailureExit.ps1','PASS=94 FAIL=0'),
    @('chunk7/Test-Chunk7ArchivePostLoadIdentity.ps1','PASS=16 FAIL=0'),
    @('chunk7/Test-Chunk7HostTerminalBoundary.ps1','PASS=50 FAIL=0'),
    @('chunk7/Test-Chunk7MatchedPool.ps1','PASS=88 FAIL=0'),
    @('chunk7/Test-Chunk7OwnerSeedCheckpointPreparation.ps1','PASS=39 FAIL=0'),
    @('chunk7/Test-Chunk7RepeatedWorldAdapter.ps1','PASS=76 FAIL=0'),
    @('chunk7/Test-Chunk7ProgressionObservers.ps1','PASS=24 FAIL=0'),
    @('chunk7/Test-Chunk7WorldCleanupAdapter.ps1','PASS=88 FAIL=0'),
    @('chunk7/Test-Chunk7AssistedColdAuthority.ps1','PASS=169 FAIL=0'),
    @('chunk7/Test-Chunk7AssistedColdProtocol.ps1','PASS=121 FAIL=0'),
    @('chunk7/Test-Chunk7AssistedFixtureAuthority.ps1','PASS=166 FAIL=0'),
    @('chunk7/Test-Chunk7AssistedAcquisitionConnection.ps1','PASS=275 FAIL=0'),
    @('chunk7/Test-RuntimeStartupTrace.ps1','STARTUP READER PASS=61 FAIL=0'),
    @('Test-OrdinaryAttackControls.ps1','PASS=42 FAIL=0'),
    @('Test-UmmLoaderContractChecks.ps1','PASS=25 FAIL=0 UNASSESSED=2 ERRORS=0'),
    # The earlier passes that this sprint retains (T04, T05, T08).
    @('Test-ChargeOwnershipContracts.ps1',''),
    @('chunk7/Test-Chunk7SixPairNativeOwnership.ps1',''),
    @('chunk7/Test-Chunk7SixPairArchiveAdapter.ps1',''),
    # Recordings: 2 is the answer without them, 0 with them.
    @('Test-Finalize2UpgradeReaders.ps1','PASS=92 FAIL=0','recording'),
    @('Test-Chunk6aEligibilityEvidence.ps1','','recording'))
$host51=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$waiting=[Collections.Generic.Queue[object]]::new();foreach($row in $rows){$waiting.Enqueue($row)}
$running=[Collections.Generic.List[object]]::new();$pass=0;$fail=0;$missing=0
while($waiting.Count-ne0-or$running.Count-ne0){
    while($waiting.Count-ne0-and$running.Count-lt$Parallel){
        $row=$waiting.Dequeue();$path=Join-Path $PSScriptRoot $row[0]
        if(-not(Test-Path -LiteralPath $path -PathType Leaf)){throw "A listed script is gone: $($row[0])"}
        $start=[Diagnostics.ProcessStartInfo]::new($host51,('-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "'+$path+'"'))
        $start.UseShellExecute=$false;$start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true;$start.CreateNoWindow=$true
        # Windows PowerShell finds its own modules only without the module path of the newer one.
        [void]$start.EnvironmentVariables.Remove('PSModulePath')
        $process=[Diagnostics.Process]::Start($start);$process.PriorityClass='BelowNormal'
        $running.Add(@{row=$row;process=$process;out=$process.StandardOutput.ReadToEndAsync();err=$process.StandardError.ReadToEndAsync()})
    }
    $ended=@($running|Where-Object{$_.process.HasExited});if($ended.Count-eq0){Start-Sleep -Milliseconds 200;continue}
    foreach($each in $ended){
        [void]$running.Remove($each);$row=$each.row;$text=$each.out.GetAwaiter().GetResult();$errors=$each.err.GetAwaiter().GetResult();$code=$each.process.ExitCode
        $counted=$row[1]-eq''-or$text.Contains($row[1]);$recording=$row.Count-eq3
        if($recording-and$code-eq2-and$counted-and$text.Contains('MISSING INPUT: the recorded run ')-and-not[regex]::IsMatch($text,'FAIL=[1-9]')){
            $missing++;Write-Output ('NOT RUN '+$row[0]+': '+@($text-split"\r?\n"|Where-Object{$_-match'MISSING INPUT'})[0]);continue
        }
        if($code-eq0-and$counted){$pass++;Write-Output ('PASS '+$row[0]+' '+$row[1])}
        else{$fail++;Write-Output ('FAIL '+$row[0]+" exit=$code, expected '"+$row[1]+"'");Write-Output (@(($text+$errors)-split"\r?\n"|Where-Object{$_}|Select-Object -Last 8)-join[Environment]::NewLine)}
    }
}
Write-Output ("REPAIRED HARNESSES PASS=$pass FAIL=$fail NOT RUN=$missing of $($rows.Count); offline only, no game was started.")
if($fail-ne0-or$pass+$missing-ne$rows.Count){exit 1};exit 0
