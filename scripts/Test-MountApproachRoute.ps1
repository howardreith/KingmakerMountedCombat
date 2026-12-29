<#
A Mount order whose bodies shrink on the way, walked to the end of its path: the production files that shorten its distance and that end it when a walk is
interrupted, compiled unchanged against a model of the game's own branches (tests/MountApproachRoute/MountApproachRouteTemplate.cs). Then each part of the
correction is taken away in turn, and the cases have to notice. Component evidence, never play.
#>
[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $repo 'scripts/runtime/RuntimeHarness.Common.ps1')
$vs = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$compiler = @(& $vs -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/Roslyn/csc.exe') | Select-Object -First 1
if (-not $compiler) { throw 'Roslyn csc.exe was not found through vswhere.' }
$probe = Join-Path (Get-KmcLabRoot) ('analysis-cache/mount-approach-route/' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($probe)
$source = Join-Path $repo 'src/KingmakerMountedCombat'
$approach = [IO.File]::ReadAllText((Join-Path $source 'Integration/NativeMountedControlService.MountApproach.cs')).Replace("`r", '')
$interruption = [IO.File]::ReadAllText((Join-Path $source 'Integration/NativeMountedApproachInterruption.cs')).Replace("`r", '')
$policy = [IO.File]::ReadAllText((Join-Path $source 'Domain/MountedPlayerAction.cs')).Replace("`r", '')
$from = $policy.IndexOf('    public static class CombatMountDismountPolicy'); if ($from -lt 0) { throw 'The distance policy is not where it was.' }
$to = $policy.IndexOf("`n    }", $from); $policy = "using System;`nnamespace KingmakerMountedCombat.Domain`n{`n" + $policy.Substring($from, $to + 6 - $from) + "`n}`n"
function Invoke-Route([string]$Name, [string]$First, [string]$Second) {
    $dir = Join-Path $probe $Name; [void][IO.Directory]::CreateDirectory($dir)
    foreach ($file in @(@('approach.cs', $First), @('interruption.cs', $Second), @('policy.cs', $policy))) {
        # The model's service is public for its view; nothing else of the production text changes.
        [IO.File]::WriteAllText((Join-Path $dir $file[0]), $file[1].Replace('internal sealed partial class NativeMountedControlService', 'public sealed partial class NativeMountedControlService'))
    }
    $exe = Join-Path $dir 'route.exe'
    $said = & $compiler /nologo /langversion:7.3 /warn:0 "/out:$exe" (Join-Path $dir 'approach.cs') (Join-Path $dir 'interruption.cs') (Join-Path $dir 'policy.cs') (Join-Path $repo 'tests/MountApproachRoute/MountApproachRouteTemplate.cs')
    if ($LASTEXITCODE -ne 0) { throw "$Name does not compile: $($said -join "`n")" }
    $lines = @(& $exe); return @{ code = $LASTEXITCODE; lines = $lines; failed = @($lines | Where-Object { $_ -like 'FAIL *' }) }
}
try {
    $real = Invoke-Route 'production' $approach $interruption; $real.lines | ForEach-Object { Write-Host $_ }
    if ($real.code -ne 0) { throw 'The production route cases failed.' }
    $cases = @(
        # The correction as reviewed in walk-fix round 2: the game's own renewal of a path is enough to make the end of the former way an interruption.
        @('the end of the former way counts as an interruption', 'KeepFormerWays(rider, order, shell, kept);', '', 'the navigation tiles change at any moment around'),
        # As reviewed in walk-fix round 3: any end within the former distance.
        @('every end within the former distance is forgiven', 'shell.FormerWays.TryGetValue(agent.Path.pathID, out distance)', '(distance = System.Linq.Enumerable.Max(shell.FormerWays.Values)) > 0f', 'the renewed path is blocked between'),
        # Each noted way forgives one end, whichever it is: a single attempt too many after a real interruption (walk-fix round 4, second finding).
        @('one end too many is forgiven', 'shell.FormerWays.TryGetValue(agent.Path.pathID, out distance)', '(distance = System.Linq.Enumerable.FirstOrDefault(shell.FormerWays.Values)) > 0f && shell.FormerWays.Remove(System.Linq.Enumerable.First(shell.FormerWays.Keys))', 'the renewed path is blocked between'),
        # As reviewed in walk-fix round 4: the recorded position, which is one step old at that moment.
        @('the position of the step before is asked', 'GeometryUtils.MechanicsDistance(agent.transform.position, goal.Value) <= distance', 'actor.DistanceTo(command.Target.Unit) <= distance', 'the navigation tiles change at any moment around'),
        @('a walker who is stuck is forgiven', ' && (float)StuckTimeField.GetValue(agent) <= 7f', '', 'a walker who is stuck between'),
        @('a path still being looked for is forgotten', 'RequestedPathField.GetValue(agent) as Pathfinding.Path', '(Pathfinding.Path)null', 'the change falls before the first path arrives'),
        @('an end in a turn is forgiven', ' || CombatController.IsInTurnBasedCombat() && actor.IsInCombat', '', 'a fight in turns that begins on the way'),
        @('an end anywhere is forgiven', 'GeometryUtils.MechanicsDistance(agent.transform.position, goal.Value) <= distance', 'distance > 0f', 'a walk that is really blocked still ends'),
        @('a turn is no exception', 'CombatController.IsInTurnBasedCombat() && rider.IsInCombat', 'false', 'in a turn the order stays'),
        @('the order keeps its distance', 'MountApproachRadiusSetter.Invoke(order, new object[] { radius });', '', 'to a Horse: a rider who shrinks'),
        @('the companion is not asked', 'if (master != null && master != changed) RefreshMountOrders(master);', '', 'to a Mammoth: the companion shrinks'),
        @('a queued order is forgotten', 'if (rider.Commands.Queue.Count != 0)', 'if (false)', 'a queued order is given'),
        @('any ability will do', '|| !relationshipShells.TryGetValue(order, out shell) || shell?.Kind != NativeMountedControlKind.MountCompanion', '|| (relationshipShells.TryGetValue(order, out shell) ? shell : shell = new NativeRelationshipShell()) == null', 'another ability'))
    foreach ($case in $cases) {
        if ([int]$approach.Contains($case[1]) + [int]$interruption.Contains($case[1]) -ne 1) { throw "The part '$($case[0])' is not in the production text once." }
        $run = Invoke-Route ('without-' + [Array]::IndexOf($cases, $case)) $approach.Replace($case[1], $case[2]) $interruption.Replace($case[1], $case[2])
        if (-not @($run.failed | Where-Object { $_ -like ('FAIL ' + $case[3] + '*') }).Count) { throw "Not noticed: $($case[0]). Failed: $($run.failed -join ' | ')" }
        Write-Host "PASS noticed: $($case[0]) ($($run.failed.Count) case(s))"
    }
    Write-Host "MOUNT APPROACH ROUTE PASS=$(@($real.lines | Where-Object { $_ -like 'PASS *' }).Count + $cases.Count) FAIL=0 (offline)"
} finally { Assert-KmcChildPath $probe (Join-Path (Get-KmcLabRoot) 'analysis-cache/mount-approach-route') 'route probe' | Out-Null; Remove-Item -LiteralPath $probe -Recurse -Force }
