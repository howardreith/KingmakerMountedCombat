[CmdletBinding()] param()
# The reviewed recovery of the screen settings after a remote desktop session arrived during a run (K07), played to its end by the recovery scripts themselves:
# Recover-KingmakerRuntimeTransaction.ps1 and then Recover-KmcPersistenceProfile.ps1 -AfterTransactionRecovery, each call in a process of its own, from a
# git-initialised copy of this repository's runtime scripts inside a temporary lab with its own game folder, Mods, saves, profile and records.
# What is real: every check, lock, transaction record, preview, write and receipt of these two scripts.
# What is simulated, and nothing else:
#   1. The game: a block that writes the values a remote desktop leaves behind. No game and no remote desktop session is started or ended.
#   2. The screen that the run's start reads: a console of 1920x1080.
#   3. The registry key: in the copy the name of the game's key is replaced by that of a throwaway key. The game's own key is neither read nor written.
#   4. The review: one line in the copy names this run and the one change of Use Native. In a real case such a line is written for the one run, read by a second pair of eyes
#      and never pushed. The repository's list of reviewed runs stays as it is.
#   5. In the second lab only: one line in the copy, behind the taking of the recovery lock, changes a file at that moment.
$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
if(@(Get-Process -Name Kingmaker,Wrath,UnityModManager -ErrorAction SilentlyContinue).Count-ne0){throw 'A game is running; the recovery scripts refuse beside it, so this test does not start.'}
$host51=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$guid=[Guid]::NewGuid().ToString('N').Substring(0,12);$root=Join-Path ([IO.Path]::GetTempPath()) ('kmc-screen-recovery-'+$guid)
$gameKey='Software\Owlcat Games\Pathfinder Kingmaker';$bytewise=[Text.Encoding]::GetEncoding(28591)
$useNative='Screenmanager Resolution Use Native_h1405027254';$height='Screenmanager Resolution Height_h2627697771';$resolution='ScreenResolution_h2617989511';$session='unity.player_session_count_h922449978'
$script:checks=0
function Check([bool]$Ok,[string]$Name){if(-not$Ok){throw ('FAIL '+$Name)};$script:checks++;Write-Host ('PASS '+$Name)}
function Hash([string]$Path){(Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()}

function Get-TextHash([string]$Text){[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($Text))).Replace('-','').ToLowerInvariant()}

