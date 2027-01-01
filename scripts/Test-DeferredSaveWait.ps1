<#
Focused regression for the 2026-11-22 post-combat save and door incident.

Splices the production deferred-save wait (MountedDeferredSave.cs), the native
loading-queue adapter (NativeDeferredSave.cs) and the command hold
(MountedPatchController.cs) verbatim into tests/DeferredSaveWait/DeferredSaveWaitTemplate.cs,
compiles them with the production domain sources and runs the cases. Game
objects and the readiness evaluation are fakes: this is component/integration
evidence of the wait's lifecycle, never native gameplay evidence.
#>
[CmdletBinding()]
param(
    # Before/after evidence only: read the production members from this commit instead of the worktree and run the wait and
    # stranded-command cases once, without mutations. A member that commit lacks is replaced by its absent behaviour. A commit
    # listed in tests/DeferredSaveWait/ExpectedBaselines.json must fail exactly the cases recorded there, no more and no fewer.
    [ValidatePattern('^[0-9a-f]{40}$')][string]$ProductionCommit
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $repo 'scripts/runtime/RuntimeHarness.Common.ps1')

function Get-ActualMember([string]$Text, [string]$Signature) {
    $a = $Text.IndexOf($Signature)
    if ($a -lt 0) { throw ('Missing exact production member ' + $Signature) }
    if ($Text.IndexOf($Signature, $a + 1) -ge 0) { throw ('Ambiguous production member ' + $Signature) }
    $o = $Text.IndexOf('{', $a); $semi = $Text.IndexOf(';', $a); $arrow = $Text.IndexOf('=>', $a)
    if ($arrow -ge 0 -and $arrow -lt $o -and $semi -lt $o) { return $Text.Substring($a, $semi + 1 - $a) }
    $d = 1; $e = $o + 1
    while ($d -gt 0 -and $e -lt $Text.Length) { if ($Text[$e] -eq '{') { $d++ }; if ($Text[$e] -eq '}') { $d-- }; $e++ }
    if ($d -ne 0) { throw ('Unbalanced production member ' + $Signature) }
    $Text.Substring($a, $e - $a)
}

$deferSource = Join-Path $repo 'src/KingmakerMountedCombat/Integration/MountedDeferredSave.cs'
$nativeSource = Join-Path $repo 'src/KingmakerMountedCombat/Integration/NativeDeferredSave.cs'
$patchSource = Join-Path $repo 'src/KingmakerMountedCombat/Integration/MountedPatchController.cs'
$templateSource = Join-Path $repo 'tests/DeferredSaveWait/DeferredSaveWaitTemplate.cs'
$domain = @('DeferredSaveEnumerator.cs', 'SaveWaitObservation.cs') | ForEach-Object { Join-Path $repo ('src/KingmakerMountedCombat/Domain/' + $_) }

$probe = Join-Path (Get-KmcLabRoot) ('analysis-cache/deferred-save-wait/' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($probe)
# .NET hashing: the tier runner's child host does not autoload Get-FileHash.
function Get-Sha256([string]$Path) {
    $algorithm = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($algorithm.ComputeHash([IO.File]::ReadAllBytes($Path))) -replace '-', '').ToLowerInvariant() }
    finally { $algorithm.Dispose() }
}
$vs = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
$compiler = @(& $vs -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/Roslyn/csc.exe') | Select-Object -First 1
if (-not $compiler) { throw 'Roslyn csc.exe was not found through vswhere.' }

$strandedTemplate = Join-Path $repo 'tests/DeferredSaveWait/StrandedCommandTemplate.cs'
$paths = [ordered]@{
    defer = 'src/KingmakerMountedCombat/Integration/MountedDeferredSave.cs'
    native = 'src/KingmakerMountedCombat/Integration/NativeDeferredSave.cs'
    patch = 'src/KingmakerMountedCombat/Integration/MountedPatchController.cs'
    effect = 'src/KingmakerMountedCombat/Integration/NativeSaveEffectBoundary.cs'
    service = 'src/KingmakerMountedCombat/Integration/MountedPersistenceService.cs'
    world = 'src/KingmakerMountedCombat/Integration/MountedPersistenceService.World.cs'
    enumerator = 'src/KingmakerMountedCombat/Domain/DeferredSaveEnumerator.cs'
    outcome = 'src/KingmakerMountedCombat/Integration/NativeSaveCommitOutcome.cs'
}
$read = { param([string]$Path)
    if (-not $ProductionCommit) { return [IO.File]::ReadAllText((Join-Path $repo $Path)) }
    $text = (& git -C $repo show ($ProductionCommit + ':' + $Path)) -join "`n"
    if ($LASTEXITCODE -ne 0 -or -not $text) { throw ('Unavailable at ' + $ProductionCommit + ': ' + $Path) }
    $text }
$production = @{}
foreach ($key in $paths.Keys) { $production[$key] = & $read $paths[$key] }
if ($ProductionCommit) {
    $domain = @('DeferredSaveEnumerator.cs', 'SaveWaitObservation.cs') | ForEach-Object {
        $copy = Join-Path $probe $_
        [IO.File]::WriteAllText($copy, (& $read ('src/KingmakerMountedCombat/Domain/' + $_)))
        $copy }
}
$scopedSource = Join-Path $probe 'ScopedEnumerator.cs'
[IO.File]::WriteAllText($scopedSource, (& $read 'src/KingmakerMountedCombat/Domain/ScopedEnumerator.cs'))
# What was really compiled, recorded after the selection: the text used here, whose line endings and final newline depend on
# how it was read, and the Git blob it stands for, which is the same in both modes.
function Get-Identity([string]$Path, [string]$Used) {
    $blob = if ($ProductionCommit) { & git -C $repo rev-parse ($ProductionCommit + ':' + $Path) } else { & git -C $repo hash-object ('--path=' + $Path) (Join-Path $repo $Path) }
    if ($LASTEXITCODE -ne 0) { throw ('No Git identity for ' + $Path) }
    [ordered]@{ gitBlob = [string]$blob; sha256OfText = Get-Sha256 $Used }
}
$equivalenceTemplate = Join-Path $repo 'tests/DeferredSaveWait/SaveReadinessEquivalenceTemplate.cs'
$expectedSource = Join-Path $repo 'tests/DeferredSaveWait/ExpectedBaselines.json'
$equivalenceBaseline = '6151903116d418d5c96d4862a3fb9a68c843b377'
$expected = [IO.File]::ReadAllText($expectedSource) | ConvertFrom-Json
$receipt = [ordered]@{ productionCommit = $(if ($ProductionCommit) { $ProductionCommit } else { 'worktree' }); worktreeHead = [string](& git -C $repo rev-parse HEAD)
    driver = Get-Sha256 $PSCommandPath; waitTemplate = Get-Sha256 $templateSource; strandedTemplate = Get-Sha256 $strandedTemplate; expected = Get-Sha256 $expectedSource }
if (-not $ProductionCommit) {
    $receipt['equivalenceTemplate'] = Get-Sha256 $equivalenceTemplate
    $receipt['equivalenceBaseline'] = $equivalenceBaseline + ':src/KingmakerMountedCombat/Integration/MountedDeferredSave.cs = ' + (& git -C $repo rev-parse ($equivalenceBaseline + ':src/KingmakerMountedCombat/Integration/MountedDeferredSave.cs'))
}
foreach ($key in $paths.Keys) {
    $selected = Join-Path $probe ('selected-' + [IO.Path]::GetFileName($paths[$key])); [IO.File]::WriteAllText($selected, $production[$key])
    $receipt[$paths[$key]] = Get-Identity $paths[$key] $selected
}
foreach ($source in @($domain) + $scopedSource) { $name = 'src/KingmakerMountedCombat/Domain/' + [IO.Path]::GetFileName($source); $receipt[$name] = Get-Identity $name $source }
$receipt['actualMembers'] = $true; $receipt['nativeEvidence'] = $false
$receipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $probe 'source-receipt.json')
function Get-MemberOr([string]$Text, [string]$Signature, [string]$Absent) {
    if ($ProductionCommit -and $Text.IndexOf($Signature) -lt 0) { return $Absent }
    Get-ActualMember $Text $Signature
}

