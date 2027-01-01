[CmdletBinding()]
param([ValidateRange(1,8)][int]$Parallel=4,[ValidateSet('Debug','Release')][string]$Configuration='Release')
# The older test scripts that had stopped working on their own material, each run to its last check. They went stale unseen because nothing that is run for an
# ordinary change selects them; this list is what selects them. Each row names the script's own closing line and the number of checks it must report: a script
# that stops early, says nothing, or runs fewer checks than it did, fails here whatever its exit code. Two need a recording of the game. Where the recording is
# absent they must say so, and never pass.
$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
# script; the words of its closing line; its number of checks. atLeast: the number depends on what is on this machine, and this many need nothing from it.
# without: the script needs a recording, and this is its number of checks when the recording is absent.
$rows=@(
    # The reviewed recovery after a remote desktop (K07): the recovery scripts themselves, each call a process of its own. First, because it takes longest. Each check is shown.
    @{script='Test-ReviewedScreenRecovery.ps1';line='REVIEWED SCREEN RECOVERY';checks=57;show=$true}
    @{script='chunk7/Test-Chunk7RepeatedWorldProtocol.ps1';line='REPEATED WORLD RUNNER/COMPLETION';checks=12}
    @{script='chunk7/Test-Chunk7AreaRestorePreflightAdapter.ps1';line='AREA RESTORE PREFLIGHT ADAPTER';checks=15}
    @{script='chunk7/Test-Chunk7OwnedAreaAutosaveBoundary.ps1';line='OWNED AREA BOUNDARY';checks=46}
    @{script='chunk7/Test-Chunk7ObservationLifetime.ps1';line='OBSERVATION LIFETIME';checks=76}
    @{script='chunk7/Test-Chunk7NativeBootstrapEvidence.ps1';line='TOTAL';checks=135}
    @{script='chunk7/Test-Chunk7PersistenceProtocol.ps1';line='CHUNK7 PERSISTENCE PROTOCOL';checks=107}
    @{script='chunk7/Test-Chunk7SaveBoundaryProtocol.ps1';line='SAVE BOUNDARY RUNNER PARAMETER';checks=2}
    @{script='chunk7/Test-Chunk7PersistenceCleanupAdapter.ps1';line='CHUNK7 PERSISTENCE CLEANUP ADAPTER';checks=105}
    @{script='chunk7/Test-Chunk7NativeMoveCallback.ps1';line='TOTAL';checks=20}
    @{script='chunk7/Test-Chunk7SmallProtocol.ps1';line='TOTAL';checks=59}
    @{script='chunk7/Test-Chunk7SixPairFailureExit.ps1';line='SIX-PAIR FAILURE EXIT';checks=94}
    @{script='chunk7/Test-Chunk7ArchivePostLoadIdentity.ps1';line='ARCHIVE POSTLOAD IDENTITY';checks=16}
    @{script='chunk7/Test-Chunk7HostTerminalBoundary.ps1';line='TOTAL';checks=50}
    @{script='chunk7/Test-Chunk7MatchedPool.ps1';line='MATCHED POOL READER';checks=88}
    @{script='chunk7/Test-Chunk7OwnerSeedCheckpointPreparation.ps1';line='OWNER SEED ACTUAL PREPARATION METHODS';checks=39}
    @{script='chunk7/Test-Chunk7RepeatedWorldAdapter.ps1';line='REPEATED WORLD ACTUAL METHODS';checks=76}
    @{script='chunk7/Test-Chunk7ProgressionObservers.ps1';line='PROGRESSION ACTUAL PROBE CUSTODY';checks=24}
    @{script='chunk7/Test-Chunk7WorldCleanupAdapter.ps1';line='CHUNK7 WORLD CLEANUP ADAPTER';checks=88}
    @{script='chunk7/Test-Chunk7AssistedColdAuthority.ps1';line='TOTAL';checks=169}
    @{script='chunk7/Test-Chunk7AssistedColdProtocol.ps1';line='TOTAL';checks=121}
    @{script='chunk7/Test-Chunk7AssistedFixtureAuthority.ps1';line='TOTAL';checks=166}
    @{script='chunk7/Test-Chunk7AssistedAcquisitionConnection.ps1';line='TOTAL';checks=275}
    @{script='chunk7/Test-RuntimeStartupTrace.ps1';line='STARTUP READER';checks=61}
    @{script='Test-OrdinaryAttackControls.ps1';line='ORDINARY CONTROL PROTOCOL';checks=42}
    @{script='Test-ParentHandoffIdleParty.ps1';line='PARENT HANDOFF IDLE PARTY';checks=30}
    @{script='chunk7/Test-Chunk7SixPairPersistenceWiring.ps1';line='SIX-PAIR PERSISTENCE WIRING';checks=12}
    @{script='chunk7/Test-Chunk7OwnedPairsWiring.ps1';line='Owned wiring:';checks=261}
    @{script='chunk7/Test-WorkingLoadObservation.ps1';line='WORKING LOAD OBSERVATION';checks=270}
    @{script='chunk7/Test-Chunk7CurrentRemovalArchive.ps1';line='TOTAL';checks=49}
    # These stopped at two lines that the readers gained, and nothing had noticed.
    @{script='chunk7/Test-Chunk7AcquiredManualWiring.ps1';line='TOTAL';checks=67}
    @{script='chunk7/Test-Chunk7AssistedColdWiring.ps1';line='TOTAL';checks=118}
    @{script='chunk7/Test-Chunk7AssistedFixtureWiring.ps1';line='TOTAL';checks=87}
    @{script='chunk7/Test-Chunk7BootstrapInventoryWiring.ps1';line='TOTAL';checks=67}
    @{script='chunk7/Test-Chunk7CumulativeWiring.ps1';line='TOTAL';checks=69}
    @{script='chunk7/Test-Chunk7FieldWiring.ps1';line='TOTAL';checks=332}
    @{script='chunk7/Test-Chunk7ManualDerivedWiring.ps1';line='TOTAL';checks=67}
    @{script='chunk7/Test-Chunk7ManualSeedWiring.ps1';line='TOTAL';checks=67}
    @{script='chunk7/Test-Chunk7NativeBootstrapWiring.ps1';line='TOTAL';checks=68}
    @{script='chunk7/Test-Chunk7OrdinaryWiring.ps1';line='TOTAL';checks=80}
    @{script='chunk7/Test-Chunk7OwnedProgressionWiring.ps1';line='TOTAL';checks=336}
    @{script='chunk7/Test-Chunk7PersistenceWiring.ps1';line='CHUNK7 PERSISTENCE WIRING';checks=197}
    @{script='chunk7/Test-Chunk7ProgressionWiring.ps1';line='TOTAL';checks=324}
    @{script='chunk7/Test-Chunk7SaveBoundaryWiring.ps1';line='SAVE BOUNDARY WIRING';checks=28}
    @{script='chunk7/Test-Chunk7SmallWiring.ps1';line='TOTAL';checks=315}
    # Which loaders this machine has decides the rest; the script itself reports each one it could not judge, and a judged one that fails is a failure.
    @{script='Test-UmmLoaderContractChecks.ps1';line='UMM LOADER CONTRACT CHECKS';atLeast=17}
    # The earlier passes that this sprint retains (T04, T05, T08).
    # The refused settlement of a run (K07), with a throwaway registry key and folder. Each of its checks is shown.
    @{script='Test-CavalierDisplay.ps1';line='CAVALIER DISPLAY';checks=66;show=$true}
    @{script='Test-ChargeOwnershipContracts.ps1';line='CHARGE OWNERSHIP ADAPTER';checks=178}
    @{script='chunk7/Test-Chunk7SixPairNativeOwnership.ps1';line='SIX-PAIR NATIVE OWNERSHIP';checks=42}
    @{script='chunk7/Test-Chunk7SixPairArchiveAdapter.ps1';line='SIX-PAIR ARCHIVE ADAPTER';checks=51}
    # Recordings. With its recording the first makes six checks more. How many the second makes is not recorded anywhere, so only that it makes some is asked.
    @{script='Test-Finalize2UpgradeReaders.ps1';line='F2 upgrade readers:';checks=98;without=92}
    @{script='Test-Chunk6aEligibilityEvidence.ps1';line='ELIGIBILITY';atLeast=1;without=0;withoutLine='C6A ELIGIBILITY'})

