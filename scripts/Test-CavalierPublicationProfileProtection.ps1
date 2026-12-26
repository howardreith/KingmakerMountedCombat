[CmdletBinding()]
param()
# Cavalier Sprint 01 bond (owner review, 2026-12-13): the guarded lab-only cavalier-private-publication run is protected by the
# existing profile machinery (New-KmcPersistenceProfileSnapshot, Restore-KmcPersistenceStartupSettings,
# Assert-KmcPersistenceProfileUnchanged): UMM Params.xml, PlayerPrefs and the game profile are captured before launch and
# restored and verified in settlement, and any difference fails the run. This test pins the launcher wiring and drives the
# real snapshot and restoration functions in a sandbox (temporary profile, game root and backups; the lock, the process check
# and the PlayerPrefs reader are replaced, as Test-Chunk7ProfileAreasIsolation.ps1 does). Nothing here reads or writes the
# real registry, profile, Mods or game. Not native evidence.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$runtime = Join-Path $PSScriptRoot 'runtime'
. (Join-Path $runtime 'RuntimeHarness.Common.ps1')
. (Join-Path $runtime 'PersistenceProfileProtection.ps1')

$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }

# ---- The launcher wiring, read through the PowerShell parser (line endings and formatting do not matter).
$launcherPath = Join-Path $runtime 'Invoke-KingmakerRuntimeScenario.ps1'
$tokens = $null; $parseErrors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($launcherPath, [ref]$tokens, [ref]$parseErrors)
Check ($null -eq $parseErrors -or @($parseErrors).Count -eq 0) 'the launcher parses'
$captures = @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -ceq '$profileSnapshot' -and $n.Right.Extent.Text -like 'New-KmcPersistenceProfileSnapshot *' }, $true))
Check ($captures.Count -eq 1) 'the launcher captures the profile snapshot in exactly one place'
function Get-ConditionalAncestors($Node) {
    $found = @(); $n = $Node.Parent
    while ($null -ne $n) {
        if ($n -is [System.Management.Automation.Language.IfStatementAst] -or $n -is [System.Management.Automation.Language.LoopStatementAst] -or
            $n -is [System.Management.Automation.Language.SwitchStatementAst] -or $n -is [System.Management.Automation.Language.ScriptBlockExpressionAst] -or
            $n -is [System.Management.Automation.Language.FunctionDefinitionAst]) { $found += $n }
        $n = $n.Parent
    }
    return ,$found
}
$guard = $null; $outerConditionals = @()
if ($captures.Count -eq 1) {
    $node = $captures[0].Parent
    while ($null -ne $node) {
        if ($node -is [System.Management.Automation.Language.IfStatementAst] -or $node -is [System.Management.Automation.Language.LoopStatementAst] -or
            $node -is [System.Management.Automation.Language.SwitchStatementAst] -or $node -is [System.Management.Automation.Language.ScriptBlockExpressionAst]) {
            if ($null -eq $guard -and $node -is [System.Management.Automation.Language.IfStatementAst]) { $guard = $node } else { $outerConditionals += $node }
        }
        $node = $node.Parent
    }
}
Check ($null -ne $guard -and $guard.Clauses.Count -eq 1 -and $null -eq $guard.ElseClause -and $outerConditionals.Count -eq 0) 'the capture sits under exactly one condition and no other conditional, loop or script block (no save-backed or other outer gate)'
function Test-SnapshotSelected([string]$ScenarioName, [bool]$BaseGame) {
    $Scenario = $ScenarioName; $BaseGameOnly = $BaseGame; $isCavalierPublic = Test-KmcPublicScenario $ScenarioName
    return [bool](& ([scriptblock]::Create($guard.Clauses[0].Item1.Extent.Text)))
}
if ($null -ne $guard) {
    Check (Test-SnapshotSelected 'cavalier-private-publication' $false) 'the condition, evaluated, selects the no-save Cavalier publication run'
    Check (Test-SnapshotSelected 'cavalier-outfit-photo' $false) 'the condition, evaluated, selects the no-save Cavalier outfit pictures'
    Check (Test-SnapshotSelected 'cavalier-public-create' $false) 'the condition, evaluated, selects the runs with the public offer'
    Check ((Test-SnapshotSelected 'cavalier-mammoth-save' $false) -and (Test-SnapshotSelected 'cavalier-mammoth-cold' $false) -and !(Test-SnapshotSelected 'Cavalier-Mammoth-Cold' $false)) 'the comparison has the same protection and exact scenario checks'
    Check (-not (Test-SnapshotSelected 'mod-load-smoke' $false)) 'the condition, evaluated, still leaves the mod-load smoke without a snapshot'
    Check ((Test-SnapshotSelected 'persistence-p06-load' $false) -and (Test-SnapshotSelected 'mod-load-smoke' $true) -and -not (Test-SnapshotSelected 'Cavalier-Private-Publication' $false)) 'the condition keeps the earlier selections and compares the Cavalier name case-sensitively'
}
$launchCall = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -ceq 'Invoke-KmcFinalizeF1GameStart' }, $true)
Check ($captures.Count -eq 1 -and $null -ne $launchCall -and $captures[0].Extent.StartOffset -lt $launchCall.Extent.StartOffset) 'the snapshot is captured before the game starts'
$settlement = @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.IfStatementAst] -and $n.Clauses[0].Item1.Extent.Text -ceq '$processExited-and$null-ne$profileSnapshot' }, $true))
$settlementText = if ($settlement.Count -eq 1) { $settlement[0].Extent.Text } else { '' }
Check ($settlement.Count -eq 1 -and $settlementText.Contains('Restore-KmcPersistenceStartupSettings -Lock $lock -Snapshot $profileSnapshot') -and $settlementText.Contains('Wait-KmcPersistenceProfileUnchanged $profileSnapshot')) 'settlement restores and verifies UMM parameters, PlayerPrefs and the profile whenever a snapshot exists and the game has exited'
Check ($settlement.Count -eq 1 -and (Get-ConditionalAncestors $settlement[0]).Count -eq 0) 'the settlement block itself sits under no other condition, loop, function or script block (no save-backed-only settlement)'
$settleStatements = @(if ($settlement.Count -eq 1) { $settlement[0].Clauses[0].Item2.Statements })
Check ($settleStatements.Count -eq 2 -and $settleStatements[0] -is [System.Management.Automation.Language.TryStatementAst] -and $settleStatements[1] -is [System.Management.Automation.Language.TryStatementAst] -and
    $settleStatements[0].Body.Extent.Text.Contains('Restore-KmcPersistenceStartupSettings') -and $settleStatements[1].Body.Extent.Text.Contains('profile-cache-changes.json')) 'restoration and the receipt are the settlement block''s own two statements, nested in nothing else'
