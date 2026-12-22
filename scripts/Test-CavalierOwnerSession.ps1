[CmdletBinding()]
param()

# Offline rehearsal only. All writes go into fresh, retained obj trees.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime\RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'cavalier\CavalierOwnerSession.ps1')
. (Join-Path $PSScriptRoot 'cavalier\OwnerSessionRehearsal.ps1')
. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdict.ps1')

$script:checks = 0
function Confirm-Trial([bool]$Condition, [string]$Name) {
    if (!$Condition) { throw "FAIL $Name" }
    $script:checks++
    Write-Output "PASS (offline) $Name"
}
function Confirm-TrialRefused([scriptblock]$Block, [string]$Reason, [string]$Name) {
    try { & $Block | Out-Null }
    catch {
        if ($_.Exception.Message -notmatch $Reason) { throw }
        Confirm-Trial $true $Name
        return
    }
    throw "FAIL expected refusal for $Name"
}

$worksheet = & (Join-Path $PSScriptRoot 'New-CavalierOwnerWorksheet.ps1') | ConvertFrom-Json
$points = @($worksheet.steps | ForEach-Object { $_.observations })
Confirm-Trial (($worksheet.steps.step -join ',') -ceq 'M1,M2,M3' -and $points.Count -eq 9 -and
    @($points | Where-Object { $_.result -cne 'PENDING' -or $_.seen }).Count -eq 0) 'all owner observations left blank'
$human = @($points | Where-Object ownerOnly | ForEach-Object point)
Confirm-Trial (($human -join ',') -ceq 'Q01.hire,Q01.petscreen,Q01.occupied,Q02.travel,Q02.remount,Q02.prepared,Q11.oldpair') 'seven human-only points'
$road = & (Join-Path $PSScriptRoot 'New-CavalierOwnerWorksheet.ps1') -Step M2 | ConvertFrom-Json
Confirm-Trial ($road.steps.Count -eq 1 -and $road.steps[0].observations.Count -eq 3) 'individual worksheet'
$trial = New-KmcOwnerTrial
$root = Get-KmcTrialPath $trial
Write-Output "Synthetic rehearsal $root"
$pin = Invoke-KmcOwnerTrial $trial
$session = Read-KmcOwnerTrial $trial $pin
Write-Output "Rehearsal session.json SHA256 $pin"
$writer = Assert-KmcTrialLeg $trial $session 'writer'
$cold = Assert-KmcTrialLeg $trial $session 'cold'
Confirm-Trial ($session.synthetic -and $writer.directOpensDenied -eq 12 -and $cold.directOpensDenied -eq 14) 'protected trial files deny direct reads and writes to both children'
Confirm-Trial (($writer.rotations.replaced -join ',') -ceq 'Auto_3.zks,Auto_1.zks,Auto_2.zks,Auto_3.zks') 'full same-campaign rotation and wrap, oldest first'
Confirm-Trial ($cold.pid -ne $writer.pid -and $cold.root -ne $writer.root -and
    $cold.visible.Count -eq 1 -and $cold.loaded.sha256 -ceq $session.manualHash) 'fresh process reads the exact Manual in its own root'
Confirm-Trial (!(Test-Path -LiteralPath (Join-Path $root 'active.lock')) -and $session.beforeHash -ceq $session.afterHash) 'exact cleanup of toy installation, profile, master and cloud marker before release'
Confirm-TrialRefused { Read-KmcOwnerTrial $trial ('0' * 64) } 'evidence differs' 'foreign session pin'
Confirm-TrialRefused { Read-KmcTrialRecord $trial 'cold-observed.json' $session.writer.observedHash } 'evidence differs' 'substituted process receipt'
$contract = Get-Content -Raw -Encoding UTF8 -LiteralPath $KmcVerdictContractPath | ConvertFrom-Json
foreach ($step in $worksheet.steps) {
    $attempt = [pscustomobject]@{ record = 'session.json'; recordSha256 = $pin; result = 'PENDING' }
    $check = Test-KmcVerdictPlay $attempt ('manual/' + $step.step) $null $root $false @() $contract.manualSession
    Confirm-Trial ($null -eq $contract.manualSession -and $check.wrong.Count -gt 0 -and $null -eq $check.started) "ledger refuses rehearsal as $($step.step)"
}
$mixed = Read-KmcTrialRecord $trial 'session.json' $pin
$mixed.cold.pid = $mixed.writer.pid
Confirm-TrialRefused { Assert-KmcTrialLeg $trial $mixed 'cold' } 'Unbound cold' 'wrong cold process'