# What one script's end means: 'pass', 'not run' (its recording is absent and it says so) or 'fail', with the line it is judged by.
function Get-HarnessVerdict($Row,[int]$Code,[string]$Text){
    $found={param($Words) ,@([regex]::Matches($Text,'(?m)^'+[regex]::Escape($Words)+' (?:PASS[= ](?<pass>\d+) FAIL[= ](?<fail>\d+)|(?<pass>\d+) PASS / (?<fail>\d+) FAIL)(?: UNASSESSED=\d+ ERRORS=(?<error>\d+))?(?=[;. \r]|$).*$'))}
    $said={param($Result,$Why,$Line) [pscustomobject]@{result=$Result;why=$Why;line=([string]$Line).Trim()}}
    $missing=$Text.Contains('MISSING INPUT')
    $words=$Row.line;if($missing-and$Row.ContainsKey('withoutLine')){$words=$Row.withoutLine}
    $lines=& $found $words;if($lines.Count-eq0){return & $said 'fail' ('no closing line "'+$words+' PASS=n FAIL=n"') ''}
    $last=$lines[$lines.Count-1];$pass=[int]$last.Groups['pass'].Value
    if(@($lines|Where-Object{[int]$_.Groups['fail'].Value-ne0-or($_.Groups['error'].Success-and[int]$_.Groups['error'].Value-ne0)}).Count-ne0){return & $said 'fail' 'it reports failures or errors' $last.Value}
    if($missing){
        if($Code-eq2-and$Row.ContainsKey('without')-and$pass-eq$Row.without-and$last.Value.Contains('MISSING INPUT: the recorded run ')){return & $said 'not run' 'its recording is absent' $last.Value}
        return & $said 'fail' 'an input is missing and this is not the answer expected without it' $last.Value
    }
    if($Code-ne0){return & $said 'fail' 'its exit code is not 0' $last.Value}
    if($pass-eq0){return & $said 'fail' 'it made no check' $last.Value}
    if($Row.ContainsKey('checks')-and$pass-ne$Row.checks){return & $said 'fail' ('it made '+$pass+' checks instead of '+$Row.checks) $last.Value}
    if($Row.ContainsKey('atLeast')-and$pass-lt$Row.atLeast){return & $said 'fail' ('it made '+$pass+' checks, fewer than the '+$Row.atLeast+' that need nothing from this machine') $last.Value}
    & $said 'pass' '' $last.Value
}
# Only a script that declares a configuration gets one; the others read sources and have no build to choose.
function Get-HarnessArguments([string]$Path,[string]$Build){
    '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "'+$Path+'"'+$(if((Get-Command $Path).Parameters.ContainsKey('Configuration')){' -Configuration '+$Build}else{''})
}