$settleTry = if ($settleStatements.Count -ge 1) { $settleStatements[0] } else { $null }
$verifiedSet = @(if ($null -ne $settleTry) { $settleTry.Body.Statements | Where-Object { $_.Extent.Text -ceq '$profileVerified=$true' } })
$waitAt = if ($null -ne $settleTry) { @($settleTry.Body.Statements | ForEach-Object { $_.Extent.Text }).IndexOf('$profileCacheChanges=@(Wait-KmcPersistenceProfileUnchanged $profileSnapshot)') } else { -1 }
$markerStatement = if ($waitAt -ge 0 -and @($settleTry.Body.Statements).Count -gt $waitAt + 1) { @($settleTry.Body.Statements)[$waitAt + 1].Extent.Text } else { '' }
Check ($markerStatement -ceq "if(`$isCavalierPublic-or`$Scenario-cin@('cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold')){Write-KmcJsonAtomic (Join-Path `$evidenceRoot 'cavalier-profile-settled.json') ([ordered]@{schemaVersion=1;runId=`$actualRunId;profileRestoredAndVerified=`$true})}") 'the Cavalier settled marker is written right after the profile verification succeeds and before the flag (so any earlier failure leaves no marker)'
Check ($verifiedSet.Count -eq 1 -and $waitAt -ge 0 -and @($settleTry.Body.Statements).Count -gt $waitAt + 2 -and @($settleTry.Body.Statements)[$waitAt + 2].Extent.Text -ceq '$profileVerified=$true' -and
    $settleTry.CatchClauses.Count -eq 1 -and $settleTry.CatchClauses[0].Body.Extent.Text.Contains('$saveProtection=$false')) 'verification is marked complete only after the profile check succeeds, and a failure clears saveProtectionPassed'
