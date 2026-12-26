. (Join-Path $PSScriptRoot 'CavalierStrikeAttempts.ps1')
. (Join-Path $PSScriptRoot 'CavalierPlan.ps1')
# Physical pixels on the primary display of this launcher session. Screen.Bounds alone is DPI-virtualized.
function Get-KmcCavalierDisplay {
    Add-Type -AssemblyName System.Windows.Forms
    if (-not ('KmcCavalierDisplay' -as [type])) {
        Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class KmcCavalierDisplay {
    [StructLayout(LayoutKind.Explicit, Size=220)]
    private struct DevMode {
        [FieldOffset(68)] public ushort Size;
        [FieldOffset(72)] public uint Fields;
        [FieldOffset(172)] public uint Width;
        [FieldOffset(176)] public uint Height;
    }
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    private static extern bool EnumDisplaySettingsW(string device, int mode, ref DevMode settings);
    public static string Current(string device) {
        DevMode dm = new DevMode { Size = 220 };
        if (!EnumDisplaySettingsW(device, -1, ref dm) || (dm.Fields & 0x180000) != 0x180000)
            throw new InvalidOperationException("The current primary display mode is unavailable.");
        return dm.Width + "x" + dm.Height;
    }
}
"@
    }
    $screen = [Windows.Forms.Screen]::PrimaryScreen
    if ($null -eq $screen) { throw 'No primary display in the launcher session.' }
    return [pscustomobject]@{
        pixels = [KmcCavalierDisplay]::Current($screen.DeviceName)
        logicalPixels = '{0}x{1}' -f $screen.Bounds.Width,$screen.Bounds.Height
        remote = [Windows.Forms.SystemInformation]::TerminalServerSession
    }
}

function Test-KmcCavalierFoundationRun([string]$RunId) {
    return $RunId -cin @('cav02-foundation-horse-01','cav02-foundation-horse-02','cav08-minimal-horse-01','cav08-minimal-horse-02')
}

# An empty campaign created under the existing base-game-only transaction.
# A new producer is needed because the old horse Manual has optional mod dependencies.
function Test-KmcCavalierMinimalCreate([string]$Scenario, [string]$Id, [bool]$Base) {
    return $Base -and $Id -cin 'cav08-minimal-horse-01','cav08-minimal-horse-02' -and $Scenario -ceq 'cavalier-isolated-create'
}

function Assert-KmcCavalierCreateMode([string]$Scenario, [string]$Id, [bool]$Base, [bool]$Observer,
    [bool]$Manual, [bool]$SaveAccess, [bool]$Retained, [bool]$Source, [bool]$Frozen) {
    $minimal = Test-KmcCavalierMinimalCreate $Scenario $Id $Base
    if ($Observer -or $Manual -or $SaveAccess -or $Base -ne $minimal -or
        (($Id -cin 'cav08-minimal-horse-01','cav08-minimal-horse-02') -ne $minimal) -or ($minimal -and ($Retained -or $Source -or $Frozen))) {
        throw 'The isolated-create mode needs KMC, no save access, and minimal staging only on its declared empty-root horse run.'
    }
}