# The run that is interrupted, in a process of its own: when it ends it has left its lock behind as a run does that could not settle.
$interrupted=@'
param([string]$Repo,[string]$RunId,[string]$Package)
$ErrorActionPreference='Stop'
. (Join-Path $Repo 'scripts\runtime\RuntimeHarness.Common.ps1')
. (Join-Path $Repo 'scripts\runtime\PersistenceProfileProtection.ps1')
function Get-KmcCavalierDisplay {[pscustomobject]@{pixels='1920x1080';logicalPixels='1280x720';remote=$false}}
$lab=Get-KmcLabRoot;$state=Join-Path $lab 'runtime-state';$backups=Join-Path $lab 'runtime-backups';$layout=(Read-KmcJson (Join-Path $lab 'environment-intake.json')).requestedLayout
$lock=Open-KmcRuntimeLock -StateRoot $state -RunId $RunId
[void](New-KmcRunTransactionState -Lock $lock -Mode no-save-v1 -LiveModsRoot $layout.kingmakerModsRoot -SaveRoot $layout.kingmakerSaveRoot -StateRoot $state -ModsBefore (Get-KmcDirectoryManifest $layout.kingmakerModsRoot) -SavesBefore (Get-KmcSaveMetadataInventory $layout.kingmakerSaveRoot) -StartupSmoke -StartupSmokeScenario cavalier-isolated-create)
$snapshot=New-KmcPersistenceProfileSnapshot $lock $layout.kingmakerSaveRoot $layout.kingmakerInstallDir $backups
[void](Enter-KmcModsTransaction -Lock $lock -LiveModsRoot $layout.kingmakerModsRoot -PackagePath $Package -StateRoot $state -BackupRoot $backups -StagingRoot (Join-Path $lab 'runtime-staging'))
$evidence=Join-Path $lab ('runtime-evidence\'+$RunId);$requestPath=Join-Path $evidence 'runtime-request.json';$snapshotPath=Join-Path $backups ('profile-'+$RunId+'\snapshot.json')
$request=[ordered]@{runId=$RunId;scenario='cavalier-isolated-create';transactionToken=$lock.Token;commit='a'*40;dllSha256='b'*64}
Write-KmcJsonAtomic $requestPath $request
$preflight=New-KmcCavalierDisplayPreflight $lock $request $snapshot $snapshotPath (Get-KmcCavalierDisplayPlanHash $RunId $request.scenario $request.commit $request.dllSha256)
$receipt=Invoke-KmcCavalierDisplayStart $preflight $lock $snapshot $snapshotPath $requestPath (Get-KmcSha256 $requestPath) {
    $key=Open-KmcPersistencePreferenceKey $true
    $key.SetValue('Screenmanager Resolution Height_h2627697771',1080,'DWord');$key.SetValue('ScreenResolution_h2617989511',[Convert]::FromBase64String('OAA='),'Binary')
    $key.SetValue('Screenmanager Resolution Use Native_h1405027254',0,'DWord');$key.SetValue('unity.player_session_count_h922449978',[Convert]::FromBase64String('MgA='),'Binary');$key.Dispose()
    [IO.File]::WriteAllText($snapshot.paramsPath,[IO.File]::ReadAllText($snapshot.paramsPath).Replace('2026-12-30T10:00:00','2026-12-31T08:00:00'))
}
Write-KmcJsonAtomic (Join-Path $evidence 'orchestration.json') @{runId=$RunId;scenario=$request.scenario;kingmakerProcessId=1234;cavalierDisplayReceiptSha256=$receipt}
$params=Get-KmcSha256 $snapshot.paramsPath;$prefs=Get-KmcPersistencePlayerPrefs;$said=''
try{Restore-KmcPersistenceStartupSettings -Lock $lock -Snapshot $snapshot -BackupRoot $backups -CavalierDisplayReceiptSha256 $receipt -ExpectedCurrentParamsSha256 $params -ExpectedCurrentPrefsSha256 (Get-KmcTextSha256 $prefs) -Confirm:$false}catch{$said=$_.Exception.Message}
$same=(Get-KmcSha256 $snapshot.paramsPath)-ceq$params-and(Get-KmcPersistencePlayerPrefs)-ceq$prefs
Abandon-KmcRuntimeLock $lock
'RESULT '+([ordered]@{said=$said;same=$same;token=$lock.Token;receipt=$receipt}|ConvertTo-Json -Compress)
'@

# One process; what it refused is its own message, whole, on one line.
function Invoke-Child([string]$Command){
    $start=[Diagnostics.ProcessStartInfo]::new($host51,'-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command "try{'+$Command+';exit 0}catch{[Console]::Out.WriteLine(''REFUSED ''+$_.Exception.Message);exit 3}"')
    $start.UseShellExecute=$false;$start.RedirectStandardInput=$true;$start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true;$start.CreateNoWindow=$true
    [void]$start.EnvironmentVariables.Remove('PSModulePath')
    $process=[Diagnostics.Process]::Start($start);$process.StandardInput.Close();$errors=$process.StandardError.ReadToEndAsync();$text=$process.StandardOutput.ReadToEnd();$process.WaitForExit()
    $text=$text.Trim()+$errors.GetAwaiter().GetResult().Trim()
    # The scripts refuse beside a game. One that opens in the middle of this test spoils it: a failure, named for what it is.
    if($text-match'Runtime state is ambiguous|unexpected Kingmaker process'){throw ('FAIL a game was opened during this test, and the recovery scripts refuse beside it: '+$text)}
    [pscustomobject]@{code=$process.ExitCode;text=$text}
}
function Read-Prefs {
    $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($keyName)
    try{@($key.GetValueNames()|Sort-Object|ForEach-Object{$value=$key.GetValue($_);if($value-is[byte[]]){$value=[Convert]::ToBase64String($value)};$_+'|'+$key.GetValueKind($_)+'|'+$value})-join"`n"}finally{$key.Dispose()}
}
function Set-Pref([string]$Name,$Value,[string]$Kind){$key=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($keyName);try{$key.SetValue($Name,$Value,$Kind);$key.Flush()}finally{$key.Dispose()}}
# The whole lab but for the copied scripts: every folder, every file with its bytes and its time, and the settings. Compared, not sampled.
function Read-Lab {
    $files=@(Get-ChildItem -LiteralPath $lab -Force|Where-Object Name -CNE 'worktrees'|ForEach-Object{$_;if($_.PSIsContainer){Get-ChildItem -LiteralPath $_.FullName -Recurse -Force}})
    @($files|ForEach-Object{$name=$_.FullName.Substring($lab.Length+1);if($_.PSIsContainer){$name}else{$name+'|'+$_.LastWriteTimeUtc.Ticks+'|'+(Hash $_.FullName)}}|Sort-Object)+@((Read-Prefs)-split"`n")
}
function Same($Before,$After){(@($Before)-join"`n")-ceq(@($After)-join"`n")}
function Keep([string]$Path){[pscustomobject]@{path=$Path;there=(Test-Path -LiteralPath $Path);bytes=$(if(Test-Path -LiteralPath $Path){[IO.File]::ReadAllBytes($Path)});time=[IO.File]::GetLastWriteTimeUtc($Path)}}
function Return-Kept($Kept){if($Kept.there){[IO.File]::WriteAllBytes($Kept.path,$Kept.bytes);[IO.File]::SetLastWriteTimeUtc($Kept.path,$Kept.time)}else{[IO.File]::Delete($Kept.path)}}
function Add-Line([string]$File,[string]$Before,[string]$Line){
    $at=$File.IndexOf($Before);if($at-lt0-or$File.IndexOf($Before,$at+1)-ge0){throw ('The place for a line of the copy is not there exactly once: '+$Before)}
    $File.Insert($at,$Line+"`r`n")
}

# A lab with its own folders and key, the interrupted run in it, and the run's transaction recovered by the script that does it.
function New-InterruptedRun([string]$Name) {
    $repo=Join-Path $lab 'worktrees\repo';[void][IO.Directory]::CreateDirectory((Join-Path $repo 'scripts'))
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'runtime') -Destination $copy -Recurse
    & git -C $repo init -q
    foreach($file in Get-ChildItem -LiteralPath $copy -Recurse -Filter *.ps1){$text=[IO.File]::ReadAllText($file.FullName,$bytewise);if($text.Contains($gameKey)){[IO.File]::WriteAllText($file.FullName,$text.Replace($gameKey,$keyName),$bytewise)}}
    Check (@(Get-ChildItem -LiteralPath $copy -Recurse -File|Where-Object{[IO.File]::ReadAllText($_.FullName,$bytewise).IndexOf('Owlcat Games\Pathfinder Kingmaker',[StringComparison]::OrdinalIgnoreCase)-ge0-and$_.Extension-ceq'.ps1'}).Count-eq0) ($Name+': no script of the copy names the game''s registry key')
    foreach($leaf in 'Recover-KingmakerRuntimeTransaction.ps1','Recover-KmcPersistenceProfile.ps1','RuntimeHarness.Common.ps1'){Check ((Hash (Join-Path $copy $leaf))-ceq(Hash (Join-Path $PSScriptRoot ('runtime\'+$leaf)))) ($Name+': '+$leaf+' is the repository''s own, byte for byte')}
    Check ([IO.File]::ReadAllText((Join-Path $copy 'PersistenceProfileProtection.ps1'),$bytewise).Replace($keyName,$gameKey)-ceq[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\PersistenceProfileProtection.ps1'),$bytewise)) ($Name+': the checks of the settings differ from the repository''s in the key''s name alone')

    foreach($folder in 'game\Kingmaker_Data\Managed\UnityModManager','game\Mods\OtherMod','profile\Saved Games','profile\Unity','package\KingmakerMountedCombat'){[void][IO.Directory]::CreateDirectory((Join-Path $lab $folder))}
    $put={param($Leaf,$Text) [IO.File]::WriteAllText((Join-Path $lab $Leaf),$Text);[IO.File]::SetLastWriteTimeUtc((Join-Path $lab $Leaf),[DateTime]::new(2026,12,30,9,0,0,[DateTimeKind]::Utc))}
    & $put 'game\Kingmaker_Data\Managed\UnityModManager\Params.xml' '<?xml version="1.0" encoding="utf-8"?><Param><LastUpdateCheck>2026-12-30T10:00:00+00:00</LastUpdateCheck><ModParams><Mod Id="OtherMod" Enabled="true" /></ModParams></Param>'
    & $put 'game\Mods\OtherMod\Info.json' '{"Id":"OtherMod"}';& $put 'game\Mods\OtherMod\OtherMod.dll' 'another mod'
    & $put 'profile\Saved Games\Manual_1.zks' 'a save';& $put 'profile\Saved Games\Auto_1.zks' 'another save';& $put 'profile\Unity\kept.txt' 'kept'
    & $put 'package\KingmakerMountedCombat\Info.json' '{"Id":"KingmakerMountedCombat"}';& $put 'package\KingmakerMountedCombat\KingmakerMountedCombat.dll' 'the mod of the run'
    Compress-Archive -Path (Join-Path $lab 'package\KingmakerMountedCombat') -DestinationPath (Join-Path $lab 'package.zip')
    [IO.File]::WriteAllText((Join-Path $lab 'environment-intake.json'),(@{requestedLayout=[ordered]@{kingmakerInstallDir=(Join-Path $lab 'game');kingmakerModsRoot=(Join-Path $lab 'game\Mods');kingmakerSaveRoot=(Join-Path $lab 'profile\Saved Games')}}|ConvertTo-Json))
    Set-Pref 'Screenmanager Resolution Width_h182942802' 1920 DWord;Set-Pref $height 1200 DWord;Set-Pref $useNative 1 DWord;Set-Pref 'Screenmanager Fullscreen mode_h3630240806' 1 DWord
    Set-Pref $resolution ([Convert]::FromBase64String('MAA=')) Binary;Set-Pref $session ([Convert]::FromBase64String('MQA=')) Binary
    $intake=Read-Lab

    $script=Join-Path $root ($Name+'-run.ps1');[IO.File]::WriteAllText($script,$interrupted)
    $run=Invoke-Child ("& '"+$script+"' -Repo '"+$repo+"' -RunId '"+$id+"' -Package '"+(Join-Path $lab 'package.zip')+"'")
    if($run.code-ne0-or$run.text-notmatch'RESULT (\{.*\})'){throw ('The interrupted run could not be prepared: '+$run.text)}
    $told=$Matches[1]|ConvertFrom-Json
    Check ($told.said-like'*only the screen settings, as after a remote desktop session*'-and$told.said-like'*Resolution Use Native*'-and$told.same) ($Name+': the run''s own settlement is refused, names the screen settings and writes nothing')
    $lockFile=Get-Content -Raw -LiteralPath $lockPath|ConvertFrom-Json
    Check ($lockFile.runId-ceq$id-and$lockFile.token-ceq$told.token-and$null-eq(Get-Process -Id $lockFile.ownerProcessId -ErrorAction SilentlyContinue)) ($Name+': its lock stays behind, and the process that held it has ended')
    Check ((Test-Path -LiteralPath (Join-Path $lab 'game\Mods\KingmakerMountedCombat'))) ($Name+': the run''s own Mods are still in place')
    $transaction="& '"+(Join-Path $copy 'Recover-KingmakerRuntimeTransaction.ps1')+"' -Confirm:`$false"
    # Once is enough for these two: the second lab is made in the same way.
    if($Name-ceq'a'){
        $left=Read-Lab
        $early=Invoke-Child ((Get-Recovery (Hash $snapshotPath) (Hash $paramsPath) ('0'*64) $told.receipt)+' -WhatIf')
        Check ($early.code-eq3-and$early.text-like'*profile-recovery lock*'-and(Same $left (Read-Lab))) 'a: before the transaction is recovered the settings are refused'
        $preview=Invoke-Child ($transaction+' -WhatIf')
        Check ($preview.code-eq0-and$preview.text-like'*Recovery WhatIf purity PASS*'-and(Same $left (Read-Lab))) 'a: the preview of the transaction''s recovery changes nothing'
    }
    $done=Invoke-Child $transaction
    Check ($done.code-eq0-and$done.text-like('*PASS recovered transaction '+$id+'*')) ($Name+': the transaction is recovered by its own script')
    $owned='^(game\\Mods|profile\\Saved Games)'
    $record=Get-Content -Raw -LiteralPath $recordPath|ConvertFrom-Json
    Check ((Same ($intake-match$owned) ((Read-Lab)-match$owned))-and$record.phase-ceq'restored'-and$record.restoredModsDigest-ceq$record.modsDigestBefore-and$record.restoredSaveInventoryDigest-ceq$record.saveInventoryDigestBefore-and-not(Test-Path -LiteralPath $lockPath)) ($Name+': Mods and saves are the ones from before the run, the records say so with their own sums, and the run''s lock is gone')
    [pscustomobject]@{intake=$intake;token=$told.token;receipt=$told.receipt}
}
function Get-Recovery([string]$Snapshot,[string]$Params,[string]$Prefs,[string]$Receipt){
    "& '"+(Join-Path $copy 'Recover-KmcPersistenceProfile.ps1')+"' -RunId '"+$id+"' -SnapshotSha256 "+$Snapshot+' -CurrentParamsSha256 '+$Params+' -CurrentPrefsSha256 '+$Prefs+' -CavalierDisplayReceiptSha256 '+$Receipt+' -AfterTransactionRecovery -Confirm:$false'
}
# The sum of the settings as the recovery script takes it, read through the copy.
function Read-PrefsHash {
    $said=Invoke-Child (". '"+(Join-Path $copy 'RuntimeHarness.Common.ps1')+"';. '"+(Join-Path $copy 'PersistenceProfileProtection.ps1')+"';'SUM '+(Get-KmcTextSha256 (Get-KmcPersistencePlayerPrefs))")
    if($said.text-notmatch'SUM ([0-9a-f]{64})'){throw ('No sum of the settings: '+$said.text)};$Matches[1]
}
# The line of the review in the copy: one run, one value, its kind before and after.
function Set-Review([string]$Run,[int]$To){
    $line="    if(`$RunId-ceq'"+$Run+"'-and`$Before.name-ceq'"+$useNative+"'-and`$After.name-ceq`$Before.name-and`$Before.kind-ceq'DWord'-and`$After.kind-ceq'DWord'-and[long]`$Before.value-eq1-and[long]`$After.value-eq"+$To+'){return $true}'
    [IO.File]::WriteAllText($guardPath,(Add-Line $guard '    if($RunId-cnotin@(''cavalier-create-a7dcbad7-live-1''' $line),$bytewise)
}
function Check-Refused([string]$Command,[string]$Words,[string]$Name){
    $before=Read-Lab;$said=Invoke-Child $Command
    Check ($said.code-eq3-and$said.text-like('REFUSED *'+$Words+'*')-and(Same $before (Read-Lab))) ($Name+' refused, nothing written ('+$Words+')')
    $said.text
}
function Check-Recovered([string]$Command,$Before,$Run,[string]$Name){
    $said=Invoke-Child $Command
    Check ($said.code-eq0-and$said.text-like'*PROFILE RECOVERY PASS*') ($Name+': the reviewed recovery passes')
    $after=Read-Lab;$settings='^(game\\Kingmaker_Data\\Managed\\UnityModManager\\Params\.xml\||Screenmanager |ScreenResolution|unity\.)'
    Check ((Same ($Run.intake-match$settings) ($after-match$settings))-and@($after-match$settings).Count-eq7) ($Name+': Params.xml returns with its bytes and its time, and every setting with its value and kind')
    Check (($after-ccontains($useNative+'|DWord|1'))-and($after-ccontains($height+'|DWord|1200'))-and($after-ccontains($resolution+'|Binary|MAA='))-and($after-ccontains($session+'|Binary|MQA='))) ($Name+': Use Native is 1 again, a DWord, beside the height, the resolution and the session counter')
    $apart=@(Compare-Object @($Before-notmatch$settings) @($after-notmatch$settings)|ForEach-Object{$_.SideIndicator+($_.InputObject-split'\|')[0]}|Where-Object{$_-cne'<=runtime-state\active-transaction.lock'})
    Check ($apart.Count-eq1-and$apart[0]-ceq('=>runtime-evidence\'+$id+'\profile-recovery.json')) ($Name+': beside the settings it wrote its own receipt and nothing else')
    $receipt=Get-Content -Raw -LiteralPath $receiptPath|ConvertFrom-Json;$snapshot=Get-Content -Raw -Encoding UTF8 -LiteralPath $snapshotPath|ConvertFrom-Json
    Check ($receipt.runId-ceq$id-and$receipt.status-ceq'PASS'-and$receipt.mode-ceq'after-transaction-recovery'-and$receipt.snapshotSha256-ceq$snapshotAtReview-and$receipt.paramsSha256-ceq(Hash $paramsPath)-and$receipt.paramsSha256-ceq$snapshot.paramsSha256-and
        $receipt.prefsSha256-ceq(Get-TextHash $snapshot.playerPrefsJson)-and$receipt.nativeScenarioStatus-ceq'FAIL'-and$receipt.lockReleased-and@($receipt.acceptedNativeCacheChanges).Count-eq0) ($Name+': the receipt is the script''s own and fits this run, its snapshot and the settings now there; the run itself stays failed')
    Check (-not(Test-Path -LiteralPath $lockPath)) ($Name+': no lock is left')
}
function Use-Lab([string]$Name,[string]$RunId,[scriptblock]$Body){
    $lab=Join-Path $root $Name;$keyName='Software\KmcScreenRecoveryTest-'+$guid+'-'+$Name;$id=$RunId
    $copy=Join-Path $lab 'worktrees\repo\scripts\runtime';$lockPath=Join-Path $lab 'runtime-state\active-transaction.lock';$recordPath=Join-Path $lab ('runtime-state\run-transactions\'+$id+'.json')
    $snapshotPath=Join-Path $lab ('runtime-backups\profile-'+$id+'\snapshot.json');$paramsPath=Join-Path $lab 'game\Kingmaker_Data\Managed\UnityModManager\Params.xml';$receiptPath=Join-Path $lab ('runtime-evidence\'+$id+'\profile-recovery.json')
    $guardPath=Join-Path $copy 'PersistenceProfileProtection.ps1';$entryPath=Join-Path $copy 'Recover-KmcPersistenceProfile.ps1'
    try{
        $run=New-InterruptedRun $Name
        $guard=[IO.File]::ReadAllText($guardPath,$bytewise);$entry=[IO.File]::ReadAllText($entryPath,$bytewise)
        # The review: these sums are taken here, once, and can not be set again. Every later call is given them.
        New-Variable snapshotAtReview (Hash $snapshotPath) -Option Constant;New-Variable paramsAtReview (Hash $paramsPath) -Option Constant;New-Variable prefsAtReview (Read-PrefsHash) -Option Constant
        New-Variable reviewed (Get-Recovery $snapshotAtReview $paramsAtReview $prefsAtReview $run.receipt) -Option Constant
        & $Body
    }finally{[Microsoft.Win32.Registry]::CurrentUser.DeleteSubKey($keyName,$false)}
}
$later={param($To) [IO.File]::WriteAllText($paramsPath,[IO.File]::ReadAllText($paramsPath).Replace('2026-12-31T08:00:00',$To))}

[void][IO.Directory]::CreateDirectory($root)
# First lab: from the review to the receipt, each refusal on the way before the lock is taken.
Use-Lab 'a' 'cav02-foundation-horse-01' {
    $text=Check-Refused $reviewed 'only the screen settings' 'a: a recovery without a review is'
    Check ($text-like'*Resolution Use Native*'-and$text-notlike'*lock*'-and-not(Test-Path -LiteralPath $lockPath)) 'a: it names Use Native, speaks of no lock and takes none'
    Set-Review 'cav02-foundation-horse-02' 0;[void](Check-Refused $reviewed 'only the screen settings' 'a: a review of another run is')
    Set-Review $id 2;[void](Check-Refused $reviewed 'only the screen settings' 'a: a review of another value is')
    Set-Review $id 0
    [void](Check-Refused (Get-Recovery ('0'*64) $paramsAtReview $prefsAtReview $run.receipt) 'snapshot pin differs' 'a: another snapshot is')
    # The inventories are judged, not taken on trust: one changed file in either, or one missing proof in the record, and nothing goes on.
    $kept=Keep (Join-Path $lab 'game\Mods\OtherMod\new.txt');[IO.File]::WriteAllText($kept.path,'new');[void](Check-Refused $reviewed 'Current Mods or saves differ' 'a: a file added to the Mods is');Return-Kept $kept
    $kept=Keep (Join-Path $lab 'profile\Saved Games\Manual_1.zks');[IO.File]::WriteAllText($kept.path,'a later save');[void](Check-Refused $reviewed 'Current Mods or saves differ' 'a: a save written later is');Return-Kept $kept
    $kept=Keep $recordPath;$record=Get-Content -Raw -LiteralPath $recordPath|ConvertFrom-Json;$record.saveProtectionPassed=$false;[IO.File]::WriteAllText($recordPath,($record|ConvertTo-Json -Depth 30));[void](Check-Refused $reviewed 'no completed transaction recovery' 'a: a record without its proof of the saves is');Return-Kept $kept
    $before=Read-Lab;$said=Invoke-Child ($reviewed+' -WhatIf')
    Check ($said.code-eq0-and$said.text-like'*PROFILE RECOVERY WHATIF PASS*'-and(Same $before (Read-Lab))-and-not(Test-Path -LiteralPath $lockPath)) 'a: the preview passes every check with the real inventories, writes nothing and takes no lock'
    # Changed after the review, in a way that the recovery would otherwise admit: the same values reviewed afresh pass the preview.
    $kept=Keep $paramsPath;& $later '2026-12-31T09:00:00'
    [void](Check-Refused $reviewed 'differ from the exact reviewed recovery pins' 'a: a Params.xml changed after the review is')
    $said=Invoke-Child ((Get-Recovery $snapshotAtReview (Hash $paramsPath) $prefsAtReview $run.receipt)+' -WhatIf');Check ($said.code-eq0-and$said.text-like'*WHATIF PASS*') 'a: only the kept sum refuses it, the change itself is an ordinary one'
    Return-Kept $kept
    Set-Pref $session ([Convert]::FromBase64String('MwA=')) Binary
    [void](Check-Refused $reviewed 'differ from the exact reviewed recovery pins' 'a: a setting changed after the review is')
    $said=Invoke-Child ((Get-Recovery $snapshotAtReview $paramsAtReview (Read-PrefsHash) $run.receipt)+' -WhatIf');Check ($said.code-eq0-and$said.text-like'*WHATIF PASS*') 'a: only the kept sum refuses that one too'
    Set-Pref $session ([Convert]::FromBase64String('MgA=')) Binary
    Check (Same $before (Read-Lab)) 'a: the recovery begins with exactly what the interruption left'
    Check-Recovered $reviewed $before $run 'a'
    [void](Check-Refused $reviewed 'already has a receipt' 'a: a second recovery is')
    [void](Check-Refused ($reviewed+' -WhatIf') 'already has a receipt' 'a: its preview is')
}
# Second lab: the same checks once more under the recovery's lock. Each change comes after the first round of checks has passed and the lock is taken.
Use-Lab 'b' 'cav02-foundation-horse-02' {
    Set-Review $id 0;$moment=Join-Path $root 'b-moment.txt';$change=Join-Path $root 'b-change.ps1'
    [IO.File]::WriteAllText($entryPath,(Add-Line $entry '        # Every admission check again, now under the held lock.' ("        & '"+$change+"'")),$bytewise)
    $before=Read-Lab
    foreach($case in @(
        @('a save written at that moment',(Join-Path $lab 'profile\Saved Games\Quick_1.zks'),'[IO.File]::WriteAllText($path,''a new save'')','changed before profile restoration'),
        @('a record that loses its proof at that moment',$recordPath,'[IO.File]::WriteAllText($path,[IO.File]::ReadAllText($path).Replace(''"saveProtectionPassed":  true'',''"saveProtectionPassed":  false''))','no completed transaction recovery'),
        @('a Params.xml changed at that moment',$paramsPath,'[IO.File]::WriteAllText($path,[IO.File]::ReadAllText($path).Replace(''2026-12-31T08:00:00'',''2026-12-31T09:00:00''))','changed after the restoration review'))){
        $kept=Keep $case[1];$number=[IO.File]::Exists($lockPath)
        [IO.File]::WriteAllText($change,"`$path='"+$case[1]+"';"+$case[2]+";`$sum=(Get-FileHash -LiteralPath `$path).Hash;[IO.File]::WriteAllText('"+$moment+"',[string][IO.File]::Exists('"+$lockPath+"')+' '+`$sum)")
        $said=Invoke-Child $reviewed;$seen=[IO.File]::ReadAllText($moment);[IO.File]::Delete($moment)
        Check ($said.code-eq3-and$said.text-like('REFUSED *'+$case[3]+'*')-and$seen-ceq('True '+(Hash $case[1]).ToUpperInvariant())-and(-not$kept.there-or(Hash $case[1])-cne[BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($kept.bytes)).Replace('-','').ToLowerInvariant())) ('b: under the lock '+$case[0]+' is refused and left as it came ('+$case[3]+')')
        Return-Kept $kept
        $held=Get-Content -Raw -LiteralPath $lockPath|ConvertFrom-Json
        Check ((Same $before @(Read-Lab|Where-Object{$_-notlike'runtime-state\active-transaction.lock|*'}))-and$held.purpose-ceq'profile-recovery'-and$held.runId-ceq$id-and-not(Test-Path -LiteralPath $receiptPath)) ('b: no setting was written and no receipt; the recovery''s lock stays for the next attempt'+$(if($number){', which took it over'}))
    }
    [IO.File]::WriteAllText($entryPath,$entry,$bytewise);$left=Read-Lab
    $said=Invoke-Child ($reviewed+' -WhatIf')
    Check ($said.code-eq0-and$said.text-like'*PROFILE RECOVERY WHATIF PASS*'-and(Same $left (Read-Lab))) 'b: the script as it is, beside the lock left behind: its preview passes and changes nothing'
    Check-Recovered $reviewed $left $run 'b'
}
# The copies of the scripts are not needed any more; the two small labs with their records stay under TEMP for inspection.
foreach($name in 'a','b'){[IO.Directory]::GetFiles((Join-Path $root ($name+'\worktrees')),'*','AllDirectories')|ForEach-Object{[IO.File]::SetAttributes($_,'Normal')};[IO.Directory]::Delete((Join-Path $root ($name+'\worktrees')),$true)}
Write-Host ("REVIEWED SCREEN RECOVERY PASS=$script:checks FAIL=0; the recovery scripts themselves in a temporary lab, no game and no remote desktop session")