function Get-CombatMembers([string]$Defer) {
    if ($Defer.IndexOf('internal void ObservePartyCombat(') -ge 0) {
        return 'private bool partyFighting; private int battlesBegun;' + [Environment]::NewLine + (Get-ActualMember $Defer 'internal void ObservePartyCombat(bool fighting)') }
    if (-not $ProductionCommit) { throw 'Missing exact production member ObservePartyCombat' }
    if ($Defer.IndexOf('internal void ObservePeace()') -ge 0) { return 'private int peaceObserved; internal void ObservePeace() => peaceObserved++; internal void ObservePartyCombat(bool fighting) { if (!fighting) ObservePeace(); }' }
    'internal void ObservePartyCombat(bool fighting) { }'
}
function Join-Members([string]$Text, [string[]]$Signatures) { ($Signatures | ForEach-Object { Get-ActualMember $Text $_ }) -join [Environment]::NewLine }

# The deferred wait from (possibly mutated) production text.
function Get-WaitSource([hashtable]$Text) {
    $nativeMethods = (Join-Members $Text.native @('internal static bool Waiting(LoadingProcess owner)', 'internal static void StartScreen(', 'internal static bool MoveNext(IEnumerator iterator, LoadingProcess owner)')) +
        [Environment]::NewLine + (Get-MemberOr $Text.native 'internal static bool HoldsCommands(LoadingProcess owner)' '')
    $adapter = [IO.File]::ReadAllText($templateSource).
        Replace('__READINESS_TYPE__', (Get-ActualMember $Text.defer 'internal struct SaveReadiness')).
        Replace('__COMBAT_MEMBERS__', (Get-CombatMembers $Text.defer)).
        Replace('__DEFER_METHOD__', (Get-ActualMember $Text.defer 'private IEnumerator<object> DeferNativeSave(') + [Environment]::NewLine + (Get-MemberOr $Text.defer 'private void ReportNeverStarted(' '') + [Environment]::NewLine + (Get-MemberOr $Text.defer 'private void SettleDropped(' '')).
        Replace('__OBSERVE_METHOD__', (Get-ActualMember $Text.defer 'private void ObserveSaveWait(')).
        Replace('__END_METHOD__', (Get-ActualMember $Text.defer 'private void ReportSaveWaitEnd(')).
        Replace('__OUTCOME_PROPERTY__', ((Get-ActualMember $Text.defer 'internal SaveWaitOutcome? LastSaveWaitOutcome') + "`r`n" + (Get-MemberOr $Text.defer 'internal string LastSaveWaitBlocker' ''))).
        Replace('__NATIVE_METHODS__', $nativeMethods).
        Replace('__PATCH_METHODS__', (Join-Members $Text.patch @('internal static bool SaveCommandStartPrefix(', 'internal static void DeferredSaveLoadingPostfix(')))
    if ($adapter -match '__[A-Z_]+__') { throw 'An unspliced production placeholder remains in the deferred-save harness.' }
    $adapter
}