function Get-KmcCavalierPlannedScenario([string]$RunId) {
    if (Test-KmcCavalierFoundationRun $RunId) { return 'cavalier-isolated-create' }
    if ($RunId -cin @('cav02-challenge-fixture-01','cav02-challenge-fixture-02')) { return 'cavalier-challenge-fixture' }
    if ($RunId -cin @('cav02-challenge-reload-01','cav02-challenge-reload-02')) { return 'cavalier-challenge-reload' }
    if ($RunId -cin @('cav02-demanding-l11-01','cav02-demanding-l11-02')) { return 'cavalier-demanding-eleven' }
    if ($RunId -cin @('cav02-demanding-l12-01','cav02-demanding-l12-02')) { return 'cavalier-demanding-twelve' }
    if ($RunId -cin @('cav02-demanding-overlap-01','cav02-demanding-overlap-02','cav02-demanding-overlap-03','cav02-demanding-overlap-04')) { return 'cavalier-demanding-overlap' }
    if ($RunId -cin (Get-KmcStrikeAttempts Low)) { return 'cavalier-strike-low' }
    if ($RunId -ceq 'cav02-strike-base-01') { return 'cavalier-strike-base' }
    if ($RunId -ceq 'cav02-strike-high-01') { return 'cavalier-strike-high' }
    if ($RunId -cin @('cav02-strike-rider-01','cav02-strike-rider-02')) { return 'cavalier-strike-rider' }
    if ($RunId -cin (Get-KmcStrikeAttempts Stop)) { return 'cavalier-strike-stop' }
    if ($RunId -ceq 'cav02-strike-pounce-01') { return 'cavalier-strike-pounce' }
    if ($RunId -cin (Get-KmcStrikeAttempts Save)) { return 'cavalier-strike-save' }
    if ($RunId -cin (Get-KmcStrikeAttempts Cold)) { return 'cavalier-strike-cold' }
    if ($RunId -ceq 'cav02-strike-miss-01') { return 'cavalier-strike-miss' }
    if ($RunId -ceq 'cav02-strike-dual-01') { return 'cavalier-strike-dual' }
    if ($RunId -ceq 'cav02-strike-company-01') { return 'cavalier-strike-company' }
    if ($RunId -cin (Get-KmcStrikeAttempts Ranger)) { return 'cavalier-strike-ranger' }
    if ($RunId -cin @('cav02-strike-foot-01','cav02-strike-foot-02')) { return 'cavalier-strike-foot' }
    if ($RunId -ceq 'cav02-strike-horse-01') { return 'cavalier-strike-horse' }
    if ($RunId -cin @('cav02-challenge-mounted-01','cav02-challenge-mounted-02','cav02-challenge-mounted-03','cav02-challenge-mounted-04')) { return 'cavalier-challenge-mounted' }
    if ($RunId -cin @('cav02-challenge-types-01','cav02-challenge-types-02','cav02-challenge-types-03','cav02-challenge-types-04','cav02-challenge-types-05','cav02-challenge-types-06','cav02-challenge-types-07')) { return 'cavalier-challenge-types' }
    if ($RunId -cin @('cav03-tactician-share-01','cav03-tactician-share-02','cav03-tactician-share-03','cav03-tactician-share-04')) { return 'cavalier-tactician-share' }
    if ($RunId -cin @('cav03-tactician-swift-01','cav03-tactician-swift-02')) { return 'cavalier-tactician-swift' }
    if ($RunId -cin @('cav03-tactician-life-01','cav03-tactician-life-02','cav08-tactician-life-01','cav08-tactician-life-02','cav08-tactician-life-03','cav08-tactician-life-04')) { return 'cavalier-tactician-life' }
    if ($RunId -cin @('cav03-tactician-combat-01','cav03-tactician-combat-02')) { return 'cavalier-tactician-combat' }
    if ($RunId -cin @('cav03-banner-aura-01','cav03-banner-aura-02','cav08-banner-aura-01','cav08-banner-aura-02','cav08-banner-aura-03')) { return 'cavalier-banner-aura' }
    if ($RunId -cin @('cav03-banner-charge-01','cav03-banner-charge-02')) { return 'cavalier-banner-charge' }
    if ($RunId -cin @('cav03-party-save-01','cav03-party-save-02')) { return 'cavalier-party-save' }
    if ($RunId -cin @(Get-KmcCavalierPlanRuns)) { return 'cavalier-plan' }
    if ($RunId -cin @('cav03-party-cold-01','cav03-party-cold-02','cav03-party-cold-03','cav03-party-cold-04')) { return 'cavalier-party-cold' }
    if ($RunId -cin @(Get-KmcOwnColdAttempts)) { return 'cavalier-own-cold' }
    # Bear and Boar: each cold run of a plan that ended in save (scripts/runtime/BearBoarCold.ps1).
    if (Get-KmcBearBoarProducer $RunId) { return 'bearboar-cold' }
    if ($RunId -cin @('cav02-challenge-life-01','cav02-challenge-life-02','cav02-challenge-life-03','cav02-challenge-life-04')) { return 'cavalier-challenge-life' }
    if ($RunId -cin @('cav02-challenge-spent-01','cav02-challenge-spent-02')) { return 'cavalier-challenge-spent' }
    if ($RunId -cin @('cav02-challenge-rules-01','cav02-challenge-rules-02')) { return 'cavalier-challenge-rules' }
    if ($RunId -cin @('cav08-outfit-photo-01','cav08-outfit-photo-02','cav08-outfit-photo-03','cav08-outfit-photo-04')) { return 'cavalier-outfit-photo' }
    return (Get-KmcPublicPlannedScenario $RunId)
}

