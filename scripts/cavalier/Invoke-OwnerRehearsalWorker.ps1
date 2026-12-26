[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Trial,
    [Parameter(Mandatory)][ValidateSet('writer','cold')][string]$Leg,
    [Parameter(Mandatory)][string]$RequestHash
)

# Fixed, noninteractive child of Test-CavalierOwnerSession. No native launch.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot '..\runtime\RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'CavalierOwnerSession.ps1')
. (Join-Path $PSScriptRoot 'OwnerRehearsalFiles.ps1')

$request = Read-KmcTrialRecord $Trial "$Leg-request.json" $RequestHash
$lock = Read-KmcTrialRecord $Trial 'active.lock' $request.lockHash
if ($lock.trial -cne $Trial -or $lock.parentPid -eq $PID -or $lock.toolHash -cne (Get-KmcTrialToolHash) -or
    (Get-Process -Id $lock.parentPid).StartTime.ToUniversalTime().Ticks -ne $lock.parentStarted -or
    $request.leg -cne $Leg -or $request.workerHash -cne (Get-KmcSha256 $PSCommandPath) -or
    $lock.overlayHash -cne (Get-KmcSha256 (Get-KmcTrialPath $Trial 'installed\Mods\candidate.stub'))) {
    throw 'Foreign trial or process.'
}
Assert-KmcTrialScope $Trial $Leg

# Exercise a direct open even though the same campaign and leaf names exist
# under the run root. Only a sharing violation counts as refusal.
$denied = 0
foreach ($relative in Get-KmcTrialBlockedFiles $Leg) {
    $path = Get-KmcTrialPath $Trial $relative
    foreach ($access in 'Read','Write') {
        try { [IO.File]::Open($path, 'Open', $access, 'ReadWrite').Dispose() }
        catch {
            if (($_.Exception.GetBaseException().HResult -band 65535) -ne 32) { throw }
            $denied++
            continue
        }
        throw 'Protected synthetic file could be opened.'
    }
}

$inputLeaf = if ($Leg -ceq 'writer') { 'Manual_1_source.zks' } else { 'Manual_2_return.zks' }
$loaded = Read-KmcTrialArchive $Trial "$Leg\Saved Games\$inputLeaf"
if ($loaded.sha256 -cne $request.inputHash -or $loaded.gameId -cne $Trial) { throw 'Unpinned trial load.' }
$visible = @(Get-ChildItem -Force -LiteralPath (Get-KmcTrialPath $Trial "$Leg\Saved Games") | Sort-Object Name | ForEach-Object Name)
$history = @()
if ($Leg -ceq 'writer') {
    if (($visible -join ',') -cne "Auto_1.zks,Auto_2.zks,Auto_3.zks,Auto_4.zks,$inputLeaf") { throw 'Unexpected writer inventory.' }
    # Three full slots, one much older slot of another campaign. Rotate
    # through every slot and then wrap. Save the displaced bytes for replay.
    for ($turn = 1; $turn -le 4; $turn++) {
        $slots = @(Get-KmcTrialAutos $Trial | Where-Object gameId -CEQ $Trial | Sort-Object systemSaveTimeTicks)
        if ($slots.Count -ne 3) { throw 'Missing full slots.' }
        $leaf = $slots[0].leaf
        $destination = Get-KmcTrialPath $Trial "writer\Saved Games\$leaf"
        $archive = Get-KmcTrialPath $Trial "prior-$turn.zip"
        if (Test-Path -LiteralPath $archive) { throw 'Prior rotation already exists.' }
        New-KmcTrialArchive $Trial 'writer\rotating.tmp' $Trial (300 + $turn)
        [IO.File]::Replace((Get-KmcTrialPath $Trial 'writer\rotating.tmp'), $destination, $archive)
        $history += [ordered]@{ replaced = $leaf; autos = @(Get-KmcTrialAutos $Trial) }
    }
    New-KmcTrialArchive $Trial 'writer\Saved Games\Manual_2_return.zks' $Trial 500
    [void](Write-KmcTrialRecord $Trial 'writer\Areas\map.stub' @{ synthetic = $true })
} elseif ($visible.Count -ne 1 -or $visible[0] -cne $inputLeaf) { throw 'Unexpected cold inventory.' }
[void](Write-KmcTrialRecord $Trial "installed\Caches\$Leg.stub" @{ synthetic = $true })

[void](Write-KmcTrialRecord $Trial "$Leg-observed.json" ([ordered]@{
    synthetic = $true; trial = $Trial; leg = $Leg; requestHash = $RequestHash; pid = $PID
    processStarted = (Get-Process -Id $PID).StartTime.ToUniversalTime().Ticks
    root = Get-KmcTrialPath $Trial $Leg
    directOpensDenied = $denied; visible = $visible; loaded = $loaded; rotations = $history
}))
