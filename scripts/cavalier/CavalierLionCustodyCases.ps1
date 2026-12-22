# Dot-sourced by Test-CavalierPlan. The plan writer and the read-only cold ride
# both need the live launcher. They have different persistence admissions.
& {
    $dir = Join-Path $root 'src/KingmakerMountedCombat/Diagnostics'
    $fixture = [IO.File]::ReadAllText((Join-Path $dir 'RuntimeAutomationHost.CavalierChallengeFixture.cs'))
    $party = [IO.File]::ReadAllText((Join-Path $dir 'RuntimeAutomationHost.CavalierParty.cs'))
    $own = [IO.File]::ReadAllText((Join-Path $dir 'RuntimeAutomationHost.CavalierOwn.cs'))
    $guarded = {
        param([string]$Plan,[string]$Steps,[string]$Setup,[string]$Cold)
        # Account for every call, including the levels enumerator. A new caller
        # must declare its custody here before this test can pass.
        return [regex]::Matches($Plan + $Steps + $Setup + $Cold, '\bPlanFlatten\s*\(').Count -eq 6 -and
            $Plan.Contains('PlanFlatten(PlanHires(game, graph, actors), PlanLive)') -and
            $Setup.Contains('PlanFlatten(PlanRun(game, graph), PlanLive)') -and
            $Steps.Contains('PlanFlatten(levels, PlanLive)') -and
            $Plan -cmatch 'var top = stack.Peek\(\);\s*live\(\);\s*if \(!top.MoveNext\(\)\)' -and
            $Plan -cmatch 'if \(!PlanHeld\(\)\) throw [^\n]*\n\s*if \(!PlanWriting\(\)\) fixtureAdmission\.AssertLive\(\);' -and
            $Plan.Contains('bool PlanHeld() => LaunchPhaseHeld(request.EvidenceRoot) && LockStillHeld(request.EvidenceRoot);') -and
            $Cold.Contains('PlanFlatten(LionRide(game, graph, use), () => LionRideLive(game))') -and
            $Cold -cmatch 'void LionRideLive\(Game game\)\s*\{\s*if \(!PlanHeld\(\)\) throw [^\n]*\n\s*PartyCustody\(game\);\s*if \(game.Player.IsInCombat \|\| SavesOutstanding\(out _\) != null\)\s*throw' -and
            $Steps -cmatch 'PlanFlatten\(PlanWalk\(rider, LionGoal\(game, rider, horse\), result\), \(\) =>\s*\{\s*LionRideLive\(game\);\s*if \(!ReferenceEquals\(relationship.World.Registry.FindActive\(rider\), current\)'
    }
    Check ((& $guarded $host1 $steps $fixture $party) -and [regex]::Matches($own, 'planSaving = (true|false);').Count -eq 2) 'every plan continuation rechecks launch, transaction and its own admission, including both layers of the Lion walk'
    Check (!(& $guarded $host1 $steps ($fixture.Replace(', PlanLive)', ', NoCheck)')) $party)) 'a plan without its original write guard is rejected'
    Check (!(& $guarded $host1 ($steps.Replace('LionRideLive(game);','')) $fixture $party)) 'a nested walk without cold custody is rejected'
    Check (!(& $guarded $host1 $steps $fixture ($party.Replace('() => LionRideLive(game)', '() => PartyCustody(game)')))) 'a cold ride with only save custody is rejected'
    Check (!(& $guarded $host1 $steps $fixture ($party.Replace('!PlanHeld()', 'false')))) 'a ride missing its launcher check is rejected'
    Check (!(& $guarded $host1 ($steps + 'PlanFlatten(PlanOther(), Other)') $fixture $party)) 'an extra unreviewed enumerator is rejected'
    $open = $launcher.IndexOf('$cavalierLiveStream=New-KmcLionLaunchPhase $runtimeState $Scenario $actualRunId')
    $start = $launcher.IndexOf('Invoke-KmcFinalizeF1GameStart -RepoRoot')
    $revoke = 'if($null-ne$cavalierLiveStream){try{$cavalierLiveStream.Dispose()}'
    Check ($open -gt 0 -and $open -lt $start -and $launcher.IndexOf($revoke) -gt $start -and
        $launcher.LastIndexOf($revoke) -gt $launcher.IndexOf($revoke) -and
        $launcher -cmatch 'elseif \(\$lionColdPhase\) \{[^\}]*New-KmcLionLaunchPhase [^\n]*\n\s*\$cavalierLiveCreated=\$true\s*\}' -and
        !$launcher.Substring($open,$start-$open).Contains('AuthorizationIssued')) 'the Lion handle precedes launch and uses the same failure and settlement revocations without publication'

    # Exercise real file sharing and the compiled guard in a private temporary
    # directory. No live lock, request, game process or save is involved.
    $sandbox = Join-Path ([IO.Path]::GetTempPath()) ('kmc-lion-phase-' + [Guid]::NewGuid().ToString('N'))
    $state = Join-Path $sandbox 'runtime-state'
    $phase = Join-Path $state 'cavalier-publication-live.lock'
    $auth = Join-Path $state 'cavalier-publication-authorization.json'
    $lockFile = Join-Path $state 'active-transaction.lock'
    $run = 'cav08-lion-cold-05'
    $scene = 'cavalier-own-cold'
    $transaction = $null; $live = $null
    try {
        [void][IO.Directory]::CreateDirectory($state)
        $type = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost',$true)
        $controller = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($type)
        $req = [Activator]::CreateInstance($kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeRequest',$true))
        $req.EvidenceRoot = Join-Path $sandbox "runtime-evidence\$run"
        $flags = [Reflection.BindingFlags]'NonPublic,Instance'
        $type.GetField('request',$flags).SetValue($controller,$req)
        $held = $type.GetMethod('PlanHeld',$flags)
        $ride = $type.GetMethod('LionRideLive',$flags)
        $stopped = {
            try { $ride.Invoke($controller, [object[]]@(,$null)); return $false }
            catch { return $_.Exception.GetBaseException().Message -ceq 'Lion cold action lost its launch phase or transaction lock' }
        }
        foreach ($wrong in 'cav08-own-cold-20','cav08-plan-lion-keep-05','cav08-lion-cold-02') {
            Check ((Reason { New-KmcLionLaunchPhase $state $scene $wrong }) -ceq 'Not an admitted Lion reload.' -and !(Test-Path $phase)) "no cold order authority for $wrong"
        }
        Check ((Reason { New-KmcLionLaunchPhase $state 'cavalier-plan' $run }) -ceq 'Not an admitted Lion reload.' -and !(Test-Path $phase)) 'no cold order authority for a mismatched scenario'
        $transaction = [IO.File]::Open($lockFile,'CreateNew','ReadWrite','None')
        Check (!$held.Invoke($controller,$null) -and (& $stopped)) 'a transaction lock without a live phase cannot start the ride'
        $live = New-KmcLionLaunchPhase $state $scene $run
        Check ($held.Invoke($controller,$null) -and !(Test-Path $auth)) 'the transaction and live phase are held without issuing class publication'
        $transaction.Dispose()
        Check (!$held.Invoke($controller,$null) -and (& $stopped)) 'loss of the transaction stops the next cold continuation'
        $transaction = [IO.File]::Open($lockFile,'Open','ReadWrite','None')
        $live.Dispose()
        Check (!$held.Invoke($controller,$null) -and (& $stopped)) 'a closed phase with its file left behind stops the next cold continuation'
        [IO.File]::WriteAllText($phase,'preserve')
        Check ($null -ne (Reason { New-KmcLionLaunchPhase $state $scene $run }) -and [IO.File]::ReadAllText($phase) -ceq 'preserve') 'an earlier launch file cannot be overwritten'
        [IO.File]::WriteAllText($auth,'preserve')
        Check ((Reason { New-KmcLionLaunchPhase $state $scene $run }) -ceq 'Unexpected publication authorization on active reload.' -and [IO.File]::ReadAllText($auth) -ceq 'preserve') 'a retained authorization blocks the load without replacing it'
        $mark = 'cav08-mark-cold-01'
        Check ((Reason { New-KmcActiveColdPhase $state $scene $mark }) -ceq 'Unexpected publication authorization on active reload.' -and
            [IO.File]::ReadAllText($auth) -ceq 'preserve' -and [IO.File]::ReadAllText($phase) -ceq 'preserve') 'a paid cold load cannot replace authorization or the retained phase'
        $markState = Join-Path $sandbox 'disposable-paid-route'
        [void][IO.Directory]::CreateDirectory($markState)
        Check ((Reason { New-KmcActiveColdPhase $markState $scene 'cav08-own-cold-27' }) -ceq 'Not an admitted active reload.' -and
            (Reason { New-KmcActiveColdPhase $markState 'cavalier-plan' $mark }) -ceq 'Not an admitted active reload.' -and
            (Reason { New-KmcLionLaunchPhase $markState $scene $mark }) -ceq 'Not an admitted Lion reload.') 'only the bound consumer gets its active phase'
        $live = New-KmcActiveColdPhase $markState $scene $mark
        Check ($live.CanWrite -and !(Test-Path (Join-Path $markState 'cavalier-publication-authorization.json')) -and
            (Test-Path (Join-Path $markState 'cavalier-publication-live.lock'))) 'the paid cold phase issues no publication'
    } finally {
        if ($live) { $live.Dispose() }
        if ($transaction) { $transaction.Dispose() }
        Remove-Item -LiteralPath $sandbox -Recurse -Force
    }
}