$before = $session.initial
$after = $writer.rotations[0].autos
Confirm-TrialRefused { Get-KmcOwnerRotatedSlot $before $after $trial 3 $true $true } 'normal multi-slot' 'Ironman'
Confirm-TrialRefused { Get-KmcOwnerRotatedSlot $before $after $trial 3 $false $false } 'normal multi-slot' 'autosaves disabled'
Confirm-TrialRefused { Get-KmcOwnerRotatedSlot $before $after $trial 1 $true $false } 'normal multi-slot' 'forced single slot'
Confirm-TrialRefused { Get-KmcOwnerRotatedSlot $before $after $trial 4 $true $false } 'full campaign' 'partial inventory'
Confirm-TrialRefused { Get-KmcOwnerRotatedSlot $before $before $trial 3 $true $false } 'did not rotate' 'missing overwrite'
$ambiguous = (Read-KmcTrialRecord $trial 'session.json' $pin).initial
$ambiguous[1].systemSaveTimeTicks = $ambiguous[2].systemSaveTimeTicks
Confirm-TrialRefused { Get-KmcOwnerRotatedSlot $ambiguous $after $trial 3 $true $false } 'unique oldest' 'ambiguous oldest slot'
$after[3].sha256 = '0' * 64
Confirm-TrialRefused { Get-KmcOwnerRotatedSlot $before $after $trial 3 $true $false } 'unselected' 'foreign campaign overwritten'

$writerSaves = Join-Path $writer.root 'Saved Games'
$coldSaves = Join-Path $cold.root 'Saved Games'
Confirm-TrialRefused { Assert-KmcOwnerColdCopy $writerSaves $coldSaves '..\Manual_2_return.zks' $session.manualHash } 'Manual name' 'path traversal'
Confirm-TrialRefused { Assert-KmcOwnerColdCopy $writerSaves $coldSaves 'Manual_2_return.zks' ('0' * 64) } 'writer pin' 'cold load from unpinned bytes'
Confirm-TrialRefused { Assert-KmcOwnerSeparateTrees @($writerSaves,$writer.root) } 'overlaps' 'nested protected tree'
Confirm-TrialRefused { Assert-KmcOwnerSeparateTrees @($writerSaves,$writerSaves) } 'overlaps' 'shared protected tree'
Confirm-TrialRefused { Assert-KmcOwnerSaveScope $cold.root $coldSaves (Join-Path $writer.root 'Areas') @($writer.root) } 'outside' 'stash escaping run root'
Confirm-TrialRefused { Assert-KmcOwnerSaveScope $cold.root $writerSaves (Join-Path $cold.root 'Areas') @($writer.root) } 'outside' 'save enumeration outside run root'
Confirm-TrialRefused { Get-KmcTrialPath $trial '..\saves' } 'Invalid rehearsal path' 'worker path escape'

$failed = New-KmcOwnerTrial
Write-Output "Cleanup fault $(Get-KmcTrialPath $failed)"
Confirm-TrialRefused { Invoke-KmcOwnerTrial $failed -Fault cleanup } 'owner changed' 'new empty protected directory prevents release'
Confirm-TrialRefused { Enter-KmcTrialLock $failed } 'Unsettled rehearsal lock' 'next admission refused after failed cleanup'
Confirm-Trial ((Test-Path -LiteralPath (Get-KmcTrialPath $failed 'failure.json')) -and
    !(Test-Path -LiteralPath (Get-KmcTrialPath $failed 'settled.lock'))) 'fault evidence kept without a settled lock'

