[CmdletBinding()] param()
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/PersistenceProfileProtection.ps1')

# Real exclusive lock, request, snapshot, admission checksum and typed registry I/O in a disposable lab.
$guid=[Guid]::NewGuid().ToString('N')
$testRoot=Join-Path ([IO.Path]::GetTempPath()) ('kmc-cavalier-display-'+$guid)
$prefName='Software\KmcCavalierDisplayTest-'+$guid
function Get-KmcLabRoot { $testRoot }
function Open-KmcPersistencePreferenceKey([bool]$Writable) { return [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($prefName,$Writable) }
$script:display=[pscustomobject]@{pixels='1920x1080';logicalPixels='1280x720';remote=$false}
function Get-KmcCavalierDisplay { $script:display }
$script:checks=0
function Check([bool]$Ok,[string]$Name) {
    if (-not $Ok) { throw ('FAIL '+$Name) }
    $script:checks++
    Write-Host ('PASS '+$Name)
}
function Reject([scriptblock]$Body,[string]$Reason) {
    try { & $Body | Out-Null } catch { Check ($_.Exception.Message -like ('*'+$Reason+'*')) ($Reason+' refused ('+$_.Exception.Message+')'); return }
    throw ('Expected refusal: '+$Reason)
}

function Test-MinimalTransition {
    $id = 'cav08-minimal-horse-02'
    $script:record = 110
    $script:moving = $false
    $changed = [datetime]::UtcNow.AddSeconds(-1)
    function Get-WinEvent {
        if ($script:moving) { $script:record++ }
        [pscustomobject]@{RecordId=$script:record;TimeCreated=$changed}
    }
    $a = Get-KmcMinimalWindow $id
    Check ($a -and $a -ceq (Get-KmcMinimalWindow $id)) 'same session and same display'
    $script:record++
    Check ($a -cne (Get-KmcMinimalWindow $id)) 'same display on another connection'
    $script:record--
    $script:display.remote = $true
    Check ($a -cne (Get-KmcMinimalWindow $id)) 'same pixels on different display type'
    $script:display.remote = $false
    $script:moving = $true
    Reject { Get-KmcMinimalWindow $id } 'session changed'
    Reject { Get-KmcMinimalWindow 'cav08-minimal-horse-03' } 'No minimal session binding'
    function Invoke-KmcCavalierDisplayStart { throw 'Cavalier display preflight changed before launch.' }
    function Read-KmcJson { throw 'unexpected session refresh' }
    Reject { Invoke-KmcCavalierDisplayStartRefreshed @{} @{RunId=$id} $null 'unused' 'unused' 'unused' {} } 'preflight changed before launch'
}
Test-MinimalTransition

# A remote desktop session arrives during a run (K07): what the run's own settlement refuses, and with which words. It uses the run, receipts and lock of the script below.
# The recovery that follows is played by the recovery scripts themselves in Test-ReviewedScreenRecovery.ps1.
function Test-InterruptedSettlement {
    $use='Screenmanager Resolution Use Native_h1405027254'; $count='unity.player_session_count_h922449978'; $binary=[Microsoft.Win32.RegistryValueKind]::Binary; $number=[Microsoft.Win32.RegistryValueKind]::DWord
    function Words($Snapshot,[string]$Now,[bool]$After) { try { [void](Get-KmcStartupPreferenceChanges $Snapshot $backups $Now $(if($After){$receiptHash}else{''}) $After); '' } catch { $_.Exception.Message } }
    $key.SetValue($height,1080,$number); $key.SetValue($res,[Convert]::FromBase64String('OAA='),$binary); $key.SetValue($use,0,$number); $key.Flush()
    $interrupted=Get-KmcPersistencePlayerPrefs

    Reject {Restore-TestSettings $receiptHash} 'only the screen settings, as after a remote desktop session'
    Reject {Restore-TestSettings $receiptHash} 'Changed: *Resolution Use Native*'
    Check ((Get-KmcPersistencePlayerPrefs) -ceq $interrupted -and [bool](Assert-KmcRuntimeLockOwner $lock)) 'an interrupted settlement writes nothing and keeps its lock'
    # Beside another changed setting the remote desktop is no explanation.
    $key.SetValue('ANOTHER_SETTING',1,$number); $key.Flush()
    Reject {Restore-TestSettings $receiptHash} 'key set changed'
    $key.DeleteValue('ANOTHER_SETTING'); $key.Flush()
    $foreign=[pscustomobject]@{runId=$run;playerPrefsJson=$original.Replace('"ScreenResolution_h2617989511"','"Another_h1"')}
    $words=Words $foreign $interrupted.Replace('"ScreenResolution_h2617989511"','"Another_h1"') $false
    Check ($words -like '*Another_h1*' -and $words -notlike '*remote desktop*') 'another changed setting is named and never called a remote desktop'
    # A value that changes at every start is passed over only as a Binary value. Beside the screen settings its changed kind is named.
    $entry='{"name":"'+$count+'","kind":"Binary","value":"MQA="}'; $typed='{"name":"'+$count+'","kind":"DWord","value":1}'; $later=$entry.Replace('MQA=','MgA=')
    function With([string]$Json,[string]$Row) { $Json.Substring(0,$Json.Length-1)+','+$Row+']' }
    $counted=[pscustomobject]@{runId=$run;playerPrefsJson=(With $original $entry)}
    $words=Words $counted (With $interrupted $typed) $false
    Check ($words -like ('*'+$count+'*') -and $words -like '*Use Native*' -and $words -notlike '*remote desktop*') 'a session counter of another kind is named beside the screen settings and is no remote desktop'
    $words=Words $counted (With $interrupted $later) $false
    Check ($words -notlike ('*'+$count+'*') -and $words -like '*remote desktop*') 'an ordinary session counter is passed over'
    Check ((Get-KmcPersistencePlayerPrefs) -ceq $interrupted) 'none of these checks changed a value'

    $words=Words $snap $interrupted $true
    Check ($words -like '*remote desktop*' -and $words -notlike '*lock*') 'the same words serve a check without a lock, and speak of none'
    Close-KmcRuntimeLock $lock
}

$run='cav02-foundation-horse-01'
$gameRoot=Join-Path $testRoot 'game'
$save=Join-Path $testRoot 'profile/Saved Games'
$state=Join-Path $testRoot 'runtime-state'
$backups=Join-Path $testRoot 'runtime-backups'
$evidence=Join-Path $testRoot ('runtime-evidence/'+$run)
$paramsPath=Join-Path $gameRoot 'Kingmaker_Data/Managed/UnityModManager/Params.xml'
$requestPath=Join-Path $evidence 'runtime-request.json'
$receiptPath=Join-Path $evidence 'cavalier-display-start.json'
$width='Screenmanager Resolution Width_h182942802'
$height='Screenmanager Resolution Height_h2627697771'
$res='ScreenResolution_h2617989511'
$key=$null
$lock=$null
try {
    foreach($dir in @($save,$state,$backups,$evidence,(Split-Path $paramsPath))) { [void][IO.Directory]::CreateDirectory($dir) }
    [IO.File]::WriteAllText($paramsPath,'<Param/>')
    Write-KmcJsonAtomic (Join-Path $testRoot 'environment-intake.json') @{requestedLayout=@{kingmakerInstallDir=$gameRoot;kingmakerSaveRoot=$save}}
    $key=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($prefName)
    $key.SetValue($width,1920,[Microsoft.Win32.RegistryValueKind]::DWord)
    $key.SetValue($height,1200,[Microsoft.Win32.RegistryValueKind]::DWord)
    $key.SetValue('Screenmanager Resolution Use Native_h1405027254',1,[Microsoft.Win32.RegistryValueKind]::DWord)
    $key.SetValue('Screenmanager Fullscreen mode_h3630240806',1,[Microsoft.Win32.RegistryValueKind]::DWord)
    $key.SetValue($res,[Convert]::FromBase64String('MAA='),[Microsoft.Win32.RegistryValueKind]::Binary)
    $key.Flush()
    $original=Get-KmcPersistencePlayerPrefs
    $lock=Open-KmcRuntimeLock $state $run
    $request=[ordered]@{runId=$run;scenario='cavalier-isolated-create';transactionToken=$lock.Token;commit='a'*40;dllSha256='b'*64}
    Write-KmcJsonAtomic $requestPath $request
    $requestHash=Get-KmcSha256 $requestPath
    $pin=Get-KmcCavalierDisplayPlanHash $run $request.scenario $request.commit $request.dllSha256
    $snap=New-KmcPersistenceProfileSnapshot $lock $save $gameRoot $backups
    $snapPath=Join-Path $backups ('profile-'+$run+'/snapshot.json')
    $pre=New-KmcCavalierDisplayPreflight $lock $request $snap $snapPath $pin
    Check ($pre.mode -ceq 'observed-console' -and $original -ceq (Get-KmcPersistencePlayerPrefs) -and -not (Test-Path $receiptPath)) 'locked preflight on the observed console reads the original state'
    $started=@{count=0}
    function Start-TestGame([scriptblock]$Start) { Invoke-KmcCavalierDisplayStart $pre $lock $snap $snapPath $requestPath $requestHash $Start }
    function Restore-TestSettings([string]$Hash,[switch]$Preview) {
        Restore-KmcPersistenceStartupSettings -Lock $lock -Snapshot $snap -BackupRoot $backups -CavalierDisplayReceiptSha256 $Hash -ExpectedCurrentParamsSha256 (Get-KmcSha256 $paramsPath) -ExpectedCurrentPrefsSha256 (Get-KmcTextSha256 (Get-KmcPersistencePlayerPrefs)) -WhatIf:$Preview -Confirm:$false
    }

    $bad=@{}+$request; $bad.scenario='cavalier-isolated-paw'
    Reject {Get-KmcCavalierDisplayMode $bad $pin $original} 'Undeclared Cavalier'
    $bad=@{}+$request; $bad.runId='cav02-foundation-horse-03'
    Reject {Get-KmcCavalierDisplayMode $bad $pin $original} 'Undeclared Cavalier'
    Reject {Get-KmcCavalierDisplayMode $bad '' $original} 'Unsupported Cavalier display'
    $bad=@{}+$request; $bad.commit='c'*40
    Reject {Get-KmcCavalierDisplayMode $bad $pin $original} 'candidate or plan pin differs'
    $bad=@{}+$request; $bad.transactionToken='1'*64
    Reject {New-KmcCavalierDisplayPreflight $lock $bad $snap $snapPath $pin} 'lost transaction'
    $script:display.remote=$true
    Reject {Start-TestGame { $started.count++ }} 'Unsupported Cavalier display'
    $script:display.pixels='1920x1200'
    Reject {Start-TestGame { $started.count++ }} 'preflight changed'
    $script:display.remote=$false
    $script:display.pixels='1280x720'
    Reject {Start-TestGame { $started.count++ }} 'Unsupported Cavalier display'
    $script:display.pixels='1920x1080'
    $script:display.logicalPixels='1920x1080'
    Reject {Start-TestGame { $started.count++ }} 'Unsupported Cavalier display'
    $script:display.logicalPixels='1280x720'
    $bad=$original.Replace($height,'another key')
    Reject {Assert-KmcCavalierDisplayPrefs $bad} 'Missing or ambiguous'
    $key.SetValue($height,'1200',[Microsoft.Win32.RegistryValueKind]::String)
    Reject {Get-KmcCavalierDisplayMode $request $pin (Get-KmcPersistencePlayerPrefs)} 'Unsupported original'
    $key.SetValue($height,1080,[Microsoft.Win32.RegistryValueKind]::DWord)
    Reject {Start-TestGame { $started.count++ }} 'lost transaction'
    $key.SetValue($height,1200,[Microsoft.Win32.RegistryValueKind]::DWord)
    $bytes=[IO.File]::ReadAllBytes($snapPath)
    [IO.File]::AppendAllText($snapPath,' ')
    Reject {Start-TestGame { $started.count++ }} 'preflight changed'
    [IO.File]::WriteAllBytes($snapPath,$bytes)
    Check ($started.count -eq 0 -and -not (Test-Path $receiptPath)) 'no rejected preflight reaches the external process start'
    Reject {Start-TestGame { throw 'simulated external launch failure' }} 'simulated external launch failure'
    Restore-TestSettings ''
    Check ((Get-KmcPersistencePlayerPrefs) -ceq $original) 'failed external start restores unchanged settings without a console allowance'
    $attributionPath=Join-Path $evidence 'orchestration.json'
    Write-KmcJsonAtomic $attributionPath @{runId=$run;scenario=$request.scenario}
    Reject {Restore-TestSettings (Get-KmcSha256 $receiptPath)} 'requires the launcher attribution'
    Move-Item -LiteralPath $receiptPath -Destination (Join-Path $evidence 'simulated-failed-start.json')
    $receiptHash=Start-TestGame {
        $started.count++
        $key.SetValue($height,1080,[Microsoft.Win32.RegistryValueKind]::DWord)
        $key.SetValue($res,[Convert]::FromBase64String('OAA='),[Microsoft.Win32.RegistryValueKind]::Binary)
        $key.Flush()
    }
    Check ($started.count -eq 1 -and $receiptHash -ceq (Get-KmcSha256 $receiptPath)) 'one external start with a durable receipt'
    $attributed=@{runId=$run;scenario=$request.scenario;kingmakerProcessId=1234;cavalierDisplayReceiptSha256=('0'*64)}
    Write-KmcJsonAtomic $attributionPath $attributed
    Reject {Restore-TestSettings $receiptHash} 'requires the launcher attribution'
    $attributed.cavalierDisplayReceiptSha256=$receiptHash
    Write-KmcJsonAtomic $attributionPath $attributed
    $changed=Get-KmcPersistencePlayerPrefs
    Reject {Restore-TestSettings ('0'*64)} 'restore identity differs'
    $key.SetValue($width,1280,[Microsoft.Win32.RegistryValueKind]::DWord)
    Reject {Restore-TestSettings $receiptHash} 'outside the observed'
    $key.SetValue($width,1920,[Microsoft.Win32.RegistryValueKind]::DWord)
    $key.SetValue($res,[Convert]::FromBase64String('MAA='),[Microsoft.Win32.RegistryValueKind]::Binary)
    Reject {Restore-TestSettings $receiptHash} 'Incomplete Cavalier'
    # A single typed height change is still refused in live settlement, for another
    # L11 attempt and for the historical run without its exact recovery inputs.
    $heightOnly=Get-KmcPersistencePlayerPrefs
    $historical=[pscustomobject]@{runId='cav02-demanding-l11-01';playerPrefsJson=$original}
    Reject {Get-KmcStartupPreferenceChanges $historical $backups $heightOnly '' $false} 'outside the observed'
    Reject {Get-KmcStartupPreferenceChanges $historical $backups $heightOnly '' $true} 'exact recorded settings'
    $historical.runId='cav02-demanding-l11-02'
    Reject {Get-KmcStartupPreferenceChanges $historical $backups $heightOnly '' $true} 'outside the observed'
    $key.SetValue($res,'OAA=',[Microsoft.Win32.RegistryValueKind]::String)
    Reject {Restore-TestSettings $receiptHash} 'outside the observed'
    $key.SetValue($res,[Convert]::FromBase64String('MgA='),[Microsoft.Win32.RegistryValueKind]::Binary)
    Reject {Restore-TestSettings $receiptHash} 'outside the observed'
    $key.SetValue($res,[Convert]::FromBase64String('OAA='),[Microsoft.Win32.RegistryValueKind]::Binary)
    Restore-TestSettings $receiptHash -Preview
    Check ((Get-KmcPersistencePlayerPrefs) -ceq $changed) 'restoration WhatIf leaves both typed values intact'
    Restore-TestSettings $receiptHash
    Check ((Get-KmcPersistencePlayerPrefs) -ceq $original -and $key.GetValueKind($height) -eq 'DWord' -and $key.GetValueKind($res) -eq 'Binary') 'verified restoration returns every original value and kind'
    Write-KmcJsonAtomic (Join-Path $evidence 'cavalier-profile-settled.json') @{runId=$run;profileRestoredAndVerified=$true}
    Reject {Restore-TestSettings $receiptHash} 'already settled'
    Remove-Item -LiteralPath (Join-Path $evidence 'cavalier-profile-settled.json')
    Test-InterruptedSettlement
    $lock=$null

    # Another PC's own settled screen: the second PC's real values (1600x900, saved fixed 1280x720).
    foreach($leaf in 'cavalier-display-start.json','orchestration.json') { Remove-Item -LiteralPath (Join-Path $evidence $leaf) }
    Move-Item -LiteralPath (Split-Path $snapPath) -Destination (Join-Path $testRoot 'first-profile')
    $native='Screenmanager Resolution Use Native_h1405027254'; $full='Screenmanager Fullscreen mode_h3630240806'
    function Set-Screen([int]$W,[int]$H,[int]$N) {
        $key.SetValue($width,$W,[Microsoft.Win32.RegistryValueKind]::DWord); $key.SetValue($height,$H,[Microsoft.Win32.RegistryValueKind]::DWord)
        $key.SetValue($native,$N,[Microsoft.Win32.RegistryValueKind]::DWord); $key.Flush()
    }
    $key.SetValue($res,[Convert]::FromBase64String('MQA='),[Microsoft.Win32.RegistryValueKind]::Binary)
    Set-Screen 1280 720 0
    $script:display=[pscustomobject]@{pixels='1600x900';logicalPixels='1600x900';remote=$false}
    $own=Get-KmcPersistencePlayerPrefs
    Check ((Get-KmcCavalierDisplayMode $request $pin $own) -ceq 'own-display') 'a fixed size inside the screen is its own display'
    $undeclared=@{}+$request; $undeclared.runId='kmtest-1'
    Check ((Get-KmcCavalierDisplayMode $undeclared '' $own) -ceq 'own-display') 'an ordinary create run may use its own display'
    $bad=@{}+$request; $bad.commit='c'*40
    Reject {Get-KmcCavalierDisplayMode $bad $pin $own} 'candidate or plan pin differs'
    Set-Screen 1600 900 1
    Check ((Get-KmcCavalierDisplayMode $request $pin (Get-KmcPersistencePlayerPrefs)) -ceq 'own-display') 'the native size of the screen is its own display'
    foreach($row in @(@(1280,720,1),@(1920,1080,0),@(1600,1000,0),@(800,600,0),@(1280,720,2),@(1920,1200,0),@(1920,1200,1))) {
        Set-Screen $row[0] $row[1] $row[2]
        Reject {Get-KmcCavalierDisplayMode $request $pin (Get-KmcPersistencePlayerPrefs)} 'Unsupported'
    }
    Set-Screen 1280 720 0
    $key.SetValue($full,3,[Microsoft.Win32.RegistryValueKind]::DWord)
    Reject {Get-KmcCavalierDisplayMode $request $pin (Get-KmcPersistencePlayerPrefs)} 'Unsupported original'
    $key.SetValue($full,1,[Microsoft.Win32.RegistryValueKind]::DWord)
    Reject {Get-KmcCavalierDisplayMode $request $pin $own.Replace($width,'another key')} 'Missing or ambiguous'
    $script:display.remote=$true
    Reject {Get-KmcCavalierDisplayMode $request $pin $own} 'Unsupported original'
    $script:display.remote=$false
    # DATA's settings keep their own modes, also on a local 1920x1200 screen.
    Check ((Get-KmcCavalierDisplayMode $request $pin $original ([pscustomobject]@{pixels='1920x1200';logicalPixels='1920x1200';remote=$false})) -ceq 'matched') 'DATA on its own screen stays matched'
    Reject {Get-KmcCavalierDisplayMode $request $pin $original} 'Unsupported Cavalier display'

    # A whole run: unchanged settings settle, any changed display value is refused, also DATA's allowed pair.
    $lock=Open-KmcRuntimeLock $state $run
    $request.transactionToken=$lock.Token
    Write-KmcJsonAtomic $requestPath $request
    $requestHash=Get-KmcSha256 $requestPath
    $snap=New-KmcPersistenceProfileSnapshot $lock $save $gameRoot $backups
    $pre=New-KmcCavalierDisplayPreflight $lock $request $snap $snapPath $pin
    $receiptHash=Start-TestGame { $started.count++ }
    Write-KmcJsonAtomic $attributionPath @{runId=$run;scenario=$request.scenario;kingmakerProcessId=1234;cavalierDisplayReceiptSha256=$receiptHash}
    Check ($pre.mode -ceq 'own-display' -and $started.count -eq 2) 'the own display starts one game with a receipt'
    $key.SetValue($height,768,[Microsoft.Win32.RegistryValueKind]::DWord)
    Reject {Restore-TestSettings $receiptHash} 'outside the observed'
    $key.SetValue($height,720,[Microsoft.Win32.RegistryValueKind]::DWord)
    $key.SetValue($res,[Convert]::FromBase64String('OAA='),[Microsoft.Win32.RegistryValueKind]::Binary)
    Reject {Restore-TestSettings $receiptHash} 'outside the observed'
    $key.SetValue($res,[Convert]::FromBase64String('MQA='),[Microsoft.Win32.RegistryValueKind]::Binary)
    Restore-TestSettings $receiptHash
    Check ((Get-KmcPersistencePlayerPrefs) -ceq $own) 'the own display settles with every value unchanged'
    Write-Host ("CAVALIER DISPLAY PASS=$script:checks FAIL=0")
} finally {
    if ($null -ne $lock) { Close-KmcRuntimeLock $lock }
    if ($null -ne $key) { $key.Dispose(); [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKey($prefName) }
    # Retain the small fixture and receipts under TEMP for inspection.
}