# X05: the whole save route, with the production readiness scan, command predicate and retirement, over a modelled engine.
function Get-StrandedSource([hashtable]$Text) {
    # Whole-line comments are dropped first: one inside a member may contain a semicolon or brace, which would end the splice early.
    $plain = @{}; foreach ($key in $paths.Keys) { $plain[$key] = [Regex]::Replace($Text[$key], '(?m)^[ \t]*//[^\r\n]*', '') }
    $predicate = @(
        (Get-ActualMember $plain.effect 'internal static bool CommandNeedsSettlement(UnitCommand command)'),
        (Get-MemberOr $plain.effect 'private static bool Unsettled(UnitCommand command)' ''),
        (Get-ActualMember $plain.effect 'internal static bool MayStartDuringWait(UnitCommand command)'),
        (Get-ActualMember $plain.effect 'internal static bool IsCommittedTouchDelivery(UnitCommand command)'),
        (Get-MemberOr $plain.effect 'internal static bool IsStrandedByFinalDeath(UnitCommand command)' ''),
        (Get-MemberOr $plain.effect 'internal static UnitCommand[] StrandedCommands(UnitEntityData unit)' ''),
        (Get-MemberOr $plain.effect 'internal static void EndStrandedCommands(UnitEntityData unit)' ''),
        (Get-MemberOr $plain.effect 'private static UnitEntityData endedForSave;' ''),
        (Get-MemberOr $plain.effect 'internal static bool IsEndedForSave(UnitCommand command)' ''),
        (Get-MemberOr $plain.effect 'internal static bool OpensBattle(UnitCommand command)' '')) -join [Environment]::NewLine
    if ($ProductionCommit) {
        # Members of the earlier repair commits, absent since.
        foreach ($earlier in @('internal static UnitCommand FirstStrandedCommand(UnitEntityData unit)', 'internal static int RetireStrandedCommands(UnitEntityData unit)')) {
            $predicate += [Environment]::NewLine + (Get-MemberOr $plain.effect $earlier '') }
    }
    $retire = 'private bool RetireStrandedCommands()'
    if ($ProductionCommit -and $plain.defer.IndexOf($retire) -lt 0) { $retire = 'private void RetireStrandedCommands()' }
    $source = [IO.File]::ReadAllText($strandedTemplate).
        Replace('__PREDICATE_METHODS__', $predicate).
        Replace('__PATCH_METHODS__', (Join-Members $plain.patch @('internal static bool SaveCommandStartPrefix(', 'internal static void DeferredSaveLoadingPostfix(',
            'internal static void SavePostfix(SaveInfo saveInfo, ref IEnumerator<object> __result, bool __state)', 'internal static void NativeSaveHeaderPrefix(')) + [Environment]::NewLine +
            (Get-MemberOr $plain.patch 'internal static bool InterruptedSpellPausePrefix(UnitCommand command)' 'internal static bool InterruptedSpellPausePrefix(UnitCommand command) => true;')).
        Replace('__NATIVE_METHODS__', ((Join-Members $plain.native @('internal static bool Waiting(LoadingProcess owner)', 'internal static void StartScreen(',
            'internal static bool MoveNext(IEnumerator iterator, LoadingProcess owner)', 'private static bool RetireFailedSave(', 'internal static void AbandonOwned(')) + [Environment]::NewLine + (Get-MemberOr $plain.native 'internal static bool HasOwned(LoadingProcess owner)' 'internal static bool HasOwned(LoadingProcess owner) => false;') + [Environment]::NewLine +
            (Get-MemberOr $plain.native 'internal static bool HoldsCommands(LoadingProcess owner)' '') + [Environment]::NewLine +
            (Get-MemberOr $plain.native 'private static void EndOwned(' '') + [Environment]::NewLine + (Get-MemberOr $plain.native 'internal static void DropQueue(' ''))).
        # Released builds leave this to native, which only empties the queue.
        Replace('__EMPTY_QUEUE__', $(if ($plain.native.Contains('internal static void DropQueue(')) { 'NativeDeferredSave.DropQueue(queue)' } else { 'queue.Clear()' })).
        Replace('__SERVICE_METHODS__', ((Join-Members $plain.service @('internal IEnumerator<object> WrapSaveRoutine(', 'private static IEnumerator<object> TrackNativeSave(',
            'private static void CaptureWorker(', 'private static bool ResolveWorker(', 'private void ReleaseSaveScope(SaveScope scope)', 'private void DrainAbandonedSave()', 'private NativeSaveOutcomeReport DescribeOutcome(', 'internal void ObservePreparedSave(SaveInfo save)', 'internal void BeforeNativeHeader(')) + [Environment]::NewLine +
            (Get-MemberOr $plain.service 'private void CaptureNativeHeader(SaveScope scope, ISaver saver)' '') + [Environment]::NewLine +
            (Get-ActualMember $plain.world 'private void RetrySaveRelease()') + [Environment]::NewLine + (Get-ActualMember $plain.world 'private void PinWorldSaveScope(SaveScope scope)'))).
        Replace('__SCOPE_TYPE__', (Get-ActualMember $plain.service 'private sealed class SaveScope')).
        Replace('__READINESS_TYPE__', (Get-ActualMember $plain.defer 'internal struct SaveReadiness')).
        Replace('__READY_METHOD__', (Get-ActualMember $plain.defer 'internal bool SaveEffectsReady()')).
        Replace('__EVALUATE_METHOD__', ((Get-ActualMember $plain.defer 'internal SaveReadiness EvaluateSaveEffects()') + [Environment]::NewLine +
            (Get-MemberOr $plain.defer 'internal SaveReadiness EvaluateSnapshotReadiness()' ''))).
        Replace('__RETIRE_METHOD__', (Get-MemberOr $plain.defer $retire '')).
        Replace('__COMBAT_MEMBERS__', (Get-CombatMembers $plain.defer) + [Environment]::NewLine + (Get-MemberOr $plain.defer 'internal bool YieldToOpeningAttack(UnitCommand command)' '')).
        Replace('__DEFER_METHODS__', (Get-MemberOr $plain.defer 'private void ReportNeverStarted(' '') + [Environment]::NewLine + (Get-MemberOr $plain.defer 'private void SettleDropped(' '') + [Environment]::NewLine + (Get-MemberOr $plain.defer 'private static IEnumerator<object> AdmitNativeSave(' '') + [Environment]::NewLine + (Join-Members $plain.defer @('private IEnumerator<object> DeferNativeSave(', 'private void ObserveSaveWait(', 'private void ReportSaveWaitEnd(',
            'internal SaveWaitOutcome? LastSaveWaitOutcome', 'private void RequireChargeSaveBarrier(SaveScope scope)')) + [Environment]::NewLine + (Get-MemberOr $plain.defer 'internal string LastSaveWaitBlocker' ''))
    if ($source -match '__[A-Z_]+__') { throw 'An unspliced placeholder remains in the stranded-command harness.' }
    $source
}