$flagAssignments = @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -ceq '$profileVerified' }, $true))
$flagInit = @($flagAssignments | Where-Object { $_.Extent.Text -ceq '$profileVerified=$false' -and $_.Parent -is [System.Management.Automation.Language.NamedBlockAst] -and $_.Parent.Parent -eq $ast })
Check ($flagAssignments.Count -eq 2 -and $flagInit.Count -eq 1 -and $verifiedSet.Count -eq 1 -and $settlement.Count -eq 1 -and $flagInit[0].Extent.StartOffset -lt $settlement[0].Extent.StartOffset -and
    $settlementText.Contains('profileBytesRestoredExactly=($profileVerified-and$profileCacheChanges.Count-eq0)')) 'the receipt reports exact restoration only after a completed verification (initialised exactly $false at script level before settlement, set $true in one place)'
Check (@($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.IfStatementAst] -and $n.Extent.Text.Contains('}elseif(-not$launchIssued){$processExited=$true}') }, $true)).Count -ge 1) 'a launch that was never issued counts as exited, so the snapshot is restored on a failed launch too'
$resultReader = [IO.File]::ReadAllText((Join-Path $runtime 'Test-RuntimeResult.ps1'))
Check ($resultReader.Contains("if (`$result.saveProtectionPassed -ne `$true) { throw 'Runtime result does not prove no-save protection.' }")) 'the final reader refuses a no-save result without saveProtectionPassed'