# The two rules above, tried on made-up closing lines before they judge anything. None of these lines is a result of a script or of a game.
$rulesPass=0;$rulesFail=0
function Rule([string]$Name,[bool]$Holds){if($Holds){$script:rulesPass++}else{$script:rulesFail++;Write-Output ('FAIL wrapper rule: '+$Name)}}
function RowOf([string]$Leaf){$rows|Where-Object{$_.script-like('*'+$Leaf)}}
$f2=RowOf 'Test-Finalize2UpgradeReaders.ps1';$c6=RowOf 'Test-Chunk6aEligibilityEvidence.ps1';$umm=RowOf 'Test-UmmLoaderContractChecks.ps1';$charge=RowOf 'Test-ChargeOwnershipContracts.ps1';$move=RowOf 'Test-Chunk7NativeMoveCallback.ps1';$owned=RowOf 'Test-Chunk7OwnedPairsWiring.ps1'
$absent='; MISSING INPUT: the recorded run r is not in runtime-evidence.'
foreach($case in @(
    @('fail','exit 0 and no word',$charge,0,''),
    @('fail','exit 0 and only single checks',$charge,0,"PASS one`r`nPASS two"),
    @('fail','the closing line of another script',$charge,0,'TOTAL PASS=178 FAIL=0'),
    @('fail','fewer checks than it has',$charge,0,'CHARGE OWNERSHIP ADAPTER PASS=177 FAIL=0; detached'),
    @('fail','no check at all',$charge,0,'CHARGE OWNERSHIP ADAPTER PASS=0 FAIL=0; detached'),
    @('fail','a failure behind exit 0',$charge,0,'CHARGE OWNERSHIP ADAPTER PASS=178 FAIL=1; detached'),
    @('fail','all checks and a bad exit',$charge,1,'CHARGE OWNERSHIP ADAPTER PASS=178 FAIL=0; detached'),
    @('fail','a failed part before a good end',$charge,0,"CHARGE OWNERSHIP ADAPTER PASS=100 FAIL=3`r`nCHARGE OWNERSHIP ADAPTER PASS=178 FAIL=0; detached"),
    @('fail','a missing input where none is expected',$charge,2,('CHARGE OWNERSHIP ADAPTER PASS=178 FAIL=0'+$absent)),
    @('pass','a complete suite',$charge,0,"PASS one`r`nCHARGE OWNERSHIP ADAPTER PASS=178 FAIL=0; detached`r`n"),
    @('pass','the same words without signs',$move,0,'TOTAL PASS 20 FAIL 0'),
    @('pass','the number before the word',$owned,0,"TOTAL PASS=33 FAIL=0`r`nOwned wiring: 261 PASS / 0 FAIL"),
    @('fail','a failure behind the number',$owned,0,'Owned wiring: 261 PASS / 1 FAIL'),
    @('pass','another set of loaders',$umm,0,'UMM LOADER CONTRACT CHECKS PASS=27 FAIL=0 UNASSESSED=0 ERRORS=0; offline'),
    @('pass','no loader but the made-up ones',$umm,0,'UMM LOADER CONTRACT CHECKS PASS=17 FAIL=0 UNASSESSED=5 ERRORS=0; offline'),
    @('fail','fewer loader checks than need no loader',$umm,0,'UMM LOADER CONTRACT CHECKS PASS=16 FAIL=0 UNASSESSED=5 ERRORS=0; offline'),
    @('fail','a loader inspection without a result',$umm,0,'UMM LOADER CONTRACT CHECKS PASS=25 FAIL=0 UNASSESSED=2 ERRORS=1; offline'),
    @('not run','no recording, and it says so',$f2,2,('F2 upgrade readers: PASS=92 FAIL=0'+$absent)),
    @('fail','no recording behind exit 0',$f2,0,('F2 upgrade readers: PASS=92 FAIL=0'+$absent)),
    @('fail','no recording and fewer checks',$f2,2,('F2 upgrade readers: PASS=91 FAIL=0'+$absent)),
    @('fail','no recording and a failure',$f2,2,('F2 upgrade readers: PASS=92 FAIL=1'+$absent)),
    @('fail','the short count called complete',$f2,0,'F2 upgrade readers: PASS=92 FAIL=0'),
    @('pass','the full count with its recording',$f2,0,'F2 upgrade readers: PASS=98 FAIL=0'),
    @('not run','nothing judged without five recordings',$c6,2,('C6A ELIGIBILITY PASS=0 FAIL=0'+$absent)),
    @('fail','nothing judged behind exit 0',$c6,0,('C6A ELIGIBILITY PASS=0 FAIL=0'+$absent)),
    @('fail','the recordings are there and nothing was judged',$c6,0,'ELIGIBILITY PASS=0 FAIL=0; offline'))){
    Rule $case[1] ((Get-HarnessVerdict $case[2] $case[3] $case[4]).result-ceq$case[0])
}
foreach($build in 'Debug','Release'){
    foreach($row in $charge,$umm,$c6){Rule ($row.script+' gets '+$build) ((Get-HarnessArguments (Join-Path $PSScriptRoot $row.script) $build).EndsWith('" -Configuration '+$build))}
    foreach($row in $move,$f2){Rule ($row.script+' gets no configuration') ((Get-HarnessArguments (Join-Path $PSScriptRoot $row.script) $build).EndsWith('.ps1"'))}
}
Write-Output "WRAPPER RULES PASS=$rulesPass FAIL=$rulesFail; made-up closing lines only"
if($rulesFail-ne0-or$rulesPass-ne36){exit 1}

