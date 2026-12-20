[CmdletBinding()]
param()
# Cavalier Sprint 01 (owner assignment 2026-12-13): the default stale-lock mode of Recover-KmcPersistenceProfile.ps1 has no
# settled-marker or save-proof check, so it refuses a no-save Cavalier publication transaction outright (that run is recovered
# by Recover-KingmakerRuntimeTransaction.ps1 and then the profile tool with -AfterTransactionRecovery). This test runs the actual
# entry point, as a child Windows PowerShell 5.1 process, from a git-initialised copy of this repository's scripts inside a
# temporary lab (its own environment intake, game, Mods, profile and save roots). Each case starts from an original stale lock
# made by the harness's own Open-KmcRuntimeLock and Abandon-KmcRuntimeLock, with a profile snapshot and a restored combined
# transaction. Every entry call is -WhatIf. The real lab, profile, Mods and saves are never touched; the real PlayerPrefs are
# only read (the snapshot and the entry both read them). Not native evidence.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
if (@(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue).Count -ne 0) { throw 'A Kingmaker process is running; the entry point refuses, so this test does not start.' }
$powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$root = Join-Path ([IO.Path]::GetTempPath()) ('kmc-cavalier-recovery-entry-' + [Guid]::NewGuid().ToString('N'))

$setup = @'
param([string]$Repo, [string]$RunId, [string]$Mode, [string]$Scenario, [switch]$Marked)
$ErrorActionPreference = 'Stop'
. (Join-Path $Repo 'scripts\runtime\RuntimeHarness.Common.ps1')
. (Join-Path $Repo 'scripts\runtime\PersistenceProfileProtection.ps1')
$lab = Get-KmcLabRoot
$intake = Get-Content -Raw (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json; $L = $intake.requestedLayout
$state = Join-Path $lab 'runtime-state'
$lock = Open-KmcRuntimeLock -StateRoot $state -RunId $RunId
$snapshot = New-KmcPersistenceProfileSnapshot -Lock $lock -SaveRoot $L.kingmakerSaveRoot -GameRoot $L.kingmakerInstallDir -BackupRoot (Join-Path $lab 'runtime-backups')
$mods = Get-KmcDirectoryManifest $L.kingmakerModsRoot; $saves = Get-KmcSaveMetadataInventory $L.kingmakerSaveRoot
$binding = @{}; if ($Scenario) { $binding = @{ StartupSmoke = $true; StartupSmokeScenario = $Scenario } }
if ($RunId -ceq 'cav08-minimal-horse-01') {
    $binding.StartupSmoke = Test-KmcCavalierMinimalCreate $Scenario $RunId $true
    if ((Test-KmcCavalierMinimalCreate $Scenario $RunId $false) -or
        (Test-KmcCavalierMinimalCreate 'mod-load-smoke' $RunId $true) -or
        (Test-KmcCavalierMinimalCreate $Scenario 'cav02-foundation-horse-01' $true)) { throw 'Unexpected minimal scenario marker.' }
}
$path = New-KmcRunTransactionState -Lock $lock -Mode $Mode -LiveModsRoot $L.kingmakerModsRoot -SaveRoot $L.kingmakerSaveRoot -StateRoot $state -ModsBefore $mods -SavesBefore $saves @binding
$combined = Get-Content -Raw $path | ConvertFrom-Json
if ($RunId -ceq 'cav08-minimal-horse-01' -and ($combined.phase -cne 'prepared' -or $combined.mode -cne 'no-save-v1' -or
    $combined.startupSmokeScenario -cne 'cavalier-isolated-create')) { throw 'Missing minimal creation recovery binding.' }
foreach ($pair in @(@('phase','restored'),@('restoreAttemptedAtUtc',[DateTimeOffset]::UtcNow.ToString('o')),@('modsRestored',$true),@('saveProtectionPassed',$true),@('baselineImmutable',$true),@('workingRestored',$true),@('saveWriteAllowlistPassed',$true),@('restoredModsDigest',$mods.digest),@('restoredSaveInventoryDigest',$saves.digest),@('restorationErrors',@()),@('restoredAtUtc',[DateTimeOffset]::UtcNow.ToString('o')))) {
    $combined | Add-Member -NotePropertyName $pair[0] -NotePropertyValue $pair[1] -Force
}
Write-KmcJsonAtomic $path $combined
if ($RunId -ceq 'cav08-minimal-horse-01') {
    # Model a completed transaction in a second sandbox without the stale lock.
    $done = Join-Path $lab 'completed-state'
    Write-KmcJsonAtomic (Get-KmcRunTransactionStatePath $done $RunId) $combined
    Write-KmcJsonAtomic (Get-KmcTransactionStatePath $done $RunId) ([ordered]@{runId=$RunId; token=$combined.token; phase='restored'})
    [void](Assert-KmcCompletedTransactionRecovery -StateRoot $done -EvidenceRoot (Join-Path $lab 'runtime-evidence') -RunId $RunId -Snapshot $snapshot)
}
if ($Marked) { Write-KmcJsonAtomic (Join-Path $lab ('runtime-evidence\' + $RunId + '\cavalier-profile-settled.json')) ([ordered]@{ schemaVersion = 1; runId = $RunId; profileRestoredAndVerified = $true }) }
Abandon-KmcRuntimeLock $lock
[ordered]@{ snapshot = (Get-KmcSha256 (Join-Path $lab ('runtime-backups\profile-' + $RunId + '\snapshot.json'))); params = (Get-KmcSha256 $snapshot.paramsPath); prefs = (Get-KmcTextSha256 (Get-KmcPersistencePlayerPrefs)) } | ConvertTo-Json -Compress
'@

function New-Lab([string]$Name) {
    $lab = Join-Path $root ($Name + '\lab'); $repo = Join-Path $lab 'worktrees\repo'
    [void][IO.Directory]::CreateDirectory($repo)
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'runtime') -Destination (Join-Path $repo 'scripts\runtime') -Recurse
    & git -C $repo init -q 2>$null | Out-Null
    $game = Join-Path $lab 'game'; $mods = Join-Path $game 'Mods'; $profile = Join-Path $lab 'profile'; $saves = Join-Path $profile 'Saved Games'
    foreach ($directory in @((Join-Path $game 'Kingmaker_Data\Managed\UnityModManager'), (Join-Path $mods 'SomeMod'), $saves)) { [void][IO.Directory]::CreateDirectory($directory) }
    [IO.File]::WriteAllText((Join-Path $game 'Kingmaker_Data\Managed\UnityModManager\Params.xml'), '<?xml version="1.0" encoding="utf-8"?><Param><LastUpdateCheck>2026-12-09T12:29:11.275822-05:00</LastUpdateCheck><ModParams /></Param>')
    [IO.File]::WriteAllText((Join-Path $mods 'SomeMod\Info.json'), '{"Id":"SomeMod"}')
    [IO.File]::WriteAllText((Join-Path $profile 'settings.json'), '{"volume":1}')
    [IO.File]::WriteAllText((Join-Path $saves 'Manual_1.zks'), 'save bytes')
    $intake = [ordered]@{ requestedLayout = [ordered]@{ kingmakerInstallDir = $game; kingmakerModsRoot = $mods; kingmakerSaveRoot = $saves } }
    [IO.File]::WriteAllText((Join-Path $lab 'environment-intake.json'), ($intake | ConvertTo-Json -Depth 4))
    return [pscustomobject]@{ Lab = $lab; Repo = $repo }
}
function Invoke-Case([string]$Name, [string]$Mode, [string]$Scenario, [switch]$Marked) {
    # The children report refusals on stderr: read them as output here, never as this script's own failure.
    $ErrorActionPreference = 'Continue'
    $box = New-Lab $Name
    $setupPath = Join-Path $root ($Name + '-setup.ps1'); [IO.File]::WriteAllText($setupPath, $setup)
    $id = if ($Name -ceq 'minimal') { 'cav08-minimal-horse-01' } else { 'entry-' + $Name }
    $arguments = @('-NoLogo', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $setupPath, '-Repo', $box.Repo, '-RunId', $id, '-Mode', $Mode)
    if ($Scenario) { $arguments += @('-Scenario', $Scenario) }
    if ($Marked) { $arguments += '-Marked' }
    $setupOut = @(& $powershell @arguments 2>&1)
    $pins = $null; try { $pins = $setupOut[-1] | ConvertFrom-Json } catch { }
    if ($null -eq $pins -or [string]$pins.snapshot -notmatch '^[0-9a-f]{64}$' -or [string]$pins.params -notmatch '^[0-9a-f]{64}$' -or [string]$pins.prefs -notmatch '^[0-9a-f]{64}$') {
        return [pscustomobject]@{ Text = ('SETUP FAILED: ' + (($setupOut | ForEach-Object { [string]$_ }) -join ' ')); LockUnchanged = $false; Receipt = $false; SetupOk = $false }
    }
    $lockBefore = Get-FileHash -LiteralPath (Join-Path $box.Lab 'runtime-state\active-transaction.lock')
    $entry = Join-Path $box.Repo 'scripts\runtime\Recover-KmcPersistenceProfile.ps1'
    $out = @(& $powershell -NoLogo -NoProfile -ExecutionPolicy Bypass -File $entry -RunId $id -SnapshotSha256 $pins.snapshot -CurrentParamsSha256 $pins.params -CurrentPrefsSha256 $pins.prefs -WhatIf 2>&1 | ForEach-Object { [string]$_ })
    $lockAfter = Get-FileHash -LiteralPath (Join-Path $box.Lab 'runtime-state\active-transaction.lock')
    return [pscustomobject]@{ Text = (($out -join ' ') -replace '\s+', ' '); LockUnchanged = ($lockBefore.Hash -eq $lockAfter.Hash); Receipt = (Test-Path (Join-Path $box.Lab ('runtime-evidence\' + $id + '\profile-recovery.json'))); SetupOk = $true }
}
function Get-Tail([string]$Text) { if ($Text.Length -gt 200) { return $Text.Substring($Text.Length - 200) }; return $Text }
try {
    $refusal = 'A no-save Cavalier publication run is recovered only by Recover-KingmakerRuntimeTransaction.ps1 and then this tool with -AfterTransactionRecovery.'
    $unmarked = Invoke-Case 'cavalier-unmarked' 'no-save-v1' 'cavalier-private-publication'
    Check ($unmarked.SetupOk -and $unmarked.Text.Replace(' ', '').Contains($refusal.Replace(' ', '')) -and $unmarked.LockUnchanged -and -not $unmarked.Receipt) ('the default entry refuses an unmarked stale Cavalier transaction before any change: ' + (Get-Tail $unmarked.Text))
    $marked = Invoke-Case 'cavalier-marked' 'no-save-v1' 'cavalier-private-publication' -Marked
    Check ($marked.SetupOk -and $marked.Text.Replace(' ', '').Contains($refusal.Replace(' ', '')) -and $marked.LockUnchanged -and -not $marked.Receipt) ('the default entry refuses a settled (marked) stale Cavalier transaction before any change: ' + (Get-Tail $marked.Text))
    $create = Invoke-Case 'create-unmarked' 'no-save-v1' 'cavalier-isolated-create'
    Check ($create.SetupOk -and $create.Text.Replace(' ', '').Contains($refusal.Replace(' ', '')) -and $create.LockUnchanged -and -not $create.Receipt) ('the default entry refuses a stale isolated-create transaction before any change: ' + (Get-Tail $create.Text))
    $minimal = Invoke-Case 'minimal' 'no-save-v1' 'cavalier-isolated-create'
    Check ($minimal.SetupOk -and $minimal.Text.Replace(' ', '').Contains($refusal.Replace(' ', '')) -and $minimal.LockUnchanged -and -not $minimal.Receipt) ('the exact minimal foundation prepares its marker, admits completed recovery without a save receipt and refuses a stale lock: ' + (Get-Tail $minimal.Text))
    $control = Invoke-Case 'save-backed' 'save-backed-v2' ''
    Check ($control.SetupOk -and $control.Text.Contains('PROFILE RECOVERY WHATIF PASS') -and $control.LockUnchanged -and -not $control.Receipt) ('an otherwise-restored save-backed stale transaction (control) still passes the default entry''s dry run: ' + (Get-Tail $control.Text))
    $smoke = Invoke-Case 'smoke' 'no-save-v1' 'mod-load-smoke'
    Check ($smoke.SetupOk -and $smoke.Text.Contains('PROFILE RECOVERY WHATIF PASS') -and -not $smoke.Text.Replace(' ', '').Contains($refusal.Replace(' ', ''))) ('the mod-load smoke shape is not caught by the Cavalier refusal and still reaches the dry-run PASS: ' + (Get-Tail $smoke.Text))
}
finally {
    if ([IO.Directory]::Exists($root)) { [IO.Directory]::Delete($root, $true) }
}
Write-Output ('CAVALIER PROFILE RECOVERY ENTRY PASS=' + $script:pass + ' FAIL=' + $script:fail + '; the actual entry point in a temporary lab, -WhatIf only, not a native run')
if ($script:fail -ne 0) { exit 1 }
exit 0
