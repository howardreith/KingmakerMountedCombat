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

# ---- The launcher wiring (source patterns).
$launcher = [IO.File]::ReadAllText((Join-Path $runtime 'Invoke-KingmakerRuntimeScenario.ps1'))
$snapshotLine = @($launcher -split "`r`n" | Where-Object { $_ -match '^\s*if\(\$BaseGameOnly-or\$Scenario -cin @\(' })
Check ($snapshotLine.Count -eq 1 -and $snapshotLine[0].EndsWith("-or`$Scenario-ceq'cavalier-private-publication'){") -and $snapshotLine[0] -notmatch "'mod-load-smoke'") 'the Cavalier publication run takes the profile snapshot (the mod-load smoke still does not)'
$snapshotAt = $launcher.IndexOf("-or`$Scenario-ceq'cavalier-private-publication'){")
Check ($snapshotAt -gt 0 -and $snapshotAt -lt $launcher.IndexOf('Invoke-KmcFinalizeF1GameStart -RepoRoot')) 'the snapshot is taken before the game starts'
Check ($launcher.Contains('if($processExited-and$null-ne$profileSnapshot){') -and $launcher.Contains('Restore-KmcPersistenceStartupSettings -Lock $lock -Snapshot $profileSnapshot') -and
    $launcher.Contains('$profileCacheChanges=@(Wait-KmcPersistenceProfileUnchanged $profileSnapshot)')) 'settlement restores and verifies UMM parameters, PlayerPrefs and the profile whenever a snapshot exists'
Check ($launcher.Contains('catch{$errors.Add($_.Exception.Message);$saveProtection=$false}') -and $launcher.Contains('saveProtectionPassed=$saveProtection')) 'a restoration or verification failure is an error and clears saveProtectionPassed (no PASS)'
Check ($launcher.Contains('}elseif(-not$launchIssued){$processExited=$true}')) 'a launch that was never issued counts as exited, so the snapshot is restored on a failed launch too'
$resultReader = [IO.File]::ReadAllText((Join-Path $runtime 'Test-RuntimeResult.ps1'))
Check ($resultReader.Contains("if (`$result.saveProtectionPassed -ne `$true) { throw 'Runtime result does not prove no-save protection.' }")) 'the final reader refuses a no-save result without saveProtectionPassed'

# ---- The real snapshot and restoration functions in a sandbox.
$script:root = Join-Path ([IO.Path]::GetTempPath()) ('kmc-cavalier-profile-' + [Guid]::NewGuid().ToString('N'))
$script:prefs = '[]'
function Get-KmcLabRoot { return $script:root }
function Assert-KmcRuntimeLockOwner($Lock) { if ($null -eq $Lock -or $Lock.RunId -cne 'cavalier-profile' -or $Lock.Token -cne ('c' * 64)) { throw 'Test lock differs.' }; return $Lock }
function Assert-KmcNoGameProcesses {}
function Get-KmcPersistencePlayerPrefs { return $script:prefs }
function New-Sandbox([string]$Name) {
    $base = Join-Path $script:root $Name
    $profile = Join-Path $base 'profile'; $save = Join-Path $profile 'Saved Games'
    $game = Join-Path $base 'game'; $params = Join-Path $game 'Kingmaker_Data/Managed/UnityModManager/Params.xml'
    $backup = Join-Path $base 'backups'
    foreach ($directory in @($save, (Split-Path $params), $backup)) { [void][IO.Directory]::CreateDirectory($directory) }
    [IO.File]::WriteAllText((Join-Path $profile 'settings.json'), '{"volume":1}')
    [IO.File]::WriteAllText($params, '<Params><ModParams Id="KingmakerMountedCombat" Enabled="true" /></Params>')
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
}
finally {
    if ([IO.Directory]::Exists($script:root)) { [IO.Directory]::Delete($script:root, $true) }
}
Write-Output ('CAVALIER PUBLICATION PROFILE PROTECTION PASS=' + $script:pass + ' FAIL=' + $script:fail + '; launcher wiring and the real profile functions in a sandbox, not a native run')
if ($script:fail -ne 0) { exit 1 }
exit 0