$early = New-KmcOwnerTrial
Write-Output "Interrupted preparation $(Get-KmcTrialPath $early)"
Confirm-TrialRefused { Invoke-KmcOwnerTrial $early -Fault setup } 'Injected setup' 'interrupted preparation'
Confirm-Trial ((Get-KmcSha256 (Get-KmcTrialPath $early 'before.json')) -ceq (Get-KmcSha256 (Get-KmcTrialPath $early 'after.json'))) 'rollback runs even on interrupted preparation'

$traps = New-KmcOwnerTrial
$rejectCloud = New-KmcOwnerTrial
$marker = Get-KmcTrialPath $rejectCloud 'owner\offline.stub'
[IO.File]::WriteAllText($marker,'{"synthetic":true,"current":"[AppID 640820] offlineMode=false"}')
Confirm-TrialRefused { Invoke-KmcOwnerTrial $rejectCloud } 'offline-cloud mode' 'online cloud marker refuses startup'
Confirm-TrialRefused { Get-KmcOfflineCloudEvidenceDisposition $null '[AppID 640820] offlineMode=true' } 'offline-cloud mode' 'historical cloud evidence cannot admit a session'
$extra = Get-KmcTrialPath $traps 'owner\Saved Games\extra.zks'
[void](Write-KmcTrialRecord $traps 'owner\Saved Games\extra.zks' @{ synthetic = $true })
Confirm-TrialRefused { Invoke-KmcOwnerTrial $traps } 'Unprotected trial input' 'unaccounted save refuses startup'
Confirm-Trial (!(Test-Path -LiteralPath (Get-KmcTrialPath $traps 'backup')) -and
    (Test-Path -LiteralPath $extra)) 'no move or launch for failed intake'
$protected = Get-KmcTrialPath $traps 'owner'
$prior = Get-KmcOwnerTreeSnapshot $protected
$marker = Get-KmcTrialPath $traps 'owner\offline.stub'
$time = [IO.File]::GetLastWriteTimeUtc($marker)
$bytes = [IO.File]::ReadAllBytes($marker)
$bytes[0] = 32
[IO.File]::WriteAllBytes($marker, $bytes)
[IO.File]::SetLastWriteTimeUtc($marker, $time)
Confirm-TrialRefused { Assert-KmcOwnerTreeRestored $prior (Get-KmcOwnerTreeSnapshot $protected) 'offline marker' } 'offline marker changed' 'same-length same-time protected drift'
$alias = Get-KmcTrialPath $traps 'alias'
[void](New-Item -ItemType Junction -Path $alias -Target $protected)
try { Confirm-TrialRefused { Assert-KmcOwnerSeparateTrees @($alias,$protected) } 'reparse point' 'junction alias' }
finally {
    if ((Get-Item -LiteralPath $alias -Force).LinkType -ceq 'Junction') { [IO.Directory]::Delete($alias,$false) }
}
$master = Get-KmcTrialPath $traps 'master'
$link = Get-KmcTrialPath $traps 'master\alias.stub'
[void](New-Item -ItemType HardLink -Path $link -Target $marker)
try { Confirm-TrialRefused { Get-KmcOwnerTreeSnapshot $master } 'hard link' 'hard-linked file' }
finally {
    if ((Get-Item -LiteralPath $link -Force).LinkType -ceq 'HardLink') { Remove-Item -LiteralPath $link }
}

if (!$script:checks) { throw 'No owner rehearsal checks ran.' }
Write-Output "TOTAL PASS=$script:checks FAIL=0 (offline only, no native or human credit)"