# Compiles and runs generated harnesses, a few at a time. Each result is accepted only if the program ran to its own end:
# one verdict for each recorded case name and no other, and a summary line and exit code that agree with the verdicts.
$suites = @{
    wait = @{ summary = 'DEFERRED SAVE WAIT ACTUAL METHODS'; cases = @($expected.cases.wait) }
    stranded = @{ summary = 'STRANDED COMMAND ACTUAL METHODS'; cases = @($expected.cases.stranded) }
}
function Invoke-Suites([object[]]$Jobs, [switch]$Echo) {
    $run = { param([object[]]$Batch, [scriptblock]$Start)
        $processes = @(foreach ($job in $Batch) { $process = & $Start $job; $null = $process.Handle; $process })
        foreach ($process in $processes) { $process.WaitForExit() }
        , $processes }
    for ($first = 0; $first -lt $Jobs.Count; $first += 6) {
        $batch = @($Jobs[$first..([Math]::Min($first + 5, $Jobs.Count - 1))])
        foreach ($job in $batch) {
            $job.directory = Join-Path $probe ($job.suite + '-' + $job.label); [void][IO.Directory]::CreateDirectory($job.directory)
            [IO.File]::WriteAllText((Join-Path $job.directory 'Suite.cs'), $job.source)
            [IO.File]::WriteAllText((Join-Path $job.directory 'DeferredSaveEnumerator.cs'), $job.enumerator)
            [IO.File]::WriteAllText((Join-Path $job.directory 'NativeSaveCommitOutcome.cs'), $job.outcome)
            [IO.File]::WriteAllLines((Join-Path $job.directory 'Suite.rsp'), [string[]](@('/nologo', '/target:exe', '/langversion:7.3', '/nowarn:0649,0169,0414,0067', '"/out:Suite.exe"', '"Suite.cs"', '"DeferredSaveEnumerator.cs"', '"NativeSaveCommitOutcome.cs"') +
                @(@($domain | Where-Object { -not $_.EndsWith('DeferredSaveEnumerator.cs') }) + $scopedSource | ForEach-Object { '"' + $_ + '"' })))
        }
        $compiled = & $run $batch { param($job) Start-Process -FilePath $compiler -ArgumentList '/noconfig', '/r:System.dll', '/r:System.Core.dll', '@Suite.rsp' -WorkingDirectory $job.directory -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $job.directory 'compile.txt') }
        for ($i = 0; $i -lt $batch.Count; $i++) {
            if ($compiled[$i].ExitCode -ne 0) { Get-Content -LiteralPath (Join-Path $batch[$i].directory 'compile.txt') | Select-Object -First 20 | Out-Host; throw ('Harness compilation failed: ' + $batch[$i].suite + ' ' + $batch[$i].label) }
        }
        $ran = & $run $batch { param($job) Start-Process -FilePath (Join-Path $job.directory 'Suite.exe') -WorkingDirectory $job.directory -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $job.directory 'output.txt') -RedirectStandardError (Join-Path $job.directory 'error.txt') }
        for ($i = 0; $i -lt $batch.Count; $i++) {
            $job = $batch[$i]; $suite = $suites[$job.suite]; $label = $job.suite + ' ' + $job.label
            $output = [IO.File]::ReadAllLines((Join-Path $job.directory 'output.txt'))
            if ($Echo) { $output | Out-Host }
            $verdicts = [ordered]@{}
            foreach ($line in $output) { if ($line -cmatch '^(PASS|FAIL) (.+?)( :: .*)?$') {
                if ($verdicts.Contains($Matches[2])) { throw ('Duplicate case in ' + $label + ': ' + $Matches[2]) }
                $verdicts[$Matches[2]] = $Matches[1] } }
            $failed = @($verdicts.Values | Where-Object { $_ -ceq 'FAIL' }).Count
            $summary = @($output | Where-Object { $_.StartsWith($suite.summary + ' PASS=' + ($verdicts.Count - $failed) + ' FAIL=' + $failed + ';') })
            $names = @(Compare-Object -CaseSensitive $suite.cases @($verdicts.Keys))
            if ($summary.Count -ne 1 -or $names.Count -ne 0 -or $ran[$i].ExitCode -ne [int]($failed -ne 0)) {
                Get-Content -LiteralPath (Join-Path $job.directory 'error.txt') | Select-Object -First 10 | Out-Host
                throw ('Incomplete run of ' + $label + ': cases=' + $verdicts.Count + ' of ' + $suite.cases.Count + '; differing names=' + (@($names | ForEach-Object { $_.SideIndicator + ' ' + $_.InputObject }) -join ' | ') + '; exit=' + $ran[$i].ExitCode + '; matching summaries=' + $summary.Count)
            }
            $job.verdicts = $verdicts
        }
    }
}

$plainRuns = @(@{ suite = 'wait'; label = 'unmutated'; source = (Get-WaitSource $production); enumerator = $production.enumerator; outcome = $production.outcome }, @{ suite = 'stranded'; label = 'unmutated'; source = (Get-StrandedSource $production); enumerator = $production.enumerator; outcome = $production.outcome })
Invoke-Suites $plainRuns -Echo
$failedCases = @(foreach ($job in $plainRuns) { foreach ($case in $job.verdicts.Keys) { if ($job.verdicts[$case] -cne 'PASS') { $job.suite + ': ' + $case } } })
$caseCount = $plainRuns[0].verdicts.Count + $plainRuns[1].verdicts.Count
if ($ProductionCommit) {
    Write-Output ('PRODUCTION AT ' + $ProductionCommit + ': cases=' + $caseCount + ' failed=' + $failedCases.Count + '; evidence run, mutations not selected; receipt ' + (Join-Path $probe 'source-receipt.json'))
    $recorded = $expected.baselines.PSObject.Properties[$ProductionCommit]
    if ($recorded) {
        $difference = @(Compare-Object -CaseSensitive @($recorded.Value.failed) $failedCases)
        if ($difference.Count -ne 0) { $difference | ForEach-Object { Write-Output ($_.SideIndicator + ' ' + $_.InputObject) }; throw 'The recorded red baseline differs: <= expected to fail but passed, => failed but not expected.' }
        Write-Output ('EXPECTED RED BASELINE REPRODUCED: exactly the ' + $failedCases.Count + ' recorded case(s) failed')
        exit 0
    }
    if ($failedCases.Count -ne 0) { exit 1 }
    exit 0
}
if ($failedCases.Count -ne 0) { throw ('Deferred-save regression failed: ' + ($failedCases -join '; ')) }

