# Test-only controller for an artificial lab. It never accepts a lab path,
# game, package, real archive or callback. See SPRINT-08C-PLAY-SHEET.md.
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'OwnerRehearsalFiles.ps1')

function New-KmcOwnerTrial {
    $trial = [Guid]::NewGuid().ToString('N')
    $root = Get-KmcTrialPath $trial
    [void](New-Item -Path $root -ItemType Directory)
    foreach ($name in 'owner\Saved Games\empty','master','installed\Mods','installed\Caches','installed\Settings',
        'overlay\Mods','overlay\Caches','overlay\Settings') {
        [void][IO.Directory]::CreateDirectory((Get-KmcTrialPath $trial $name))
    }
    foreach ($i in 1..3) { New-KmcTrialArchive $trial "owner\Saved Games\Auto_$i.zks" $trial $i }
    New-KmcTrialArchive $trial 'owner\Saved Games\KMC_AUTOMATION_BASELINE.zks' 'untouched' 1
    New-KmcTrialArchive $trial 'master\Manual_1_source.zks' $trial 50
    [void](Write-KmcTrialRecord $trial 'owner\offline.stub' @{ synthetic = $true; current = '[AppID 640820] offlineMode=true' })
    foreach ($item in 'Mods\prior','Caches\prior','Settings\Params','Settings\PlayerPrefs') {
        [void](Write-KmcTrialRecord $trial "installed\$item.stub" @{ synthetic = $true; original = $item })
    }
    [void](Write-KmcTrialRecord $trial 'overlay\Mods\candidate.stub' @{ synthetic = $true; trial = $trial })
    [void](Write-KmcTrialRecord $trial 'overlay\Settings\Params.stub' @{ synthetic = $true; trial = $trial })
    # Enumerate each freshly populated directory before qualification. On
    # NTFS the parent's directory listing can still show its pre-fill time
    # until the new child has been opened. Never adjust a captured time.
    [void](Get-KmcTrialSnapshot $trial)
    return $trial
}

function Get-KmcTrialSnapshot($Trial) {
    return [ordered]@{
        owner = Get-KmcOwnerTreeSnapshot (Get-KmcTrialPath $Trial 'owner')
        master = Get-KmcOwnerTreeSnapshot (Get-KmcTrialPath $Trial 'master')
        installed = Get-KmcOwnerTreeSnapshot (Get-KmcTrialPath $Trial 'installed') 'mods-root'
    }
}

