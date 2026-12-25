[CmdletBinding()]
param([string]$CommonPath)

# Steam moves a full log (cloud_log.txt, connection_log.txt) to <name>.previous.txt and goes on in a new file. The safety check must still find the
# last stated offline mode, and an online state must still win wherever it is the last one. Offline, on files made here.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (-not $CommonPath) { $CommonPath = Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1' }
. $CommonPath
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-steam-log-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($folder)
$previous = Join-Path $folder 'cloud_log.previous.txt'; $current = Join-Path $folder 'cloud_log.txt'
$start = [DateTime]::ParseExact('2026-12-23 18:08:43', 'yyyy-MM-dd HH:mm:ss', [Globalization.CultureInfo]::InvariantCulture)
$offline = "[2026-12-24 22:55:50] [AppID 640820] Failed sync for 'AC Exit,Sync Disabled,' [login=false][offlineMode=true]"
$online = "[2026-12-24 22:55:50] [AppID 640820] Starting sync [login=true][offlineMode=false]"
$saved = "[2026-12-24 22:55:50] [AppID 640820] YldWriteCacheDirectoryToFile - saved to 'remotecache.vdf'"
$old = $offline.Replace('2026-12-24', '2026-12-20'); $other = $online.Replace('640820', '480')
$passed = 0

# What the two files say to an ordinary run (no bootstrap): 'offline', or 'refused'.
function Read-Verdict([string[]]$Previous, [string[]]$Current) {
    foreach ($pair in @(@($script:previous, $Previous), @($script:current, $Current))) {
        if ($null -eq $pair[1]) { if (Test-Path -LiteralPath $pair[0]) { Remove-Item -LiteralPath $pair[0] -Confirm:$false } }
        else { [IO.File]::WriteAllLines($pair[0], [string[]]$pair[1]) }
    }
    $line = @(Get-KmcLastOfflineCloudLine @(Read-KmcSteamLogLines @($script:previous, $script:current) $script:start))
    try { $scope = Get-KmcOfflineCloudEvidenceDisposition -CurrentSessionMessage $(if ($line.Count -eq 1) { [string]$line[0].message } else { $null }) -HistoricalMessage $null }
    catch { return 'refused' }
    if ($scope -cne 'current-session') { throw "Unexpected scope $scope." }
    return 'offline'
}
# The same for the connection log: 'offline' when its last stated state is logged off, with the file that held it.
$connectionPrevious = Join-Path $folder 'connection_log.previous.txt'; $connectionCurrent = Join-Path $folder 'connection_log.txt'
$loggedOff = "[2026-12-24 22:55:50] [Logged Off, 4, 0] [U:1:0] LogOff()"; $loggedOn = "[2026-12-24 22:55:50] [Logged On, 4, 7] [U:1:0] RecvMsgClientLogOnResponse() : 'OK'"
$loggingOff = "[2026-12-24 22:55:50] [Logging Off, 4, 7] [U:1:0] AsyncDisconnect()"; $connected = "[2026-12-24 22:55:50] [Connected, 4, 7] [U:1:0] ConnectionCompleted()"
$idle = "[2026-12-24 22:55:50] CClientJobGetClientUpdateHosts: failed to get updated list, error 3"
function Expect-Connection([string]$Name, [string]$Want, [string[]]$Previous, [string[]]$Current) {
    foreach ($pair in @(@($script:connectionPrevious, $Previous), @($script:connectionCurrent, $Current))) {
        if ($null -eq $pair[1]) { if (Test-Path -LiteralPath $pair[0]) { Remove-Item -LiteralPath $pair[0] -Confirm:$false } }
        else { [IO.File]::WriteAllLines($pair[0], [string[]]$pair[1]) }
    }
    $line = @(Get-KmcLastConnectionLine @(Read-KmcSteamLogLines @($script:connectionPrevious, $script:connectionCurrent) $script:start))
    $got = if (Test-KmcOfflineConnectionLine $line) { 'offline in ' + $line[0].file } else { 'refused' }
    if ($got -cne $Want) { throw "FAIL ${Name}: expected $Want, read $got." }
    $script:passed++; Write-Host "  PASS $Name => $got"
}
function Expect([string]$Name, [string]$Want, [string[]]$Previous, [string[]]$Current) {
    $got = Read-Verdict $Previous $Current
    if ($got -cne $Want) { throw "FAIL ${Name}: expected $Want, read $got." }
    $script:passed++; Write-Host "  PASS $Name => $got"
}