# Compute this pin at batch declaration from the frozen package. The launcher compares it using its verified manifest.
function Get-KmcCavalierDisplayPlanHash([string]$RunId, [string]$Scenario, [string]$Commit, [string]$Dll) {
    if (-not $Scenario -or $Scenario -cne (Get-KmcCavalierPlannedScenario $RunId) -or
        $Commit -cnotmatch '^[0-9a-f]{40}$' -or $Dll -cnotmatch '^[0-9a-f]{64}$') { throw 'Undeclared Cavalier display selection.' }
    return Get-KmcTextSha256 ("cavalier-foundation-display-v2|$RunId|$Scenario|$Commit|$Dll|1920x1080-mode-1280x720-logical-console|1920x1200|DWord:1200>1080|Binary:MAA=>OAA=")
}

function Assert-KmcCavalierDisplayPrefs([string]$Json) {
    $rows = ConvertFrom-Json -InputObject $Json
    $expected = [ordered]@{
        'Screenmanager Resolution Width_h182942802' = 1920
        'Screenmanager Resolution Height_h2627697771' = 1200
        'Screenmanager Resolution Use Native_h1405027254' = 1
        'Screenmanager Fullscreen mode_h3630240806' = 1
        'ScreenResolution_h2617989511' = 'MAA='
    }
    foreach ($name in $expected.Keys) {
        $matches = @($rows | Where-Object { $_.name -ceq $name })
        if ($matches.Count -ne 1) { throw "Missing or ambiguous Cavalier display preference $name." }
        $r = $matches[0]
        $ok = if ($expected[$name] -is [string]) {
            $r.kind -ceq 'Binary' -and $r.value -is [string] -and $r.value -ceq $expected[$name]
        } else {
            $r.kind -ceq 'DWord' -and ($r.value -is [int] -or $r.value -is [long]) -and $r.value -eq $expected[$name]
        }
        if (-not $ok) { throw "Unsupported original Cavalier display preference $name." }
    }
}

# Any other PC with its own settled screen (owner request, 24 December 2026: these runs must also work on the owner's second PC,
# 1600x900 with a saved 1280x720). The five saved values must already fit the display in front of them: the display's own size when
# "use native" is on, or a fixed size inside it when it is off, never remote. The game then has nothing to rewrite, so this mode gets
# no display allowance at settlement: any changed display value is refused as an unexpected change. DATA's two modes are unchanged,
# and DATA's saved 1920x1200 never qualifies here: it keeps its own rules below on every display.
function Test-KmcCavalierOwnDisplay([string]$Json, [string]$Pixels, $Remote) {
    if ($Remote -isnot [bool] -or $Remote -or $Pixels -cnotmatch '^([1-9][0-9]{2,4})x([1-9][0-9]{2,4})$') { return $false }
    $screen = @([int]$Matches[1], [int]$Matches[2])
    $rows = ConvertFrom-Json -InputObject $Json
    $value = @{}
    foreach ($name in 'Screenmanager Resolution Width_h182942802','Screenmanager Resolution Height_h2627697771',
        'Screenmanager Resolution Use Native_h1405027254','Screenmanager Fullscreen mode_h3630240806','ScreenResolution_h2617989511') {
        $found = @($rows | Where-Object { $_.name -ceq $name })
        if ($found.Count -ne 1) { return $false }
        if ($name -ceq 'ScreenResolution_h2617989511') {
            if ($found[0].kind -cne 'Binary' -or $found[0].value -isnot [string] -or -not $found[0].value) { return $false }
            continue
        }
        if ($found[0].kind -cne 'DWord' -or -not ($found[0].value -is [int] -or $found[0].value -is [long])) { return $false }
        $value[$name.Split('_')[0]] = [long]$found[0].value
    }
    # 1 is the borderless full screen both PCs use; the other modes were never observed.
    if ($value['Screenmanager Fullscreen mode'] -ne 1) { return $false }
    $width = $value['Screenmanager Resolution Width']; $height = $value['Screenmanager Resolution Height']
    if ($width -eq 1920 -and $height -eq 1200) { return $false }
    switch ($value['Screenmanager Resolution Use Native']) {
        1 { return $width -eq $screen[0] -and $height -eq $screen[1] }
        0 { return $width -ge 1024 -and $height -ge 720 -and $width -le $screen[0] -and $height -le $screen[1] }
    }
    return $false
}