# One production line per mutation, in the generated copy only. Each must fail every named case.
$mutations = @(
    @{ id = 'D1-generic-world-text'; file = 'defer'; old = 'throw new InvalidOperationException(SaveWaitWorldPolicy.FailureMessage(state, mode.ToString(), observation?.WaitingFor, mode == requestedMode));'
       new = 'throw new InvalidOperationException("Save was not written: the native world changed while its effects were finishing.");'
       cases = @('a menu opened during the wait refuses before serialization and names the menu and the blocker', 'a loading screen during the wait is named') }
    @{ id = 'D2-fault-reported-as-cancellation'; file = 'defer'; old = 'else if (operation.Failure != null)'; new = 'else if (operation.Failure == operation.Failure && false)'
       cases = @('a begin-wait notification that throws is Faulted, not Cancelled', 'a loading screen that fails to start after the wait settles is Faulted, never ReadyToSerialize',
           'a readiness fault refuses before serialization and is reported as Faulted') }
    @{ id = 'D3-blocker-not-observed'; file = 'defer'; old = 'ObserveSaveWait(observation, readiness, now);'; new = ';'
       cases = @('a menu opened during the wait refuses before serialization and names the menu and the blocker', 'each blocker change is reported once and a settled wait serializes with its pause restored') }
    @{ id = 'D4-end-not-reported'; file = 'defer'; old = '                    ReportSaveWaitEnd(observation, operation, refused, refusedReason, clock());'; new = '                    ;'
       cases = @('queued requests during the menu each retire with their own named refusal and nothing holds afterwards', 'native cancellation while waiting reports Cancelled and releases the fence, pause and hold') }
    @{ id = 'D5-observer-not-contained'; file = 'defer'; old = 'catch { /* An unloggable observation leaves the save decision untouched. */ }'; new = 'catch { throw; }'
       cases = @('a failing logger changes no refusal, outcome, fence or pause') }
    @{ id = 'D6-hold-ignores-wait'; file = 'patch'; old = '!NativeDeferredSave.HoldsCommands(LoadingProcess.Instance)'; new = 'true'
       cases = @('a menu opened during the wait refuses before serialization and names the menu and the blocker') }
    @{ id = 'D7-queue-time-counted-as-waiting'; file = 'defer'; old = 'new SaveWaitObservation(request, label, wrappedAt, now)'; new = 'new SaveWaitObservation(request, label, wrappedAt, wrappedAt)'
       cases = @('a request queued 20 s then waiting 30.01 s times out with active-wait times and its blocker named') }
    @{ id = 'D8-condition-not-observed'; file = 'defer'; old = '() => ConditionOfReadiness(readiness)'; new = '() => string.Empty'
       cases = @('the same blocking owner changing its refusing condition is reported and the end carries the latest snapshot') }
    @{ id = 'D9-combat-not-checked-before-serialization'; file = 'defer'; old = 'if (overtaken())'; new = 'if (false)'
       cases = @('combat that begins while exploration saves wait frees orders at once and retires every one of them',
           'the step on which the last blocker settles as combat begins retires the save',
           'a queued exploration save activated in combat retires although nothing blocks it') }
    @{ id = 'D10-any-combat-overtakes'; file = 'defer'; old = 'return battlesBegun != battleAtRequest || fighting && !ReferenceEquals(player, requestedIn);'; new = 'return fighting;'
       cases = @('a deliberate combat save keeps its wait, its hold and its write in the same battle',
           'a save that released orders for combat cannot write when peace returns before its next tick') }
    @{ id = 'D11-battle-identity-ignored'; file = 'defer'; old = 'battlesBegun != battleAtRequest || fighting &&'; new = 'fighting &&'
       cases = @('a combat save that outlives its battle is written after it, or retired by the next one',
           'a combat save still queued when its battle ends never holds or enters the next one; peace seen by the save ahead',
           'an exploration retry cannot write after an intervening battle while still queued') }
    @{ id = 'D13-battle-not-seen-by-the-hold'; file = 'defer'; old = 'ObservePartyCombat(fighting);'; new = ';'
       cases = @('an overtaken save cannot restore its command hold between combat end and queue tick') }
    @{ id = 'D14-every-report-is-a-new-battle'; file = 'defer'; old = 'if (fighting && !partyFighting) battlesBegun++;'; new = 'if (fighting) battlesBegun++;'
       cases = @('one battle reported again and again is still one battle for its own save') }
    @{ id = 'D15-battle-start-not-counted'; file = 'defer'; old = 'if (fighting && !partyFighting) battlesBegun++;'; new = 'if (!fighting && partyFighting) battlesBegun++;'
       cases = @('combat that begins while exploration saves wait frees orders at once and retires every one of them') }
    @{ id = 'D16-loaded-battle-not-distinguished'; file = 'defer'; old = ' || fighting && !ReferenceEquals(player, requestedIn);'; new = ';'
       cases = @('a combat save queued behind a load is not written into the loaded battle') }
    @{ id = 'D17-not-read-again-after-retirement'; file = 'defer'; old = 'if (RetireStrandedCommands())'; new = 'if (RetireStrandedCommands() && false)'
       cases = @('readiness is read again after other code ran, and a new effect is waited for within the same bound') }
    @{ id = 'D12-hold-kept-until-retirement'; file = 'native'; old = 'operation && operation.HoldsCommands;'; new = 'operation && operation.Waiting;'
       cases = @('combat that begins while exploration saves wait frees orders at once and retires every one of them') }
)
$strandedMutations = @(
    @{ id = 'S1-stranded-attack-still-blocks'; file = 'effect'; old = 'Unsettled(command) && !IsStrandedByFinalDeath(command);'; new = 'Unsettled(command);'
       cases = @('an attacker killed for good between two hits no longer blocks a save') }
    @{ id = 'S2-any-acted-attack-exempt'; file = 'effect'; old = 'state.IsDead && state.IsFinallyDead &&'; new = 'command.IsActed &&'
       cases = @('a living attacker with the same visible state holds the save until every owed hit lands exactly once',
           'a second live attacker behind the stranded one stays protected and is the one named') }
    @{ id = 'S3-recoverable-death-exempt'; file = 'effect'; old = 'state.IsDead && state.IsFinallyDead &&'; new = 'state.IsDead &&'
       cases = @('a dead unit that is not finally dead holds the save until native death settles it') }
    @{ id = 'S4-mounted-wrapper-exempt'; file = 'effect'; old = '|| command is MountedPairAttackCommand) return false;'; new = ') return false;'
       cases = @('effects a dead unit already launched, and its mounted wrapper, stay protected') }
    @{ id = 'S6-queue-left-behind'; file = 'effect'; old = ' || executor.Commands.Queue.Contains(command)'; new = ''
       cases = @('a reaction queued behind the stranded attack is stranded with it, and is protected while its unit lives') }
    @{ id = 'S7-held-touch-still-blocks'; file = 'effect'; old = '|| command is MountedPairAttackCommand) return false;'; new = '|| command is MountedPairAttackCommand || MayStartDuringWait(command)) return false;'
       cases = @('a committed touch whose clip outlived its caster is stranded, and is protected while the caster lives') }
    @{ id = 'S5-not-retired-before-the-snapshot'; file = 'defer'; old = 'if (RetireStrandedCommands())'; new = 'if (false)'
       cases = @('the snapshot ends the stranded attack once, so a revived unit resumes nothing') }
    @{ id = 'S8-unended-command-accepted'; file = 'defer'; old = 'if (left != 0)'; new = 'if (false)'
       cases = @('a native interruption that ends nothing refuses the save before it starts, throws=True', 'a native interruption that ends nothing refuses the save before it starts, throws=False') }
    @{ id = 'S9-description-decides'; file = 'defer'; old = 'catch (Exception error) { detail = "undescribed (" + error.GetType().Name + ")"; }'; new = 'catch (Exception) { throw; }'
       cases = @('a failed description or logger cannot leave an omitted attack resumable') }
    @{ id = 'S10-interrupt-error-decides'; file = 'defer'; old = 'var remaining = owed.Value.Count(NativeSaveEffectBoundary.IsStrandedByFinalDeath);'; new = 'var remaining = failure == null ? 0 : 1;'
       cases = @('an interruption whose handler throws after the command ended is judged by the command', 'a native interruption that ends nothing refuses the save before it starts, throws=False') }
    @{ id = 'S11-not-read-again-after-events'; file = 'defer'; old = 'if (RetireStrandedCommands())'; new = 'if (RetireStrandedCommands() && false)'
       cases = @("a world replaced, or a battle begun, by a command's end refuses the save before it starts") }
    @{ id = 'S12-disabled-mod-ends-commands'; file = 'defer'; old = 'if (!Enabled) return false;'; new = ';'
       cases = @('a mod disabled while a save waits ends nothing and that save still completes') }
    @{ id = 'S13-disabled-mod-refuses-stranded'; file = 'defer'; old = 'if (!readiness.Ready || !Enabled) return readiness;'; new = 'if (!readiness.Ready) return readiness;'
       cases = @('a disabled mod leaves a stranded attack alone and saves past it; enabled again, it ends it once') }
    @{ id = 'S23-only-the-first-unit-verified'; file = 'defer'; old = 'var command = NativeSaveEffectBoundary.StrandedCommands(unit).FirstOrDefault();'; new = 'if (!ReferenceEquals(unit, Game.Instance.State.Units.First())) break; var command = NativeSaveEffectBoundary.StrandedCommands(unit).FirstOrDefault();'
       cases = @('a stranded attack that appears after the wait is never ended at the header, only refused') }
    @{ id = 'S24-stranded-not-verified-after-retirement'; file = 'defer'; old = 'EvaluateSnapshotReadiness();'; new = 'EvaluateSaveEffects();'
       cases = @("an attack stranded by a command's end is ended on the next step, without a loop") }
    @{ id = 'S25-only-the-last-unit-counted'; file = 'defer'; old = 'left += remaining;'; new = 'left = remaining;'
       cases = @('every finally dead unit and every command of each is ended, or the save is refused') }
    @{ id = 'S26-pairs-not-suspended'; file = 'world'; old = 'owner.SaveSerializationSuspended = true;'; new = ';'
       cases = @('every pair is suspended for the snapshot and released after it') }
    @{ id = 'S27-late-header-failure-not-recovered'; file = 'service'; old = 'if (scope.HeaderRefused) scope.'; new = 'if (scope.Json == null) scope.'
       cases = @('a failure after the capture, or while its own error cannot be logged, still restores the previous save') }
    @{ id = 'S28-header-error-log-not-contained'; file = 'service'; old = 'try { logger.Exception("Mounted Combat could not prepare its part of a save", error); } catch { }'; new = 'logger.Exception("Mounted Combat could not prepare its part of a save", error);'
       cases = @('a failure after the capture, or while its own error cannot be logged, still restores the previous save') }
    @{ id = 'S29-lost-fence-reaches-the-main-menu'; file = 'defer'; old = 'throw new CompletedSaveFailureException("Save was not written: charge'; new = 'throw new InvalidOperationException("Save was not written: charge'
       cases = @('a fence lost between admission and the header refuses only that save') }
    @{ id = 'S30-opening-blow-held'; file = 'patch'; old = ' || PatchBridge.Persistence.YieldToOpeningAttack(__instance)'; new = ''
       cases = @("the party's opening blow starts at once and retires every exploration save made before it") }
    @{ id = 'S31-opening-blow-overtakes-nothing'; file = 'defer'; old = '!NativeSaveEffectBoundary.OpensBattle(command)) return false;'; new = '!NativeSaveEffectBoundary.OpensBattle(command)) return false; return true;'
       cases = @("the party's opening blow starts at once and retires every exploration save made before it") }
    @{ id = 'S32-combat-save-yields-to-its-own-battle'; file = 'defer'; old = 'Game.Instance?.Player?.IsInCombat != false || '; new = ''
       cases = @("a save made during combat keeps its hold on that battle's attacks") }
    @{ id = 'S33-every-spell-opens-a-battle'; file = 'effect'; old = '(target != null ? executor.IsEnemy(target) :'; new = '(target != null ? true :'
       cases = @('orders that open no battle stay held and cost the save nothing') }
    @{ id = 'S35-mass-heal-opens-a-battle'; file = 'effect'; old = 'cast.Spell.Blueprint.EffectOnAlly != AbilityEffectOnUnit.Helpful'; new = 'true'
       cases = @('orders that open no battle stay held and cost the save nothing') }
    @{ id = 'S34-isolated-lease-kept'; file = 'service'; old = 'NativePersistenceIsolation.ObserveWorkerComplete(scope.Prepared);'; new = ';'
       cases = @('any failure while Mounted Combat prepares its part refuses only that save, fence=False') }
    @{ id = 'S14-header-trusts-the-wait'; file = 'world'; old = 'if (!EvaluateSnapshotReadiness().Ready || !AcquireWorldSaveFence(scope))'; new = 'if (!AcquireWorldSaveFence(scope))'
       cases = @('a world unsettled between the wait and the header refuses only that Quick save', 'a stranded attack that appears after the wait is never ended at the header, only refused') }
    @{ id = 'S15-header-skips-stranded'; file = 'world'; old = 'if (!EvaluateSnapshotReadiness().Ready ||'; new = 'if (!SaveEffectsReady() ||'
       cases = @('a stranded attack that appears after the wait is never ended at the header, only refused') }
    @{ id = 'S16-header-failure-reaches-the-main-menu'; file = 'service'; old = 'throw new CompletedSaveFailureException("Save was not written: Mounted'; new = 'throw new InvalidOperationException("Save was not written: Mounted'
       cases = @('any failure while Mounted Combat prepares its part refuses only that save, fence=False') }
    @{ id = 'S17-native-list-not-restored'; file = 'service'; old = 'if (scope.HeaderRefused) scope.RecoverRefusedHeader?.Invoke();'; new = ';'
       cases = @('a world unsettled between the wait and the header refuses only that Manual save') }
    @{ id = 'S18-disabled-save-not-retired'; file = 'service'; old = ': AdmitNativeSave(scoped);'; new = ': scoped;'
       cases = @("a disabled mod's save refused during a live effect costs only that save, and the next one is written", 'a save requested while disabled and refused after enabling costs only that save') }
    @{ id = 'S19-hold-lapses-at-admission'; file = 'enumerator'; old = '(Waiting || SerializationStarted && !stepped && !disposed) &&'; new = 'Waiting &&'
       cases = @('orders stay held for the rest of the tick that admits a save, and a disabled mod holds none') }
    @{ id = 'S20-battle-ignored-after-admission'; file = 'service'; old = 'if (scope.Json == null) scope.RequireOwnBattle?.Invoke();'; new = ';'
       cases = @('a battle that begins after a save is admitted refuses it up to the snapshot, already over=False', 'a battle that begins after a save is admitted refuses it up to the snapshot, already over=True') }
    @{ id = 'S21-battle-cancels-a-started-writer'; file = 'service'; old = 'if (scope.Json == null) scope.RequireOwnBattle?.Invoke();'; new = 'scope.RequireOwnBattle?.Invoke();'
       cases = @('a battle that begins once the snapshot is captured cancels nothing') }
    @{ id = 'S36-dropped-save-not-reported'; file = 'defer'; old = 'if (observation == null) ReportNeverStarted(request, label);'; new = ';'
       cases = @('saves the game drops on the way to the main menu each end by name, the queued one too, and free everything') }
    @{ id = 'S38-pause-left-behind'; file = 'patch'; old = 'InterruptedSpellPausePrefix(UnitCommand command) => !NativeSaveEffectBoundary.IsEndedForSave(command);'; new = 'InterruptedSpellPausePrefix(UnitCommand command) => true;'
       cases = @("ending a dead caster's spell asks for no pause, and every other pause stays") }
    @{ id = 'S54-other-pause-taken-back'; file = 'defer'; old = 'try { NativeSaveEffectBoundary.EndStrandedCommands(owed.Key); }'; new = 'try { NativeSaveEffectBoundary.EndStrandedCommands(owed.Key); Game.Instance.IsPaused = false; }'
       cases = @("ending a dead caster's spell asks for no pause, and every other pause stays") }
    @{ id = 'S55-caster-never-asks-again'; file = 'effect'; old = 'finally { endedForSave = null; }'; new = 'finally { }'
       cases = @("ending a dead caster's spell asks for no pause, and every other pause stays") }
    @{ id = 'S56-reaction-held-after-admission'; file = 'effect'; old = 'command is UnitAttackOfOpportunity || IsCommittedTouchDelivery(command);'; new = 'command is UnitAttackOfOpportunity && NativeDeferredSave.Waiting(LoadingProcess.Instance) || IsCommittedTouchDelivery(command);'
       cases = @('a reaction that starts in the tick that admits a save is kept: that save is refused, the blow lands once and the retry is written') }
    @{ id = 'S57-committed-touch-is-a-new-attack'; file = 'effect'; old = 'command is UnitAttackOfOpportunity || IsCommittedTouchDelivery(command);'; new = 'command is UnitAttackOfOpportunity;'
       cases = @('the waiting order table: what starts, what is held, and what each costs the save') }
    @{ id = 'S58-manual-window-forgotten'; file = 'defer'; old = 'observation?.WaitingFor, mode == requestedMode));'; new = 'observation?.WaitingFor, mode == requestedMode && scope.Requested?.Type != SaveInfo.SaveType.Manual));'
       cases = @('a manual save refused from an open window is written at its old place once the window is closed and all is settled') }
    @{ id = 'S39-queued-save-not-seen-at-unload'; file = 'native'; old = 'return ((IEnumerable)Queue.GetValue(owner)).Cast<object>().Any(record => Enumerator(record) is DeferredSaveEnumerator<object>);'; new = 'return false;'
       cases = @('the guard of the unload sees a save that waits, writes or stands in the queue, and nothing else') }
    @{ id = 'S41-drop-after-the-wait-not-settled'; file = 'defer'; old = 'if (operation?.Dropped == true && operation.SerializationStarted) SettleDropped(scope, request, label);'; new = ';'
       cases = @('a save dropped 0 frame(s) after its wait ends once, by name, and the old one is listed again, auto=False, dead attacker=False', 'a save dropped 2 frame(s) after its wait ends once, by name, and the old one is listed again, auto=True, dead attacker=True') }
    @{ id = 'S42-dropped-autosave-stays-listed'; file = 'defer'; old = 'if (scope.Prepared != null) scope.RecoverRefusedHeader?.Invoke();'; new = ';'
       cases = @('a save dropped 2 frame(s) after its wait ends once, by name, and the old one is listed again, auto=True, dead attacker=False') }
    @{ id = 'S43-written-save-called-unwritten'; file = 'defer'; old = 'if (scope.Json == null)
                {'; new = 'if (true)
                {'
       cases = @('a save dropped 2 frame(s) after its wait ends once, by name, and the old one is listed again, auto=False, dead attacker=False') }
    @{ id = 'S44-completed-save-called-dropped'; file = 'enumerator'; old = 'Dropped = !finished && Failure == null;'; new = 'Dropped = Failure == null;'
       cases = @('saves the game drops on the way to the main menu each end by name, the queued one too, and free everything') }
    @{ id = 'S45-failed-loading-forgets-the-queue'; file = 'native'; old = 'try { EndOwned(((IEnumerable)queue).Cast<object>().ToArray(), MountedPatchController.ReportAbandonedSave); }'; new = 'try { }'
       cases = @('saves queued behind a loading that fails each end by name and nothing is written, in its callback=False', 'saves queued behind a loading that fails each end by name and nothing is written, in its callback=True') }
    @{ id = 'S46-first-write-judged-by-replacements'; file = 'service'; old = 'activeSave.FirstWrite = activeSave.Requested != null && !activeSave.Requested.IsActuallySaved;'; new = 'activeSave.FirstWrite = false;'
       cases = @('a save dropped while or after it is written is told by what its worker did, first=True, still writing=False, written', 'a save dropped while or after it is written is told by what its worker did, first=True, still writing=True, written') }
    @{ id = 'S47-failed-cleanup-hides-the-drop'; file = 'enumerator'; old = 'internal bool Dropped { get; private set; }'; new = 'internal bool Dropped { get => disposed && !finished && Failure == null; private set { } }'
       cases = @('a dropped save whose cleanup fails once is still told by name, once, and is released later, first=True, still writing=False', 'a dropped save whose cleanup fails once is still told by name, once, and is released later, first=False, still writing=False') }
    @{ id = 'S48-failed-release-loses-the-outcome'; file = 'service'; old = '                ReleaseWorldAfterDrain();
            }
            finally
'; new = '                ReleaseWorldAfterDrain();
            }
            catch { throw; }
'
       cases = @('a dropped save whose cleanup fails once is still told by name, once, and is released later, first=True, still writing=True', 'a dropped save whose cleanup fails once is still told by name, once, and is released later, first=False, still writing=True') }
    @{ id = 'S49-output-taken-back-not-noticed'; file = 'outcome'; old = 'if (string.IsNullOrEmpty(preparedPath)) return NativeSaveCommitKind.NotWritten;'; new = ''
       cases = @('a save dropped while or after it is written is told by what its worker did, first=True, still writing=False, failed', 'a save dropped while or after it is written is told by what its worker did, first=True, still writing=True, failed') }
    @{ id = 'S50-broken-worker-called-complete'; file = 'outcome'; old = 'if (worker.IsFaulted || worker.IsCanceled || !descriptorSettled)'; new = 'if (false)'
       cases = @('a save dropped while or after it is written is told by what its worker did, first=True, still writing=False, fault', 'a save dropped while or after it is written is told by what its worker did, first=True, still writing=True, fault') }
    @{ id = 'S51-missing-file-called-written'; file = 'outcome'; old = 'return present ? NativeSaveCommitKind.Committed : NativeSaveCommitKind.Unconfirmed;'; new = 'return NativeSaveCommitKind.Committed;'
       cases = @('a save dropped while or after it is written is told by what its worker did, first=True, still writing=False, lost', 'a save dropped while or after it is written is told by what its worker did, first=True, still writing=True, lost') }
    @{ id = 'S52-first-write-without-its-path'; file = 'service'; old = '!committed ? null : scope.FirstWrite ? scope.Prepared.FolderName : landed;'; new = '!committed ? null : landed;'
       cases = @('a save dropped while or after it is written is told by what its worker did, first=True, still writing=True, written') }
    @{ id = 'S37-loading-screen-ignored'; file = 'defer'; old = 'var manualScreen = LoadingProcess.Instance.IsManualLoadingScreenActive;'; new = 'var manualScreen = false;'
       cases = @('two autosaves that wait for a living attacker are refused by name when a scene puts up a loading screen, and neither reaches the writer') }
    @{ id = 'S22-list-not-restored-before-the-header'; file = 'service'; old = 'catch (CompletedSaveFailureException) { scope.RecoverRefusedHeader?.Invoke(); throw; }'; new = 'catch (CompletedSaveFailureException) { throw; }'
       cases = @('a battle that begins after a save is admitted refuses it up to the snapshot, already over=False') }
)
$mutants = @(foreach ($mutation in $mutations + $strandedMutations) {
    $suite = if ($mutation.id.StartsWith('S')) { 'stranded' } else { 'wait' }
    $text = @{}; foreach ($key in $paths.Keys) { $text[$key] = $production[$key] }
    $source = $text[$mutation.file]
    $at = $source.IndexOf($mutation.old)
    if ($at -lt 0 -or $source.IndexOf($mutation.old, $at + 1) -ge 0) { throw ('Mutation target is not unique: ' + $mutation.id) }
    $text[$mutation.file] = $source.Substring(0, $at) + $mutation.new + $source.Substring($at + $mutation.old.Length)
    @{ suite = $suite; label = $mutation.id; cases = $mutation.cases; enumerator = $text.enumerator; outcome = $text.outcome; source = $(if ($suite -ceq 'wait') { Get-WaitSource $text } else { Get-StrandedSource $text }) }
})
Invoke-Suites $mutants
$killed = 0
foreach ($mutant in $mutants) {
    $survivors = @($mutant.cases | Where-Object { $mutant.verdicts[$_] -cne 'FAIL' })
    if ($survivors.Count -ne 0) { throw ('Mutation ' + $mutant.label + ' survived: ' + ($survivors -join '; ')) }
    $killed++
    Write-Output ('KILLED ' + $mutant.label + ' (' + $mutant.cases.Count + ' named case(s) failed)')
}
Write-Output ('DEFERRED SAVE WAIT MUTATIONS KILLED=' + $killed + ' OF ' + $mutants.Count + '; generated copies only, worktree unchanged')