try {
    Expect 'the log rolled over between two lines of one second' 'offline' @($offline) @($saved)
    Expect 'one file, as before' 'offline' $null @($offline, $saved)
    Expect 'an online state after the rollover, in the same second' 'refused' @($offline) @($saved, $online)
    Expect 'an online state last in the previous file' 'refused' @($offline, $online) @($saved)
    Expect 'offline again after the rollover' 'offline' @($online) @($offline)
    Expect 'only a line from before this Steam session' 'refused' @($old) @($saved)
    Expect 'no stated mode in either file' 'refused' @($saved) @($saved)
    Expect 'another app is not this game, offline' 'refused' @($offline.Replace('640820', '480')) @($saved)
    Expect 'another app is not this game, online' 'offline' @($offline) @($other)
    Expect 'an empty new file' 'offline' @($offline) @()
    Expect-Connection 'the connection log rolled over between two lines of one second' 'offline in connection_log.previous.txt' @($loggedOff) @($idle)
    Expect-Connection 'one connection log, as before' 'offline in connection_log.txt' $null @($loggedOn, $loggingOff, $loggedOff, $idle)
    Expect-Connection 'logged on after the rollover, in the same second' 'refused' @($loggedOff) @($idle, $loggedOn)
    Expect-Connection 'connected again after the rollover' 'refused' @($loggedOff) @($connected)
    Expect-Connection 'logged on last in the previous connection log' 'refused' @($loggedOff, $loggedOn) @($idle)
    Expect-Connection 'logged off again after the rollover' 'offline in connection_log.txt' @($loggedOn) @($loggedOff)
    Expect-Connection 'logged off only before this Steam session' 'refused' @($loggedOff.Replace('2026-12-24', '2026-12-20')) @($idle)
    Expect-Connection 'no stated connection in either file' 'refused' @($idle) @($idle)
    Expect-Connection 'an empty new connection log' 'offline in connection_log.previous.txt' @($loggedOff) @()
    $source = [IO.File]::ReadAllText((Get-Item -LiteralPath $CommonPath).FullName)
    if (-not $source.Contains('$cloudFiles = @((Join-Path $steamRoot ''logs\cloud_log.previous.txt''), $cloudLog)') -or
        [regex]::Matches($source, 'Read-KmcSteamLogLines \$cloudFiles ').Count -ne 2 -or
        -not $source.Contains('$connectionFiles = @((Join-Path $steamRoot ''logs\connection_log.previous.txt''), $connectionLog)') -or
        -not $source.Contains('$lastConnectionState = @(Get-KmcLastConnectionLine @(Read-KmcSteamLogLines $connectionFiles $clients[0].StartTime))') -or
        -not $source.Contains('if (-not (Test-KmcOfflineConnectionLine $lastConnectionState)) { throw ''Steam Offline Mode is not') -or
        -not $source.Contains('foreach ($required in @($connectionLog,$cloudLog,$appManifest))')) { throw 'FAIL the safety check no longer reads each previous file first, then the current one, which must exist.' }
    $passed++; Write-Host '  PASS the safety check reads each previous file first and still requires the current ones'
} finally { Remove-Item -LiteralPath $folder -Recurse -Force -Confirm:$false }
Write-Host "Steam log rollover: PASS=$passed FAIL=0"