# ---- The real snapshot and restoration functions in a sandbox.
$script:root = Join-Path ([IO.Path]::GetTempPath()) ('kmc-cavalier-profile-' + [Guid]::NewGuid().ToString('N'))
$script:prefs = '[]'
function Get-KmcLabRoot { return $script:root }
function Assert-KmcRuntimeLockOwner($Lock) { if ($null -eq $Lock -or $Lock.RunId -cne 'cavalier-profile' -or $Lock.Token -cne ('c' * 64)) { throw 'Test lock differs.' }; return $Lock }
function Assert-KmcNoGameProcesses {}
function Get-KmcPersistencePlayerPrefs { return $script:prefs }
function New-Sandbox([string]$Name, [string]$ParamsText = '<Params><ModParams Id="KingmakerMountedCombat" Enabled="true" /></Params>') {
    $base = Join-Path $script:root $Name
    $profile = Join-Path $base 'profile'; $save = Join-Path $profile 'Saved Games'
    $game = Join-Path $base 'game'; $params = Join-Path $game 'Kingmaker_Data/Managed/UnityModManager/Params.xml'
    $backup = Join-Path $base 'backups'
    foreach ($directory in @($save, (Split-Path $params), $backup)) { [void][IO.Directory]::CreateDirectory($directory) }
    [IO.File]::WriteAllText((Join-Path $profile 'settings.json'), '{"volume":1}')
    [IO.File]::WriteAllText($params, $ParamsText)
    $intake = Join-Path $script:root 'environment-intake.json'
    if (Test-Path -LiteralPath $intake) { Remove-Item -LiteralPath $intake -Force }
    Write-KmcJsonAtomic $intake ([ordered]@{ requestedLayout = [ordered]@{ kingmakerSaveRoot = $save; kingmakerInstallDir = $game } })
    $lock = [pscustomobject]@{ RunId = 'cavalier-profile'; Token = ('c' * 64) }
    $snapshot = New-KmcPersistenceProfileSnapshot -Lock $lock -SaveRoot $save -GameRoot $game -BackupRoot $backup
    return [pscustomobject]@{ lock = $lock; snapshot = $snapshot; backup = $backup; params = $params; profile = $profile }
}
function Invoke-Restore($Sandbox) {
    Restore-KmcPersistenceStartupSettings -Lock $Sandbox.lock -Snapshot $Sandbox.snapshot -BackupRoot $Sandbox.backup `
        -ExpectedCurrentParamsSha256 (Get-KmcSha256 $Sandbox.snapshot.paramsPath) -ExpectedCurrentPrefsSha256 (Get-KmcTextSha256 (Get-KmcPersistencePlayerPrefs)) -Confirm:$false
}
try {
    # A failed launch (the game never ran): restoration is an exact no-op and the profile verifies unchanged.
    $s = New-Sandbox 'failed-launch'
    $paramsBefore = Get-KmcSha256 $s.params
    $restoreError = $null; try { Invoke-Restore $s; [void](Assert-KmcPersistenceProfileUnchanged $s.snapshot) } catch { $restoreError = $_.Exception.Message }
    Check ($null -eq $restoreError -and (Get-KmcSha256 $s.params) -ceq $paramsBefore -and (Test-Path -LiteralPath (Join-Path $s.backup 'profile-cavalier-profile/Params.xml'))) ('a failed launch restores exactly and the profile verifies unchanged (snapshot backup kept)' + $(if ($restoreError) { ': ' + $restoreError } else { '' }))

    # An unadmitted UMM parameters change: refused, and the current file is left as found (no overwrite on a refused check).
    $s = New-Sandbox 'params-changed'
    [IO.File]::WriteAllText($s.params, '<Params><ModParams Id="SomethingElse" Enabled="false" /></Params>')
    $changedHash = Get-KmcSha256 $s.params
    $refused = $false; try { Invoke-Restore $s } catch { $refused = $true }
    Check ($refused -and (Get-KmcSha256 $s.params) -ceq $changedHash) 'an unadmitted UMM parameters change is refused (the run fails) and the file is not overwritten'

    # An unexpected new profile file: refused by the profile verification (the run fails).
    $s = New-Sandbox 'profile-changed'
    [IO.File]::WriteAllText((Join-Path $s.profile 'unexpected.txt'), 'written during the run')
    $refusedProfile = $false; try { Invoke-Restore $s; [void](Assert-KmcPersistenceProfileUnchanged $s.snapshot) } catch { $refusedProfile = $true }
    Check $refusedProfile 'an unexpected profile change is refused by the verification (the run fails)'

    # A changed profile file: refused too.
    $s = New-Sandbox 'profile-edited'
    [IO.File]::WriteAllText((Join-Path $s.profile 'settings.json'), '{"volume":0}')
    $refusedEdit = $false; try { Invoke-Restore $s; [void](Assert-KmcPersistenceProfileUnchanged $s.snapshot) } catch { $refusedEdit = $true }
    Check $refusedEdit 'an edited profile file is refused by the verification (the run fails)'

    # PlayerPrefs that changed between the review and the overwrite: refused as stale (no registry write is reached).
    $s = New-Sandbox 'prefs-stale'
    $expectedPrefs = Get-KmcTextSha256 (Get-KmcPersistencePlayerPrefs)
    $script:prefs = '[{"name":"x","value":"AA=="}]'
    $refusedPrefs = $false; $prefsMessage = ''
    try {
        Restore-KmcPersistenceStartupSettings -Lock $s.lock -Snapshot $s.snapshot -BackupRoot $s.backup -ExpectedCurrentParamsSha256 (Get-KmcSha256 $s.snapshot.paramsPath) -ExpectedCurrentPrefsSha256 $expectedPrefs -Confirm:$false
    } catch { $refusedPrefs = $true; $prefsMessage = $_.Exception.Message }
    $script:prefs = '[]'
    Check ($refusedPrefs -and $prefsMessage -like '*refusing a stale overwrite*') 'PlayerPrefs that changed after the restoration review are refused as stale before any write'

    # UMM's ordinary startup may advance LastUpdateCheck (the recovery patch for cavalier-publication-07eb49ba-live-1). Synthetic
    # Params.xml in UMM's shape; the observed values are the failed run's exact stamps. An admitted change is restored to the original
    # bytes; a refused one leaves the current bytes alone.
    function New-UmmParams([string]$Stamp, [switch]$SkipIntro, [string]$CheckUpdates = '1', [switch]$DuplicateStamp) {
        $mods = '    <Mod Id="KingmakerMountedCombat" Enabled="true"><Hotkey><keyCode>None</keyCode><modifiers>0</modifiers></Hotkey></Mod>'
        if ($SkipIntro) { $mods += "`r`n" + '    <Mod Id="SkipIntro" Enabled="true"><Hotkey><keyCode>None</keyCode><modifiers>0</modifiers></Hotkey></Mod>' }
        $stampXml = '  <LastUpdateCheck>' + $Stamp + '</LastUpdateCheck>'
        if ($DuplicateStamp) { $stampXml += "`r`n" + $stampXml }
        return '<?xml version="1.0" encoding="utf-8"?>' + "`r`n" + '<Param xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">' + "`r`n" +
            '  <CheckUpdates>' + $CheckUpdates + '</CheckUpdates>' + "`r`n" + $stampXml + "`r`n" + '  <ModParams>' + "`r`n" + $mods + "`r`n" + '  </ModParams>' + "`r`n" + '</Param>'
    }
    $observedBefore = '2026-12-09T12:29:11.275822-05:00'; $observedAfter = '2026-12-13T14:52:43.5569735-05:00'
    function Test-UmmDelta([string]$Name, [string]$Before, [string]$After, [bool]$Admitted, [string]$Refusal = '') {
        $box = New-Sandbox ('umm-' + $Name) $Before
        [IO.File]::WriteAllText($box.params, $After)
        $originalBytes = [IO.File]::ReadAllBytes((Join-Path $box.backup 'profile-cavalier-profile/Params.xml'))
        $currentBytes = [IO.File]::ReadAllBytes($box.params)
        $message = ''; try { Invoke-Restore $box } catch { $message = $_.Exception.Message }
        $now = [IO.File]::ReadAllBytes($box.params)
        if ($Admitted) { return ($message -ceq '' -and [Convert]::ToBase64String($now) -ceq [Convert]::ToBase64String($originalBytes)) }
        return ($message -ceq $Refusal -and [Convert]::ToBase64String($now) -ceq [Convert]::ToBase64String($currentBytes))
    }
    Check (Test-UmmDelta 'observed' (New-UmmParams $observedBefore -SkipIntro) (New-UmmParams $observedAfter -SkipIntro) $true) 'the observed forward LastUpdateCheck with SkipIntro already installed is admitted and the original bytes are restored'
    Check (Test-UmmDelta 'append' (New-UmmParams $observedBefore) (New-UmmParams $observedAfter -SkipIntro) $true) 'a forward LastUpdateCheck plus the legitimate SkipIntro append is admitted and the original bytes are restored'
    Check (Test-UmmDelta 'unchanged' (New-UmmParams $observedBefore -SkipIntro) (New-UmmParams $observedBefore -SkipIntro) $true) 'unchanged parameters pass and stay byte-identical'
    Check (Test-UmmDelta 'backwards' (New-UmmParams $observedAfter -SkipIntro) (New-UmmParams $observedBefore -SkipIntro) $false 'UMM LastUpdateCheck moved backwards.') 'a LastUpdateCheck moved backwards is refused and the current bytes are left alone'
    Check (Test-UmmDelta 'malformed' (New-UmmParams $observedBefore -SkipIntro) (New-UmmParams 'not-a-time' -SkipIntro) $false 'UMM LastUpdateCheck is not a valid xs:dateTime.') 'a malformed changed LastUpdateCheck is refused and the current bytes are left alone'
    Check (Test-UmmDelta 'duplicate' (New-UmmParams $observedBefore -SkipIntro) (New-UmmParams $observedAfter -SkipIntro -DuplicateStamp) $false 'UMM parameter delta is outside the observed native startup append.') 'a duplicated changed LastUpdateCheck is not stepped (the forward rule needs exactly one stamp on each side) and is refused and the current bytes are left alone'
    Check (Test-UmmDelta 'unrelated' (New-UmmParams $observedBefore -SkipIntro) (New-UmmParams $observedAfter -SkipIntro -CheckUpdates '0') $false 'UMM parameter delta is outside the observed native startup append.') 'an unrelated edit alongside a forward LastUpdateCheck is refused and the current bytes are left alone'

    # A late exit defers profile restoration to Recover-KmcPersistenceProfile -AfterTransactionRecovery, which needs
    # Assert-KmcCompletedTransactionRecovery to admit the completed transaction. The no-save Cavalier run has no save receipt.
    $stateRoot = Join-Path $script:root 'recovery/state'; $evidence = Join-Path $script:root 'recovery/evidence'
    $saveDigest = 'a' * 64
    $s = New-Sandbox 'recovery'
    function Set-RecoveryState([string]$Mode, [string]$Smoke, [string]$RestoredSaves, [switch]$WithSaveReceipt) {
        if ([IO.Directory]::Exists($stateRoot)) { [IO.Directory]::Delete($stateRoot, $true) }
        $combined = [ordered]@{ schemaVersion = 1; runId = 'cavalier-profile'; token = ('c' * 64); mode = $Mode; phase = 'restored'; preparedAtUtc = '2026-12-13T00:00:00.0000000+00:00'
            liveModsRoot = 'C:\mods'; saveRoot = 'C:\saves'; modsDigestBefore = ('b' * 64); saveInventoryDigestBefore = $saveDigest
            restoreAttemptedAtUtc = '2026-12-13T00:01:00.0000000+00:00'; modsRestored = $true; saveProtectionPassed = $true; baselineImmutable = $true; workingRestored = $true
            saveWriteAllowlistPassed = $true; restoredModsDigest = ('b' * 64); restoredSaveInventoryDigest = $RestoredSaves; restorationErrors = @(); restoredAtUtc = '2026-12-13T00:01:00.0000000+00:00' }
        if ($Smoke) { $combined['startupSmokeScenario'] = $Smoke }
        Write-KmcJsonAtomic (Get-KmcRunTransactionStatePath $stateRoot 'cavalier-profile') $combined
        Write-KmcJsonAtomic (Get-KmcTransactionStatePath $stateRoot 'cavalier-profile') ([ordered]@{ runId = 'cavalier-profile'; token = ('c' * 64); phase = 'restored' })
        if ($WithSaveReceipt) { Write-KmcJsonAtomic (Get-KmcSaveTransactionStatePath $stateRoot 'cavalier-profile') ([ordered]@{ runId = 'cavalier-profile'; token = ('c' * 64); phase = 'restored' }) }
    }
    function Test-Recovery { try { [void](Assert-KmcCompletedTransactionRecovery -StateRoot $stateRoot -EvidenceRoot $evidence -RunId 'cavalier-profile' -Snapshot $s.snapshot); return '' } catch { return $_.Exception.Message } }
    Set-RecoveryState 'no-save-v1' 'cavalier-private-publication' $saveDigest
    $message = Test-Recovery
    Check ($message -ceq '') ('a completed no-save Cavalier transaction is admitted for post-transaction profile recovery without a save receipt' + $(if ($message) { ': ' + $message } else { '' }))
    Set-RecoveryState 'no-save-v1' 'cavalier-private-publication' ('d' * 64)
    Check ((Test-Recovery) -like '*no exact save inventory proof*') 'the no-save Cavalier admission refuses restored save metadata that differs from the pre-run inventory'
    Set-RecoveryState 'no-save-v1' 'cavalier-private-publication' $saveDigest -WithSaveReceipt
    Check ((Test-Recovery) -like '*found a save transaction*') 'a save receipt for the no-save Cavalier run is ambiguous and refused'
    Set-RecoveryState 'no-save-v1' 'cavalier-private-publication' $saveDigest
    Write-KmcJsonAtomic (Join-Path $evidence 'cavalier-profile/cavalier-profile-settled.json') ([ordered]@{ schemaVersion = 1; runId = 'cavalier-profile'; profileRestoredAndVerified = $true })
    $replay = Test-Recovery
    Remove-Item -LiteralPath (Join-Path $evidence 'cavalier-profile/cavalier-profile-settled.json') -Force
    Check ($replay -like '*already settled its profile*') 'a Cavalier run whose launcher settled and verified its profile (settled marker) is never replayed by post-transaction recovery'
    Write-KmcJsonAtomic (Join-Path $evidence 'cavalier-profile/profile-cache-changes.json') ([ordered]@{ schemaVersion = 1; runId = 'cavalier-profile' })
    $refusedSettlement = Test-Recovery
    Remove-Item -LiteralPath (Join-Path $evidence 'cavalier-profile/profile-cache-changes.json') -Force
    Check ($refusedSettlement -ceq '') 'a Cavalier run whose settlement was refused (receipt written, no settled marker) is still admitted for recovery'
    Set-RecoveryState 'no-save-v1' 'mod-load-smoke' $saveDigest
    Check ((Test-Recovery) -ceq 'Post-transaction profile recovery has no save transaction receipt.') 'every other run still needs its save receipt (the mod-load smoke shape is not admitted)'
    Set-RecoveryState 'save-backed-v2' '' $saveDigest -WithSaveReceipt
    Check ((Test-Recovery) -ceq '') 'a save-backed run with both receipts is still admitted'
}
finally {
    if ([IO.Directory]::Exists($script:root)) { [IO.Directory]::Delete($script:root, $true) }
}

# ---- The exact observed display reset of cavalier-create-a7dcbad7-live-1 (run-pinned; restored to the snapshot), through the real rule.
$displayRun = 'cavalier-create-a7dcbad7-live-1'
function New-DisplayPrefs([long]$Height, [string]$Resolution, [string]$Session = 'MjMzOAA=') {
    ConvertTo-Json -Compress -Depth 4 -InputObject @(
        [ordered]@{ name = 'Screenmanager Resolution Height_h2627697771'; kind = 'DWord'; value = $Height },
        [ordered]@{ name = 'Screenmanager Resolution Width_h182942802'; kind = 'DWord'; value = 1920 },
        [ordered]@{ name = 'ScreenResolution_h2617989511'; kind = 'Binary'; value = $Resolution },
        [ordered]@{ name = 'unity.player_session_count_h922449978'; kind = 'Binary'; value = $Session })
}
function Refuses([scriptblock]$Block) { try { & $Block | Out-Null; $false } catch { $true } }
$observed = @(Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson (New-DisplayPrefs 1080 'OAA=' 'MjMzOQA=') -ObservedResetRunId $displayRun)
$height = @($observed | Where-Object { $_.name -ceq 'Screenmanager Resolution Height_h2627697771' })
$resolution = @($observed | Where-Object { $_.name -ceq 'ScreenResolution_h2617989511' })
Check ($observed.Count -eq 3 -and $height.Count -eq 1 -and [string]$height[0].kind -ceq 'DWord' -and [long]$height[0].before -eq 1200 -and [long]$height[0].after -eq 1080 -and
    $resolution.Count -eq 1 -and $null -eq $resolution[0].PSObject.Properties['kind'] -and [string]$resolution[0].before -ceq 'MAA=') 'the run-pinned display reset is admitted with its exact before values (DWord kept as DWord) beside the session count'
Check (Refuses { Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson (New-DisplayPrefs 1080 'OAA=') -ObservedResetRunId 'cavalier-create-other-live-1' }) 'the same display delta in any other run is refused'
Check (Refuses { Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson (New-DisplayPrefs 720 'MAA=') -ObservedResetRunId $displayRun }) 'another height in the pinned run is refused'
Check (Refuses { Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson (New-DisplayPrefs 1200 'MQA=') -ObservedResetRunId $displayRun }) 'another resolution index in the pinned run is refused'
$widthChanged = (New-DisplayPrefs 1200 'MAA=').Replace('"value":1920', '"value":1280')
Check (Refuses { Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson $widthChanged -ObservedResetRunId $displayRun }) 'an unpinned display key (width) in the pinned run is refused'
$kindChanged = (New-DisplayPrefs 1080 'OAA=').Replace('"kind":"DWord","value":1080', '"kind":"Binary","value":"MTA4MAA="')
Check (Refuses { Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson $kindChanged -ObservedResetRunId $displayRun }) 'a changed value kind in the pinned run is refused'
foreach ($pinned in @('cavalier-paladin-ac422b9b-live-1', 'cavalier-paladin-closeout-live-2')) {
    $pinnedChanges = @(Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson (New-DisplayPrefs 1080 'OAA=' 'MjMzOQA=') -ObservedResetRunId $pinned)
    Check ($pinnedChanges.Count -eq 3) ('the same exact display reset is admitted for the pinned run ' + $pinned)
}
Check (Refuses { Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson (New-DisplayPrefs 1080 'OAA=') -ObservedResetRunId 'cavalier-paladin-closeout-live-3' }) 'an unpinned later run is refused'
Check (Refuses { Get-KmcPersistencePreferenceChanges -BeforeJson (New-DisplayPrefs 1200 'MAA=') -AfterJson (New-DisplayPrefs 1080 'OAA=') -ObservedResetRunId 'cavalier-isolated-paladin' }) 'a scenario name is not a run pin'
# The typed writer itself, against a temporary key this test creates and deletes (never the game's key).
$tempName = 'Software\KmcProfileProtectionTest-' + [Guid]::NewGuid().ToString('N')
$tempKey = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($tempName)
try {
    $tempKey.SetValue('Screenmanager Resolution Height_h2627697771', 1080, [Microsoft.Win32.RegistryValueKind]::DWord)
    $tempKey.SetValue('ScreenResolution_h2617989511', [Convert]::FromBase64String('OAA='), [Microsoft.Win32.RegistryValueKind]::Binary)
    Set-KmcPersistencePreferenceChanges $tempKey $observed
    $heightKind = $tempKey.GetValueKind('Screenmanager Resolution Height_h2627697771'); $height = $tempKey.GetValue('Screenmanager Resolution Height_h2627697771')
    $resKind = $tempKey.GetValueKind('ScreenResolution_h2617989511'); $res = [Convert]::ToBase64String([byte[]]$tempKey.GetValue('ScreenResolution_h2617989511'))
    $sessionKind = $tempKey.GetValueKind('unity.player_session_count_h922449978'); $session = [Convert]::ToBase64String([byte[]]$tempKey.GetValue('unity.player_session_count_h922449978'))
    Check ($heightKind -eq [Microsoft.Win32.RegistryValueKind]::DWord -and [int]$height -eq 1200 -and $resKind -eq [Microsoft.Win32.RegistryValueKind]::Binary -and $res -ceq 'MAA=' -and
        $sessionKind -eq [Microsoft.Win32.RegistryValueKind]::Binary -and $session -ceq 'MjMzOAA=') 'the typed writer restores the DWord as a DWord with its original value and every Binary change as Binary'
}
finally { $tempKey.Dispose(); [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($tempName, $false) }
Check ($null -eq [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($tempName)) 'the temporary test key is removed'

Write-Output ('CAVALIER PUBLICATION PROFILE PROTECTION PASS=' + $script:pass + ' FAIL=' + $script:fail + '; launcher wiring and the real profile functions in a sandbox, not a native run')
if ($script:fail -ne 0) { exit 1 }
exit 0