# Review of 0b4b8fa4: the production readiness evaluation against the v0.2.14 predicate it replaced.
$baselineCommit = $equivalenceBaseline
$baselineDefer = (& git -C $repo show ($baselineCommit + ':src/KingmakerMountedCombat/Integration/MountedDeferredSave.cs')) -join "`n"
if ($LASTEXITCODE -ne 0 -or -not $baselineDefer) { throw 'Baseline 61519031 MountedDeferredSave.cs is unavailable.' }
$baselineMember = (Get-ActualMember $baselineDefer 'internal bool SaveEffectsReady()').Replace('internal bool SaveEffectsReady()', 'internal bool BaselineSaveEffectsReady()')
$equivalence = [IO.File]::ReadAllText($equivalenceTemplate).
    Replace('__READINESS_TYPE__', (Get-ActualMember $production.defer 'internal struct SaveReadiness')).
    Replace('__READY_METHOD__', (Get-ActualMember $production.defer 'internal bool SaveEffectsReady()')).
    Replace('__EVALUATE_METHOD__', (Get-ActualMember $production.defer 'internal SaveReadiness EvaluateSaveEffects()')).
    Replace('__BASELINE_METHOD__', $baselineMember)
if ($equivalence -match '__[A-Z_]+__') { throw 'An unspliced placeholder remains in the readiness equivalence harness.' }
$equivalenceDirectory = Join-Path $probe 'equivalence'
[void][IO.Directory]::CreateDirectory($equivalenceDirectory)
$equivalencePath = Join-Path $equivalenceDirectory 'SaveReadinessEquivalence.cs'
[IO.File]::WriteAllText($equivalencePath, $equivalence)
$equivalenceExe = Join-Path $equivalenceDirectory 'SaveReadinessEquivalence.exe'
$compile = & $compiler /nologo /target:exe /langversion:7.3 /nowarn:0649,0169,0414 "/out:$equivalenceExe" $equivalencePath @domain 2>&1
if ($LASTEXITCODE -ne 0) { $compile | Out-Host; throw 'Readiness equivalence harness compilation failed.' }
& $equivalenceExe | Write-Output
if ($LASTEXITCODE -ne 0) { throw 'Readiness equivalence against the baseline failed.' }