function Assert-KmcTrialInputs($Trial, $Snapshot) {
    $files = foreach ($key in 'owner','master') {
        foreach ($entry in $Snapshot.$key.tree.entries) {
            if ($entry.kind -ceq 'file') { $key + '\' + $entry.path.Replace('/','\') }
        }
    }
    if ((($files | Sort-Object) -join '|') -cne ((Get-KmcTrialBlockedFiles 'writer' | Sort-Object) -join '|')) {
        throw 'Unprotected trial input.'
    }
    $pin = @($Snapshot.owner.tree.entries | Where-Object path -CEQ 'offline.stub')[0].sha256
    $cloud = Read-KmcTrialRecord $Trial 'owner\offline.stub' $pin
    if ((Get-KmcOfflineCloudEvidenceDisposition $cloud.current $null) -cne 'current-session' -or
        $cloud.current -cne '[AppID 640820] offlineMode=true') { throw 'Trial requires current offline cloud evidence.' }
}

function Assert-KmcTrialProtected($Trial, $Before) {
    Assert-KmcTrialInputs $Trial $Before
    foreach ($key in 'owner','master') {
        Assert-KmcOwnerTreeRestored $Before.$key (Get-KmcOwnerTreeSnapshot (Get-KmcTrialPath $Trial $key)) $key
    }
}

function Assert-KmcTrialBackup($Trial, $Original) {
    $held = Get-KmcOwnerTreeSnapshot (Get-KmcTrialPath $Trial 'backup') 'mods-root'
    if ($held.tree.digest -cne $Original.tree.digest -or $held.rootWriteTicks -ne $Original.rootWriteTicks -or
        $held.rootAttributes -ne $Original.rootAttributes -or ($held.attributes -join ',') -cne ($Original.attributes -join ',')) {
        throw 'Trial backup changed.'
    }
}

function Move-KmcTrialDirectory($Trial, [ValidateSet('installed','backup','overlay')]$From,
    [ValidateSet('installed','quarantine','backup')]$To) {
    $root = Get-KmcTrialPath $Trial
    $source = Assert-KmcChildPath (Get-KmcTrialPath $Trial $From) $root 'trial source'
    $target = Assert-KmcChildPath (Get-KmcTrialPath $Trial $To) $root 'trial target'
    Assert-KmcDirectoryTreeCloneable $source 'trial source'
    if (Test-Path -LiteralPath $target) { throw 'Rehearsal destination already exists.' }
    Move-Item -LiteralPath $source -Destination $target
}

function Enter-KmcTrialLock($Trial) {
    # One lock per disposable lab, independent of the proposed session ID.
    # CreateNew also rejects a concurrent claim after this initial check.
    if (Test-Path -LiteralPath (Get-KmcTrialPath $Trial 'active.lock')) { throw 'Unsettled rehearsal lock.' }
    $overlay = Get-KmcTrialPath $Trial 'overlay\Mods\candidate.stub'
    Assert-KmcRecoveryLeafNoLinks $overlay 'rehearsal overlay'
    return Write-KmcTrialRecord $Trial 'active.lock' ([ordered]@{
        synthetic = $true; trial = $Trial; parentPid = $PID
        parentStarted = (Get-Process -Id $PID).StartTime.ToUniversalTime().Ticks
        overlayHash = Get-KmcSha256 $overlay
        toolHash = Get-KmcTrialToolHash
        token = New-KmcRandomToken
    })
}

function Invoke-KmcTrialWorker($Trial, $State, [ValidateSet('writer','cold')]$Leg, $InputHash) {
    Assert-KmcTrialScope $Trial $Leg
    $worker = Join-Path $PSScriptRoot 'Invoke-OwnerRehearsalWorker.ps1'
    $workerHash = Get-KmcSha256 $worker
    $requestHash = Write-KmcTrialRecord $Trial "$Leg-request.json" ([ordered]@{
        synthetic = $true; leg = $Leg; lockHash = $State.lockHash; workerHash = $workerHash; inputHash = $InputHash
    })
    $holds = [Collections.Generic.List[IO.FileStream]]::new()
    try {
        foreach ($relative in Get-KmcTrialBlockedFiles $Leg) {
            $path = Get-KmcTrialPath $Trial $relative
            Assert-KmcRecoveryLeafNoLinks $path 'synthetic file to hold'
            $holds.Add([IO.File]::Open($path, 'Open', 'Read', 'None'))
        }
        $exe = Join-Path $PSHOME $(if ($PSVersionTable.PSEdition -eq 'Desktop') { 'powershell.exe' } else { 'pwsh.exe' })
        $argsList = @('-NoProfile','-NonInteractive','-File',('"' + $worker + '"'),'-Trial',$Trial,'-Leg',$Leg,'-RequestHash',$requestHash)
        $errFile = Get-KmcTrialPath $Trial "$Leg-errors.txt"
        if (Test-Path -LiteralPath $errFile) { throw 'Stale child log.' }
        $State.childOutstanding = $true
        $process = Start-Process -WindowStyle Hidden -FilePath $exe -ArgumentList $argsList -WorkingDirectory (Get-KmcTrialPath $Trial) -Wait -PassThru -RedirectStandardError $errFile
        if (!$process.HasExited) { throw 'Unsettled rehearsal child.' }
        $State.childOutstanding = $false
        if ($process.ExitCode -ne 0) { throw "Rehearsal child failed. See $errFile." }
        $observation = Get-KmcTrialPath $Trial "$Leg-observed.json"
        Assert-KmcRecoveryLeafNoLinks $observation 'worker receipt'
        return [ordered]@{
            pid = $process.Id; started = $process.StartTime.ToUniversalTime().Ticks; exited = $process.ExitTime.ToUniversalTime().Ticks
            requestHash = $requestHash; observedHash = Get-KmcSha256 $observation
        }
    } finally {
        foreach ($hold in $holds) { $hold.Dispose() }
    }
}

function Assert-KmcTrialLeg($Trial, $Session, [ValidateSet('writer','cold')]$Leg) {
    $launch = $Session.$Leg
    $request = Read-KmcTrialRecord $Trial "$Leg-request.json" $launch.requestHash
    $receipt = Read-KmcTrialRecord $Trial "$Leg-observed.json" $launch.observedHash
    $source = if ($Leg -ceq 'writer') { 'master\Manual_1_source.zks' } else { 'writer\Saved Games\Manual_2_return.zks' }
    $copy = "$Leg\Saved Games\" + [IO.Path]::GetFileName($source)
    $sourceHash = (Read-KmcTrialArchive $Trial $source).sha256
    $loaded = Read-KmcTrialArchive $Trial $copy
    $names = if ($Leg -ceq 'writer') { 'Auto_1.zks,Auto_2.zks,Auto_3.zks,Auto_4.zks,Manual_1_source.zks' } else { 'Manual_2_return.zks' }
    $final = if ($Leg -ceq 'writer') { "$names,Manual_2_return.zks" } else { $names }
    $leaves = @(Get-ChildItem -Force -LiteralPath (Get-KmcTrialPath $Trial "$Leg\Saved Games") | Sort-Object Name | ForEach-Object Name)
    if (($leaves -join ',') -cne $final) { throw "Unexpected final $Leg saves." }
    if ($request.synthetic -isnot [bool] -or !$request.synthetic -or $receipt.synthetic -isnot [bool] -or !$receipt.synthetic -or
        $request.lockHash -cne $Session.lockHash -or $request.leg -cne $Leg -or
        $request.workerHash -cne (Get-KmcSha256 (Join-Path $PSScriptRoot 'Invoke-OwnerRehearsalWorker.ps1')) -or
        $request.inputHash -cne $sourceHash -or $loaded.sha256 -cne $sourceHash -or $receipt.loaded.sha256 -cne $sourceHash -or
        $receipt.loaded.systemSaveTimeTicks -ne $loaded.systemSaveTimeTicks -or
        $receipt.loaded.gameId -cne $Trial -or $receipt.loaded.leaf -cne [IO.Path]::GetFileName($source) -or
        $receipt.requestHash -cne $launch.requestHash -or $receipt.trial -cne $Trial -or $receipt.leg -cne $Leg -or
        $receipt.pid -ne $launch.pid -or $receipt.processStarted -ne $launch.started -or $launch.started -ge $launch.exited -or
        $receipt.root -cne (Get-KmcTrialPath $Trial $Leg) -or ($receipt.visible -join ',') -cne $names -or
        $receipt.directOpensDenied -ne 2 * @(Get-KmcTrialBlockedFiles $Leg).Count) { throw "Unbound $Leg observation." }
    return $receipt
}

function Assert-KmcTrialRotation($Trial, $Initial, $Writer) {
    if ($Writer.rotations.Count -ne 4) { throw 'Incomplete rehearsal rotation.' }
    $prior = $Initial
    $turn = 0
    foreach ($change in $Writer.rotations) {
        $turn++
        $expected = Get-KmcOwnerRotatedSlot $prior $change.autos $Trial 3 $true $false
        $displaced = Read-KmcTrialArchive $Trial "prior-$turn.zip"
        $old = @($prior | Where-Object leaf -CEQ $expected)[0]
        if ($expected -cne $change.replaced -or $displaced.sha256 -cne $old.sha256 -or
            $displaced.systemSaveTimeTicks -ne $old.systemSaveTimeTicks -or $displaced.gameId -cne $Trial) {
            throw 'The displaced archive does not match the selected slot.'
        }
        $prior = $change.autos
    }
    $current = @(Get-KmcTrialAutos $Trial)
    if ((ConvertTo-Json -InputObject $current -Compress) -cne (ConvertTo-Json -InputObject $prior -Compress)) {
        throw 'Final rehearsal slots changed.'
    }
}

function Read-KmcOwnerTrial($Trial, $SessionHash, [switch]$BeforeRelease) {
    Assert-KmcDirectoryTreeCloneable (Get-KmcTrialPath $Trial) 'rehearsal evidence'
    $session = Read-KmcTrialRecord $Trial 'session.json' $SessionHash
    $lockName = if ($BeforeRelease) { 'active.lock' } else { 'settled.lock' }
    $lock = Read-KmcTrialRecord $Trial $lockName $session.lockHash
    if ($session.schema -cne 'kmc-owner-rehearsal-1' -or $session.synthetic -isnot [bool] -or !$session.synthetic -or
        $lock.synthetic -isnot [bool] -or !$lock.synthetic -or $lock.toolHash -cne (Get-KmcTrialToolHash) -or
        $session.trial -cne $Trial -or $lock.trial -cne $Trial -or
        $lock.overlayHash -cne (Get-KmcSha256 (Get-KmcTrialPath $Trial 'quarantine\Mods\candidate.stub')) -or
        $session.writer.pid -eq $session.cold.pid -or $session.writer.exited -gt $session.cold.started -or
        (Test-Path -LiteralPath (Get-KmcTrialPath $Trial 'backup')) -or
        (Test-Path -LiteralPath (Get-KmcTrialPath $Trial 'failure.json')) -or
        (!$BeforeRelease -and (Test-Path -LiteralPath (Get-KmcTrialPath $Trial 'active.lock')))) {
        throw 'Inconsistent rehearsal or settlement.'
    }
    $before = Read-KmcTrialRecord $Trial 'before.json' $session.beforeHash
    Assert-KmcTrialInputs $Trial $before
    $after = Read-KmcTrialRecord $Trial 'after.json' $session.afterHash
    $fresh = Get-KmcTrialSnapshot $Trial
    foreach ($surface in 'owner','master','installed') {
        Assert-KmcOwnerTreeRestored $before.$surface $after.$surface $surface
        Assert-KmcOwnerTreeRestored $before.$surface $fresh.$surface $surface
    }
    $writer = Assert-KmcTrialLeg $Trial $session 'writer'
    $cold = Assert-KmcTrialLeg $Trial $session 'cold'
    if ($cold.rotations.Count -ne 0) { throw 'The cold process rotated a save.' }
    Assert-KmcTrialRotation $Trial $session.initial $writer
    Assert-KmcOwnerColdCopy (Get-KmcTrialPath $Trial 'writer\Saved Games') (Get-KmcTrialPath $Trial 'cold\Saved Games') 'Manual_2_return.zks' $session.manualHash
    return $session
}

function Invoke-KmcOwnerTrial($Trial, [ValidateSet('none','cleanup','setup')]$Fault = 'none') {
    $state = @{ childOutstanding = $false; lockHash = Enter-KmcTrialLock $Trial }
    $session = [ordered]@{ schema = 'kmc-owner-rehearsal-1'; synthetic = $true; trial = $Trial; lockHash = $state.lockHash }
    $backupTaken = $false
    $overlayInstalled = $false
    try {
        $before = Get-KmcTrialSnapshot $Trial
        $session.beforeHash = Write-KmcTrialRecord $Trial 'before.json' $before
        Assert-KmcTrialInputs $Trial $before
        try {
            Move-KmcTrialDirectory $Trial 'installed' 'backup'
            $backupTaken = $true
            Assert-KmcTrialBackup $Trial $before.installed
            Move-KmcTrialDirectory $Trial 'overlay' 'installed'
            $overlayInstalled = $true
            if ($Fault -ceq 'setup') { throw 'Injected setup interruption.' }
            foreach ($leg in 'writer','cold') {
                $saves = Get-KmcTrialPath $Trial "$leg\Saved Games"
                [void](New-Item -ItemType Directory -Path $saves)
                [void](New-Item -ItemType Directory -Path (Get-KmcTrialPath $Trial "$leg\Areas"))
                Assert-KmcTrialScope $Trial $leg
                if ($leg -ceq 'writer') {
                    $source = Get-KmcTrialPath $Trial 'master'
                    $leaf = 'Manual_1_source.zks'
                    $pin = Get-KmcSha256 (Join-Path $source $leaf)
                } else {
                    $source = Get-KmcTrialPath $Trial 'writer\Saved Games'
                    $leaf = 'Manual_2_return.zks'
                    $pin = $session.manualHash
                }
                Assert-KmcRecoveryLeafNoLinks (Join-Path $source $leaf) 'trial input'
                [IO.File]::Copy((Join-Path $source $leaf), (Join-Path $saves $leaf), $false)
                Assert-KmcOwnerColdCopy $source $saves $leaf $pin
                if ($leg -ceq 'writer') {
                    $times = @(200,300,100)
                    foreach ($i in 1..3) { New-KmcTrialArchive $Trial "writer\Saved Games\Auto_$i.zks" $Trial $times[$i-1] }
                    New-KmcTrialArchive $Trial 'writer\Saved Games\Auto_4.zks' 'other' 5
                    $session.initial = @(Get-KmcTrialAutos $Trial)
                }
                Assert-KmcTrialProtected $Trial $before
                $session[$leg] = Invoke-KmcTrialWorker $Trial $state $leg $pin
                Assert-KmcTrialProtected $Trial $before
                Assert-KmcTrialScope $Trial $leg
                $observed = Assert-KmcTrialLeg $Trial $session $leg
                if ($leg -ceq 'writer') {
                    Assert-KmcTrialRotation $Trial $session.initial $observed
                    $manual = Read-KmcTrialArchive $Trial 'writer\Saved Games\Manual_2_return.zks'
                    if ($manual.gameId -cne $Trial -or $manual.sha256 -ceq $pin) { throw 'No new trial Manual.' }
                    $session.manualHash = $manual.sha256
                }
            }
        } finally {
            if ($state.childOutstanding) { throw 'Child settlement unknown. Trial locked.' }
            if ($backupTaken) {
                Assert-KmcTrialBackup $Trial $before.installed
                if ($overlayInstalled) { Move-KmcTrialDirectory $Trial 'installed' 'quarantine' }
                Move-KmcTrialDirectory $Trial 'backup' 'installed'
            }
            if ($Fault -ceq 'cleanup') { [void][IO.Directory]::CreateDirectory((Get-KmcTrialPath $Trial 'owner\Saved Games\unexpected')) }
            $after = Get-KmcTrialSnapshot $Trial
            $session.afterHash = Write-KmcTrialRecord $Trial 'after.json' $after
            foreach ($surface in 'owner','master','installed') {
                Assert-KmcOwnerTreeRestored $before.$surface $after.$surface $surface
            }
        }
        $pin = Write-KmcTrialRecord $Trial 'session.json' $session
        [void](Read-KmcOwnerTrial $Trial $pin -BeforeRelease)
        Move-Item -LiteralPath (Get-KmcTrialPath $Trial 'active.lock') -Destination (Get-KmcTrialPath $Trial 'settled.lock')
        return $pin
    } catch {
        [void](Write-KmcTrialRecord $Trial 'failure.json' @{ synthetic = $true; reason = $_.Exception.Message; session = $session })
        throw
    }
}