function Get-KmcCavalierDisplayMode($Request, [string]$PlanHash, [string]$Prefs, $Display = (Get-KmcCavalierDisplay)) {
    if (-not (Test-KmcPublicScenario ([string]$Request.scenario)) -and -not ([string]$Request.scenario -cin @('cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-isolated-paw','cavalier-isolated-paladin'))) {
        throw 'The display admission requires a Cavalier scenario.'
    }
    $declared = Get-KmcCavalierPlannedScenario $Request.runId
    if ($declared -or $PlanHash) {
        if ((Get-KmcCavalierDisplayPlanHash $Request.runId $Request.scenario $Request.commit $Request.dllSha256) -cne $PlanHash) {
            throw 'Cavalier display candidate or plan pin differs.'
        }
    }
    if (Test-KmcCavalierOwnDisplay $Prefs $Display.pixels $Display.remote) { return 'own-display' }
    Assert-KmcCavalierDisplayPrefs $Prefs
    if ($Display.pixels -ceq '1920x1200') { return 'matched' }
    if ($declared -and $Display.pixels -ceq '1920x1080' -and $Display.logicalPixels -ceq '1280x720' -and -not $Display.remote) {
        return 'observed-console'
    }
    throw ("Unsupported Cavalier display at preflight or launch (mode {0}, logical {1}, remote {2})." -f $Display.pixels,$Display.logicalPixels,$Display.remote)
}

# The session identity stamp of the final overnight Charge experiments and every Sprint 03 run: the interactive session and the
# newest Terminal Services session event. There is no minimum session age: the owner's presence on DATA (a login, reconnect or
# disconnect, even just now) is not an impediment to testing (owner, 17 December 2026; the 45-minute wait Pro set for Sprint 02
# was first lowered to 5 minutes and then removed). Refused: a noninteractive session, a missing event history and an event
# dated after the reading. Re-read under the lock; a stale preflight is refused and refreshed at once (below).
function Get-KmcStrikeStableStamp([int]$Session,[long]$Record,[datetime]$Changed,[datetime]$Now) {
    if ($Session -le 0 -or $Record -le 0 -or $Changed -le [datetime]::MinValue -or $Changed -gt $Now) {
        throw 'The session record is missing, noninteractive or dated in the future.'
    }
    return "$Session/$Record/$($Changed.Ticks)"
}