$host51=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$waiting=[Collections.Generic.Queue[object]]::new();foreach($row in $rows){$waiting.Enqueue($row)}
$running=[Collections.Generic.List[object]]::new();$pass=0;$fail=0;$missing=0
while($waiting.Count-ne0-or$running.Count-ne0){
    while($waiting.Count-ne0-and$running.Count-lt$Parallel){
        $row=$waiting.Dequeue();$path=Join-Path $PSScriptRoot $row.script
        if(-not(Test-Path -LiteralPath $path -PathType Leaf)){throw "A listed script is gone: $($row.script)"}
        $start=[Diagnostics.ProcessStartInfo]::new($host51,(Get-HarnessArguments $path $Configuration))
        $start.UseShellExecute=$false;$start.RedirectStandardInput=$true;$start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true;$start.CreateNoWindow=$true
        # Windows PowerShell finds its own modules only without the module path of the newer one.
        [void]$start.EnvironmentVariables.Remove('PSModulePath')
        # An input of its own, closed at once: on one shared with the others, a program that only looks at it can wait for ever.
        $process=[Diagnostics.Process]::Start($start);$process.StandardInput.Close();$process.PriorityClass='BelowNormal'
        $running.Add(@{row=$row;process=$process;watch=[Diagnostics.Stopwatch]::StartNew();out=$process.StandardOutput.ReadToEndAsync();err=$process.StandardError.ReadToEndAsync()})
    }
    # One that does not end is a failure, and its output could not be read to an end: nothing more is started.
    $stuck=@($running|Where-Object{$_.watch.Elapsed.TotalMinutes-gt10-and-not$_.process.HasExited})
    if($stuck.Count-ne0){foreach($each in $running){& (Join-Path $env:SystemRoot 'System32\taskkill.exe') /PID $each.process.Id /T /F 2>$null|Out-Null};throw ('Not ended after ten minutes: '+(@($stuck|ForEach-Object{$_.row.script})-join', '))}
    $ended=@($running|Where-Object{$_.process.HasExited});if($ended.Count-eq0){Start-Sleep -Milliseconds 200;continue}
    foreach($each in $ended){
        [void]$running.Remove($each);$row=$each.row;$text=$each.out.GetAwaiter().GetResult();$errors=$each.err.GetAwaiter().GetResult();$code=$each.process.ExitCode
        $verdict=Get-HarnessVerdict $row $code $text
        switch($verdict.result){
            'pass'{$pass++;Write-Output ('PASS '+$row.script+' | '+$verdict.line);if($row.ContainsKey('show')){$text-split"\r?\n"|Where-Object{$_-clike'PASS *'}|ForEach-Object{Write-Output ('    '+$_)}}}
            'not run'{$missing++;Write-Output ('NOT RUN '+$row.script+' | '+$verdict.line)}
            default{$fail++;Write-Output ('FAIL '+$row.script+" exit=${code}: "+$verdict.why+' | '+$verdict.line);Write-Output (@(($text+$errors)-split"\r?\n"|Where-Object{$_}|Select-Object -Last 8)-join[Environment]::NewLine)}
        }
    }
}
Write-Output ("REPAIRED HARNESSES PASS=$pass FAIL=$fail NOT RUN=$missing of $($rows.Count), build $Configuration; offline only, no game was started.")
if($fail-ne0-or$pass+$missing-ne$rows.Count){exit 1};exit 0