function Get-KmcStrikeSession([string]$RunId) {
    if ($RunId -cne 'cav08-minimal-horse-02' -and $RunId -cnotin (Get-KmcStrikeAttempts Stable) -and $RunId -cnotin (Get-KmcSprint03StableAttempts) -and $RunId -cnotin @(Get-KmcCavalierPlanRuns) -and $RunId -cnotin @(Get-KmcOwnColdAttempts) -and -not (Get-KmcBearBoarProducer $RunId)) { return }
    $eventRecord=Get-WinEvent -FilterHashtable @{
        LogName='Microsoft-Windows-TerminalServices-LocalSessionManager/Operational'
        Id=21,23,24,25,39,40
    } -MaxEvents 1 -ErrorAction Stop
    Get-KmcStrikeStableStamp ([Diagnostics.Process]::GetCurrentProcess().SessionId) $eventRecord.RecordId `
        $eventRecord.TimeCreated.ToUniversalTime() ([datetime]::UtcNow)
}

function New-KmcCavalierDisplayPreflight($Lock, $Request, $Snapshot, [string]$SnapshotPath, [string]$PlanHash) {
    [void](Assert-KmcRuntimeLockOwner $Lock)
    Assert-KmcNoGameProcesses
    Assert-KmcRecoveryLeafNoLinks $SnapshotPath 'Cavalier display snapshot'
    $saved = Read-KmcPersistenceProfileSnapshot $SnapshotPath
    $prefs = Get-KmcPersistencePlayerPrefs
    if ($Lock.RunId -cne $Request.runId -or $Lock.Token -cne $Request.transactionToken -or
        $saved.runId -cne $Lock.RunId -or $saved.token -cne $Lock.Token -or
        $Snapshot.runId -cne $saved.runId -or $Snapshot.token -cne $saved.token -or
        $Snapshot.playerPrefsJson -cne $prefs -or $saved.playerPrefsJson -cne $prefs -or
        $saved.paramsSha256 -cne $Snapshot.paramsSha256 -or (Get-KmcSha256 $Snapshot.paramsPath) -cne $Snapshot.paramsSha256) {
        throw 'Cavalier display preflight lost transaction or original settings identity.'
    }
    $display = Get-KmcCavalierDisplay
    $proof = [ordered]@{
        runId = $Lock.RunId; token = $Lock.Token; scenario = $Request.scenario; commit = $Request.commit; dll = $Request.dllSha256
        planHash = $PlanHash; snapshotHash = Get-KmcSha256 $SnapshotPath; prefsHash = Get-KmcTextSha256 $prefs
        mode = Get-KmcCavalierDisplayMode $Request $PlanHash $prefs $display
        displayPixels = $display.pixels; logicalPixels = $display.logicalPixels; remote = $display.remote
    }
    $sessionStamp=Get-KmcStrikeSession $Lock.RunId
    if ($sessionStamp) { $proof['sessionStamp']=$sessionStamp }
    return $proof
}

function Invoke-KmcCavalierDisplayStart($Preflight, $Lock, $Snapshot, [string]$SnapshotPath, [string]$RequestPath,
    [string]$RequestHash, [scriptblock]$StartGame) {
    Assert-KmcRecoveryLeafNoLinks $RequestPath 'Cavalier runtime request'
    if ((Get-KmcSha256 $RequestPath) -cne $RequestHash) { throw 'Cavalier request changed before launch.' }
    $request = Read-KmcJson $RequestPath
    # A native plan's request still carries exactly the tracked, reviewed plan of its run, in the bytes whose hash the game is given.
    if ([string](Get-KmcPlanField $request 'scenario') -ceq 'cavalier-plan') {
        Assert-KmcCavalierPlanRequest $request
        if ((Get-KmcSha256 $RequestPath) -cne $RequestHash) { throw 'Cavalier request changed before launch.' }
    }
    $fresh = New-KmcCavalierDisplayPreflight $Lock $request $Snapshot $SnapshotPath $Preflight.planHash
    if (($fresh | ConvertTo-Json -Compress) -cne ($Preflight | ConvertTo-Json -Compress)) { throw 'Cavalier display preflight changed before launch.' }
    if (Test-Path -LiteralPath (Join-Path (Split-Path $RequestPath) 'cavalier-profile-settled.json')) { throw 'Cavalier run already settled.' }
    if (-not (Get-KmcCavalierPlannedScenario $request.runId)) { & $StartGame; return }
    $fresh['requestHash'] = $RequestHash
    $receipt = Join-Path (Split-Path $RequestPath) 'cavalier-display-start.json'
    Write-KmcJsonCreateNewDurable -Path $receipt -Value $fresh
    $receiptHash = Get-KmcSha256 $receipt
    & $StartGame
    return $receiptHash
}

# The first clean campaign lost the primary display during a console-to-RDP transition.
# Bind the next experiment across admission, package validation and locked preflight.
function Get-KmcMinimalWindow([string]$RunId) {
    if ($RunId -cne 'cav08-minimal-horse-02') { throw 'No minimal session binding for this run.' }
    $before = Get-KmcStrikeSession $RunId
    $view = Get-KmcCavalierDisplay
    if (!$before -or $before -cne (Get-KmcStrikeSession $RunId) -or $view.remote -isnot [bool] -or
        !$view.pixels -or !$view.logicalPixels) { throw 'Minimal session changed while reading the display.' }
    return "$before/$($view.pixels)/$($view.logicalPixels)/$($view.remote)"
}

# Ordinary attempts may refresh a stamp with identical inputs. The second minimal campaign
# binds the original session throughout, including the last read before launch.
function Invoke-KmcCavalierDisplayStartRefreshed($Preflight, $Lock, $Snapshot, [string]$SnapshotPath, [string]$RequestPath,
    [string]$RequestHash, [scriptblock]$StartGame) {
    try { return (Invoke-KmcCavalierDisplayStart $Preflight $Lock $Snapshot $SnapshotPath $RequestPath $RequestHash $StartGame) }
    catch { if ($Lock.RunId -ceq 'cav08-minimal-horse-02' -or $_.Exception.Message -cne 'Cavalier display preflight changed before launch.') { throw } }
    $request = Read-KmcJson $RequestPath
    $fresh = New-KmcCavalierDisplayPreflight $Lock $request $Snapshot $SnapshotPath $Preflight.planHash
    if (-not $Preflight.Contains('sessionStamp') -or -not $fresh.Contains('sessionStamp')) { throw 'Cavalier display preflight changed before launch.' }
    $before = [ordered]@{}; foreach ($key in @($Preflight.Keys)) { if ($key -cne 'sessionStamp') { $before[$key] = $Preflight[$key] } }
    $after = [ordered]@{}; foreach ($key in @($fresh.Keys)) { if ($key -cne 'sessionStamp') { $after[$key] = $fresh[$key] } }
    if (($before | ConvertTo-Json -Compress) -cne ($after | ConvertTo-Json -Compress)) { throw 'Cavalier display preflight changed before launch.' }
    return (Invoke-KmcCavalierDisplayStart $fresh $Lock $Snapshot $SnapshotPath $RequestPath $RequestHash $StartGame)
}

# Settlement and recovery verify the launch receipt and both original inputs before admitting either typed change.
function Read-KmcCavalierConsoleReceipt($Snapshot, [string]$BackupRoot, [string]$ReceiptHash) {
    if (-not $ReceiptHash) { return $null }
    $id = [string]$Snapshot.runId
    if (-not (Get-KmcCavalierPlannedScenario $id)) { throw 'Undeclared Cavalier display restore.' }
    $root = Join-Path (Get-KmcLabRoot) ('runtime-evidence/' + $id)
    $receiptPath = Join-Path $root 'cavalier-display-start.json'
    $requestPath = Join-Path $root 'runtime-request.json'
    $snapshotPath = Join-Path $BackupRoot ('profile-' + $id + '/snapshot.json')
    foreach ($path in @($receiptPath,$requestPath,$snapshotPath)) { Assert-KmcRecoveryLeafNoLinks $path 'Cavalier display proof' }
    if (Test-Path -LiteralPath (Join-Path $root 'cavalier-profile-settled.json')) { throw 'Cavalier profile has already settled.' }
    $proof = Read-KmcJson $receiptPath
    $request = Read-KmcJson $requestPath
    if ((Get-KmcSha256 $receiptPath) -cne $ReceiptHash -or $proof.runId -cne $id -or $proof.token -cne $Snapshot.token -or
        $proof.requestHash -cne (Get-KmcSha256 $requestPath) -or $proof.snapshotHash -cne (Get-KmcSha256 $snapshotPath) -or
        $proof.prefsHash -cne (Get-KmcTextSha256 $Snapshot.playerPrefsJson) -or $request.runId -cne $id -or
        $request.transactionToken -cne $Snapshot.token -or $request.scenario -cne $proof.scenario -or
        $request.commit -cne $proof.commit -or $request.dllSha256 -cne $proof.dll -or
        $proof.planHash -cne (Get-KmcCavalierDisplayPlanHash $id $request.scenario $request.commit $request.dllSha256)) {
        throw 'Cavalier console restore identity differs from its declared launch.'
    }
    if ($proof.mode -ceq 'own-display') {
        if (-not (Test-KmcCavalierOwnDisplay $Snapshot.playerPrefsJson $proof.displayPixels $proof.remote)) { throw 'The own-display receipt does not fit the original settings.' }
        return $null
    }
    Assert-KmcCavalierDisplayPrefs $Snapshot.playerPrefsJson
    if ($proof.mode -ceq 'matched') { return $null }
    if ($proof.mode -cne 'observed-console' -or $proof.displayPixels -cne '1920x1080' -or $proof.logicalPixels -cne '1280x720' -or
        $proof.remote -isnot [bool] -or $proof.remote) { throw 'Unknown Cavalier display receipt mode.' }
    $orchestrationPath = Join-Path $root 'orchestration.json'
    Assert-KmcRecoveryLeafNoLinks $orchestrationPath 'Cavalier process attribution'
    $record = Read-KmcJson $orchestrationPath
    if ($record.runId -cne $id -or $record.scenario -cne $request.scenario -or
        $null -eq $record.PSObject.Properties['kingmakerProcessId'] -or [int]$record.kingmakerProcessId -le 0 -or
        $null -eq $record.PSObject.Properties['cavalierDisplayReceiptSha256'] -or $record.cavalierDisplayReceiptSha256 -cne $ReceiptHash) {
        throw 'Cavalier console restore requires the launcher attribution for this process and receipt.'
    }
    return $proof
}
