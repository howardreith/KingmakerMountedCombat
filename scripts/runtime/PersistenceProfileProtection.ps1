Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'CavalierDisplay.ps1')

# Read-only protection for native caches/settings outside the already guarded
# Saves/Mods trees. Never restores stale data over a possibly newer human profile.
function Open-KmcPersistencePreferenceKey([bool]$Writable) {
    return [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Software\Owlcat Games\Pathfinder Kingmaker',$Writable)
}

function Get-KmcPersistencePlayerPrefs {
    $key=Open-KmcPersistencePreferenceKey $false
    try {
        if($null-eq$key){return 'null'}
        $items=@(foreach($name in @($key.GetValueNames()|Sort-Object)){
            $value=$key.GetValue($name,$null,[Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
            if($value-is[byte[]]){$value=[Convert]::ToBase64String($value)}
            [ordered]@{name=$name;kind=[string]$key.GetValueKind($name);value=$value}
        })
        return ConvertTo-Json -InputObject $items -Depth 8 -Compress
    } finally {if($null-ne$key){$key.Dispose()}}
}

function Get-KmcPersistenceProfileDigest {
    param($Inventory)
    # Current profiles may contain culturally equivalent, ordinally distinct
    # filenames. Content identity must not depend on their enumeration order.
    [string[]]$rows=@($Inventory.entries|ForEach-Object {
        '{0}|{1}|{2}|{3}' -f $_.kind,$_.path,$_.length,$_.sha256
    })
    [Array]::Sort($rows,[StringComparer]::Ordinal)
    return Get-KmcTextSha256 ($rows -join "`n")
}

function New-KmcPersistenceProfileSnapshot {
    param($Lock,[string]$SaveRoot,[string]$GameRoot,[string]$BackupRoot)
    [void](Assert-KmcRuntimeLockOwner $Lock);Assert-KmcNoGameProcesses
    $profile=[IO.Path]::GetFullPath((Split-Path $SaveRoot)).TrimEnd('\')
    $params=Join-Path $GameRoot 'Kingmaker_Data/Managed/UnityModManager/Params.xml'
    Assert-KmcNotReparsePoint $params 'UMM parameters';Assert-KmcNotHardLink $params 'UMM parameters'
    # The ordinary game log is expected output, retained separately as evidence.
    # Human saves have their own exact suite inventory and Working transaction.
    $before=Get-KmcQualificationTreeInventory -Root $profile -Scope save-root -ExcludeRelativeRoots @('Saved Games','output_log.txt')
    $prefs=Get-KmcPersistencePlayerPrefs
    $paramsHash=Get-KmcSha256 $params
    $target=Assert-KmcChildPath (Join-Path $BackupRoot ('profile-'+$Lock.RunId)) $BackupRoot 'persistence profile backup'
    if(Test-Path -LiteralPath $target){throw 'Persistence profile backup already exists.'}
    [void][IO.Directory]::CreateDirectory($target)
    $copy=Join-Path $target 'profile'
    [void][IO.Directory]::CreateDirectory($copy)
    foreach($entry in @($before.entries|Where-Object kind -ceq 'directory'|Sort-Object path)){
        $dest=Assert-KmcChildPath (Join-Path $copy $entry.path) $copy 'profile backup directory'
        [void][IO.Directory]::CreateDirectory($dest)
    }
    foreach($entry in @($before.entries|Where-Object kind -ceq 'file')){
        $source=Assert-KmcChildPath (Join-Path $profile $entry.path) $profile 'profile source file'
        $dest=Assert-KmcChildPath (Join-Path $copy $entry.path) $copy 'profile backup file'
        [IO.File]::Copy($source,$dest,$false)
        [IO.File]::SetLastWriteTimeUtc($dest,[DateTime]::new([long]$entry.lastWriteTimeUtcTicks,[DateTimeKind]::Utc))
    }
    [IO.File]::Copy($params,(Join-Path $target 'Params.xml'),$false)
    $cloned=Get-KmcQualificationTreeInventory -Root $copy -Scope save-root
    if((Get-KmcPersistenceProfileDigest $cloned)-cne(Get-KmcPersistenceProfileDigest $before)){throw 'Profile backup bytes differ from intake.'}
    $record=[pscustomobject][ordered]@{
        runId=[string]$Lock.RunId;token=[string]$Lock.Token;profile=$profile
        inventory=$before;profileDigest=Get-KmcPersistenceProfileDigest $before;paramsPath=$params;paramsSha256=$paramsHash;playerPrefsJson=$prefs
    }
    Write-KmcJsonCreateNewDurable -Path (Join-Path $target 'snapshot.json') -Value $record
    [void](Assert-KmcPersistenceProfileUnchanged $record)
    return $record
}

# The installed game keeps its own achievement cache directly in the profile
# root. Bounded read-only characterisation, retained in lab analysis-cache/
# chunk5-persistence/achievement-cache-contract64.txt: 58 leaves, 57 at exactly
# 12288 bytes and one pre-existing empty leaf written 2026-09-08, suffixes of
# 0 to 11 characters containing no dot and no separator, and only two unrelated
# files in that root. The settled native size is therefore 12288.
#
# A name alone cannot exclude a deliberately crafted lookalike, so the name rule
# never admits anything by itself. Admission is a BEFORE/AFTER transition: an
# existing leaf may have its bytes rewritten but must keep its exact prior
# length, a new leaf must arrive at the settled native size, and nothing may
# shrink, grow or disappear. A pre-existing empty leaf is not permission to
# truncate a populated one. Accepted churn is returned so the caller records it
# as an expected external change rather than claiming the profile is untouched.
$script:KmcNativeAchievementCacheSettledSize = 12288
# Final 7E B1 c4 (20261025-c7e-final-B1-c4, owner decision of October 25): the game also leaves NEW zero-length
# leaves of the same native family and never populates them. Evidence of native origin: the owner's own profile
# already held zero-length achievements.dat* leaves written by the owner's own play on 2026-09-08, 2026-10-09 and
# 2026-10-11, among about 100 leaves of the family; c4's leaf (achievements.dat#3 + five U+FFFD + O, 0 bytes, written
# 2026-10-25 11:18:14 local) is one more. This is not a profile delta or cache whitelist: it admits only a leaf of
# exactly this name family (the same name rule as above), absent from the intake snapshot, of length exactly 0 with
# the empty-content SHA-256, with a write time later than the newest leaf recorded in the intake snapshot (a lower bound:
# snapshots carry no capture time) and untouched for the whole native settlement window (60 s) before admission, at
# most one such leaf per comparison (c4 had one). It is left in place, never restored, quarantined or whitelisted for
# content, and recorded as 'created-empty'. Every other name, every other new size, and every change to an existing
# leaf (rewrite at another length, truncation, growth, deletion) still refuses. Callers choose the policy:
#   Refuse (default) - the historical rule; Admit - the rule above; Defer - a young zero-length leaf is neither
#   admitted nor refused (Restore-KmcPersistenceStartupSettings only; the runner's Wait-KmcPersistenceProfileUnchanged
#   or the recovery tool's own pre-check is the authority that admits or refuses it).
$script:KmcNativeEmptyCacheSettleSeconds = 60
$script:KmcEmptySha256 = 'e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855'

function Test-KmcNativeAchievementCacheName {
    param($Entry)
    return $Entry.kind-ceq'file'-and$Entry.path-cmatch'^achievements\.dat[^/\\.]{0,11}$'
}

# Unity's own analytics spool. The engine writes a new timestamped batch
# directory of small event files when the game exits, and deletes a batch once
# it has been dispatched, so a clean run that touched nothing of ours can leave
# the profile with entries it did not have, or without entries it did. Restoring
# the earlier bytes over either is explicitly not allowed: the spool is the
# engine's own and its newer state is not ours to revert.
#
# Like the achievement cache above, the name rule never admits anything by
# itself. It is only ever applied to entries present on exactly ONE side of a
# comparison, which is what creation and dispatch look like. An analytics entry
# present on BOTH sides stays in the identity digest, so rewriting one in place
# is still a real profile change and still fails, as is anything outside the
# exact batch path shape. Admitted differences are returned so the caller records
# their exact paths, lengths and hashes as expected external changes rather than
# claiming the profile was untouched.
function Test-KmcNativeAnalyticsArchivedEventName {
    param($Entry)
    $batch='^Unity/[0-9a-f-]{36}/Analytics/ArchivedEvents/[0-9]{1,20}\.[0-9a-f]{1,16}$'
    if($Entry.kind-ceq'directory'){return $Entry.path-cmatch$batch-and[long]$Entry.length-eq0}
    return $Entry.kind-ceq'file'-and$Entry.path-cmatch($batch.TrimEnd('$')+'/[a-z]$')
}

function Get-KmcPersistenceProfileAnalyticsDelta {
    param($Before,$After)
    $prior=@{};foreach($entry in $Before.entries){$prior[[string]$entry.path]=$entry}
    $current=@{};foreach($entry in $After.entries){$current[[string]$entry.path]=$entry}
    $changes=@()
    # Same before/after shape as the achievement-cache delta, so the run's
    # profile-change receipt records every admitted entry with exact hashes.
    foreach($entry in $After.entries){
        if(-not(Test-KmcNativeAnalyticsArchivedEventName $entry)){continue}
        if($prior.ContainsKey([string]$entry.path)){continue}
        $changes+=[pscustomobject]@{path=[string]$entry.path;change='created';kind=[string]$entry.kind
            length=[long]$entry.length;beforeSha256=$null;afterSha256=[string]$entry.sha256}
    }
    foreach($entry in $Before.entries){
        if(-not(Test-KmcNativeAnalyticsArchivedEventName $entry)){continue}
        if($current.ContainsKey([string]$entry.path)){continue}
        $changes+=[pscustomobject]@{path=[string]$entry.path;change='dispatched';kind=[string]$entry.kind
            length=[long]$entry.length;beforeSha256=[string]$entry.sha256;afterSha256=$null}
    }
    return $changes
}

function Get-KmcPersistenceProfileIdentityDigest {
    param($Inventory,$Baseline)
    # With a baseline, analytics entries absent from it are left out, because
    # the engine both writes and dispatches spool batches on its own. Compare
    # two inventories by passing each as the other's baseline: then a batch that
    # exists on only one side drops out of both digests, while an analytics
    # entry present on both sides still counts and a rewrite of one still shows.
    $added=@{}
    if($null-ne$Baseline){
        $prior=@{};foreach($entry in $Baseline.entries){$prior[[string]$entry.path]=$true}
        foreach($entry in $Inventory.entries){
            if((Test-KmcNativeAnalyticsArchivedEventName $entry)-and-not$prior.ContainsKey([string]$entry.path)){
                $added[[string]$entry.path]=$true
            }
        }
    }
    return Get-KmcPersistenceProfileDigest ([pscustomobject]@{
        entries=@($Inventory.entries|Where-Object{
            -not(Test-KmcNativeAchievementCacheName $_)-and-not$added.ContainsKey([string]$_.path)})})
}

function Get-KmcPersistenceProfileCacheDelta {
    param($Before,$After,[ValidateSet('Refuse','Admit','Defer')][string]$EmptyNewLeaf='Refuse',[long]$NowUtcTicks=0)
    $priorByPath=@{};foreach($entry in $Before.entries){if(Test-KmcNativeAchievementCacheName $entry){$priorByPath[$entry.path]=$entry}}
    $currentByPath=@{};foreach($entry in $After.entries){if(Test-KmcNativeAchievementCacheName $entry){$currentByPath[$entry.path]=$entry}}
    $changes=@()
    foreach($path in @($priorByPath.Keys)){
        if(-not$currentByPath.ContainsKey($path)){
            throw ('A native achievement cache leaf disappeared during the owned persistence process: '+$path)
        }
        $prior=$priorByPath[$path];$current=$currentByPath[$path]
        if([long]$current.length-ne[long]$prior.length){
            throw ('A native achievement cache leaf changed length during the owned persistence process: '+
                $path+' '+$prior.length+' to '+$current.length)
        }
        if($current.sha256-cne$prior.sha256){
            $changes+=[pscustomobject]@{path=$path;change='rewritten';length=[long]$current.length
                beforeSha256=[string]$prior.sha256;afterSha256=[string]$current.sha256}
        }
    }
    $unsettled=@();$admittedEmpty=0
    foreach($path in @($currentByPath.Keys)){
        if($priorByPath.ContainsKey($path)){continue}
        $current=$currentByPath[$path]
        if([long]$current.length-ne[long]$script:KmcNativeAchievementCacheSettledSize){
            if([long]$current.length-eq0){
                if($EmptyNewLeaf-ceq'Admit'){
                    $empty=Get-KmcNativeEmptyCacheAdmission $Before $current $NowUtcTicks
                    if($null-ne$empty-and$admittedEmpty-lt1){$admittedEmpty++;$changes+=$empty;continue}
                }elseif($EmptyNewLeaf-ceq'Defer'){continue}
                $unsettled+=$path;continue
            }
            throw ('A new profile leaf used the achievement cache name without its settled native size: '+
                $path+' '+$current.length)
        }
        $changes+=[pscustomobject]@{path=$path;change='created';length=[long]$current.length
            beforeSha256=$null;afterSha256=[string]$current.sha256}
    }
    if($unsettled.Count-gt0){
        $first=[string](@($unsettled|Sort-Object -CaseSensitive)[0])
        $units=[string]::Join(',',@([char[]]$first|ForEach-Object{([int][char]$_).ToString('x4')}))
        $beforeExact=@($Before.entries|Where-Object{[StringComparer]::Ordinal.Equals([string]$_.path,$first)}).Count
        $afterExact=@($After.entries|Where-Object{[StringComparer]::Ordinal.Equals([string]$_.path,$first)}).Count
        throw ('A new profile leaf used the achievement cache name without its settled native size: '+
            $first+'; utf16='+$units+'; beforeExact='+$beforeExact+'; afterExact='+$afterExact+' 0')
    }
    return $changes
}

# The settled-empty admission (see KmcNativeEmptyCacheSettleSeconds): exact empty bytes, written later than the newest leaf of the
# intake snapshot and untouched for the whole settlement window. Returns the receipt row, or $null to keep refusing.
function Get-KmcNativeEmptyCacheAdmission {
    param($Before,$Entry,[long]$NowUtcTicks=0)
    if($NowUtcTicks-le0){$NowUtcTicks=[DateTime]::UtcNow.Ticks}
    if(-not(Test-KmcNativeAchievementCacheName $Entry)-or[long]$Entry.length-ne0-or[string]$Entry.sha256-cne$script:KmcEmptySha256){return $null}
    if($null-eq$Entry.PSObject.Properties['lastWriteTimeUtcTicks']){return $null}
    $written=[long]$Entry.lastWriteTimeUtcTicks
    $intake=[long]0;foreach($prior in @($Before.entries)){
        if($null-ne$prior.PSObject.Properties['lastWriteTimeUtcTicks']-and[long]$prior.lastWriteTimeUtcTicks-gt$intake){$intake=[long]$prior.lastWriteTimeUtcTicks}}
    if($intake-le0-or$written-le$intake-or$written-gt$NowUtcTicks-[long]$script:KmcNativeEmptyCacheSettleSeconds*10000000L){return $null}
    return [pscustomobject]@{path=[string]$Entry.path;change='created-empty';length=[long]0;beforeSha256=$null;afterSha256=[string]$Entry.sha256}
}

function Assert-KmcPersistenceProfileUnchanged {
    param($Snapshot,[ValidateSet('Refuse','Admit','Defer')][string]$EmptyNewLeaf='Refuse')
    Assert-KmcNoGameProcesses
    $after=Get-KmcQualificationTreeInventory -Root $Snapshot.profile -Scope save-root -ExcludeRelativeRoots @('Saved Games','output_log.txt')
    if((Get-KmcPersistenceProfileIdentityDigest $after $Snapshot.inventory)-cne
        (Get-KmcPersistenceProfileIdentityDigest $Snapshot.inventory $after)){
        throw 'Native profile/cache bytes changed during the owned persistence process; exact intake backup retained, no automatic stale overwrite performed.'
    }
    if((Get-KmcSha256 $Snapshot.paramsPath)-cne$Snapshot.paramsSha256){throw 'UMM parameters changed during the owned persistence process.'}
    if((Get-KmcPersistencePlayerPrefs)-cne$Snapshot.playerPrefsJson){throw 'Native PlayerPrefs changed during the owned persistence process.'}
    $analyticsChanges=Get-KmcPersistenceProfileAnalyticsDelta $Snapshot.inventory $after
    $cacheChanges=Get-KmcPersistenceProfileCacheDelta $Snapshot.inventory $after -EmptyNewLeaf $EmptyNewLeaf
    # Admitted native cache churn and appended analytics batches, for the caller
    # to record as expected external changes with their exact hashes. An empty
    # result means the profile really is byte-equal.
    return @($cacheChanges)+@($analyticsChanges)
}

function Wait-KmcPersistenceProfileUnchanged {
    param($Snapshot,[ValidateRange(0,60000)][int]$MaximumWaitMilliseconds=60000,
        [ValidateRange(25,1000)][int]$PollMilliseconds=250)
    $elapsed=[Diagnostics.Stopwatch]::StartNew()
    while($true){
        try{return @(Assert-KmcPersistenceProfileUnchanged $Snapshot)}
        catch{
            # Only a newly created, not-yet-populated native achievement cache
            # receives a short read-only settlement window. Every other profile,
            # settings or process violation fails on its first observation.
            if(-not$_.Exception.Message.StartsWith('A new profile leaf used the achievement cache name without its settled native size:',
                    [StringComparison]::Ordinal)-or
                    -not$_.Exception.Message.EndsWith(' 0',[StringComparison]::Ordinal)){throw}
            # A zero-length leaf that never populated within the window: only the settled-empty admission may take it
            # (exact empty bytes, untouched for the whole settlement window); otherwise the original refusal stands.
            if($elapsed.ElapsedMilliseconds-ge$MaximumWaitMilliseconds){return @(Assert-KmcPersistenceProfileUnchanged $Snapshot -EmptyNewLeaf Admit)}
            Start-Sleep -Milliseconds $PollMilliseconds
        }
    }
}

# One observed owned LoadGameException reset changed this exact boolean.
# Normal runs retain the original three-key startup contract.
function Test-KmcObservedPreparationResetPreference {
    param([string]$RunId,$Before,$After)
    return $RunId-ceq'20260921-chunk5-P03-condition-preparing-save-A'-and
        $Before.name-ceq'EternalKingdom_h3591390253'-and$After.name-ceq$Before.name-and
        $Before.kind-ceq'Binary'-and$After.kind-ceq'Binary'-and
        $Before.value-ceq'RmFsc2UA'-and$After.value-ceq'VHJ1ZQA='
}

# The observed owned display reset of exactly these Cavalier lab runs (owner authorization 2026-12-14: a Cavalier-only admission bound
# to the run, its exact keys, kinds and before/after values, restored to the run's snapshot). Recorded: cavalier-create-a7dcbad7-live-1
# and cavalier-paladin-ac422b9b-live-1 started while the console display was not 1920x1200 (the snapshot recorded 1920x1200) and the game
# wrote these two exact values at startup; cavalier-paladin-closeout-live-2 is the one pre-declared closeout run of the Paladin case.
# Only these runs, names, kinds and exact values; every other run keeps the original contract.
function Test-KmcObservedDisplayResetPreference {
    param([string]$RunId,$Before,$After)
    if($RunId-cnotin@('cavalier-create-a7dcbad7-live-1','cavalier-paladin-ac422b9b-live-1','cavalier-paladin-closeout-live-2')){return $false}
    return Test-KmcExactDisplayPreferenceChange $Before $After
}

function Test-KmcExactDisplayPreferenceChange($Before,$After) {
    if($null-eq$Before-or$null-eq$After-or$After.name-cne$Before.name-or$After.kind-cne$Before.kind){return $false}
    if($Before.name-ceq'Screenmanager Resolution Height_h2627697771'){
        return $Before.kind-ceq'DWord'-and($Before.value-is[int]-or$Before.value-is[long])-and($After.value-is[int]-or$After.value-is[long])-and[long]$Before.value-eq1200-and[long]$After.value-eq1080
    }
    if($Before.name-ceq'ScreenResolution_h2617989511'){
        return $Before.kind-ceq'Binary'-and$Before.value-is[string]-and$After.value-is[string]-and$Before.value-ceq'MAA='-and$After.value-ceq'OAA='
    }
    return $false
}

# Writes each change's original value back with its own registry kind: only the exact observed display reset produces a DWord change
# (Test-KmcObservedDisplayResetPreference); every other change is the Binary value it always was.
function Set-KmcPersistencePreferenceChanges {
    param([Microsoft.Win32.RegistryKey]$Key,$Changes)
    foreach($change in @($Changes)){
        if($null-ne$change.PSObject.Properties['kind']-and[string]$change.kind-ceq'DWord'){$Key.SetValue($change.name,[int]$change.before,[Microsoft.Win32.RegistryValueKind]::DWord)}
        else{$Key.SetValue($change.name,[Convert]::FromBase64String($change.before),[Microsoft.Win32.RegistryValueKind]::Binary)}
    }
}

function Assert-KmcObservedPreparationTimeoutRecord {
    param([string]$RunId)
    if($RunId-cne'20260921-chunk5-P03-condition-preparing-save-A'){return}
    $path=Join-Path (Get-KmcLabRoot) ('runtime-evidence/'+$RunId+'/runtime-game-result.json')
    Assert-KmcRecoveryLeafNoLinks $path 'owned preparation failure evidence'
    if((Get-KmcSha256 $path)-cne'ed6919f6ee3ec26fa2d9eea2db91c2247722ec47fab32948460a65b9fc03157c'){
        throw 'Exact attributed preparation failure evidence differs.'
    }
}

# What a refused settlement found, by name; a value is never printed. A remote desktop session that connects or disconnects during a run makes the game rewrite its
# screen settings and nothing else: the refusal says so. Whether a lock is held is the caller's to know and to say; the same words serve a check without one.
function Get-KmcPreferenceDeltaText($Before,$After) {
    # The three that change at every start go without a name only as the check itself admits them: as Binary values before and after.
    $always=@('KingdomDifficulty_h4200925179','unity.player_session_count_h922449978','unity.player_sessionid_h1351336811')
    $screen=@('Screenmanager Resolution Width_h182942802','Screenmanager Resolution Height_h2627697771','Screenmanager Resolution Use Native_h1405027254',
        'Screenmanager Fullscreen mode_h3630240806','ScreenResolution_h2617989511')
    $other=$false
    $names=@(foreach($old in $Before){
        $new=@($After|Where-Object {$_.name-ceq$old.name})
        if($old.name-cin$always-and$new.Count-eq1-and$old.kind-ceq'Binary'-and$new[0].kind-ceq'Binary'){continue}
        if($new.Count-ne1-or($old|ConvertTo-Json -Depth 8 -Compress)-cne($new[0]|ConvertTo-Json -Depth 8 -Compress)){
            # A value of another kind is no rewritten screen setting.
            if($old.name-cnotin$screen-or$new.Count-ne1-or[string]$new[0].kind-cne[string]$old.kind){$other=$true}
            [string]$old.name
        }
    })
    $text=' Changed: '+($names-join', ')+'.'
    if($names.Count-ne0-and-not$other){
        $text+=' These are only the screen settings, as after a remote desktop session connected or disconnected during the run. This check writes nothing back; that needs a reviewed recovery.'
    }
    return $text
}

function Get-KmcPersistencePreferenceChanges {
    param([string]$BeforeJson,[string]$AfterJson,[string]$ObservedResetRunId,$ConsoleReceipt)
    $before=ConvertFrom-Json -InputObject $BeforeJson
    $after=ConvertFrom-Json -InputObject $AfterJson
    if(@($before).Count-ne@($after).Count){throw 'PlayerPrefs key set changed; automatic restoration refused.'}
    $declaredConsole = $null -ne $ConsoleReceipt -and $ConsoleReceipt.runId -ceq $ObservedResetRunId -and
        $ConsoleReceipt.mode -ceq 'observed-console' -and (Get-KmcCavalierPlannedScenario $ObservedResetRunId)
    $displayChanges = 0
    foreach($old in $before){
        $matches=@($after|Where-Object {$_.name-ceq$old.name})
        if($matches.Count-ne1){throw 'PlayerPrefs key identity is ambiguous.'}
        $new=$matches[0]
        if(($old|ConvertTo-Json -Depth 8 -Compress)-ceq($new|ConvertTo-Json -Depth 8 -Compress)){continue}
        $ownedReset=Test-KmcObservedPreparationResetPreference $ObservedResetRunId $old $new
        if((Test-KmcObservedDisplayResetPreference $ObservedResetRunId $old $new) -or
            ($declaredConsole -and (Test-KmcExactDisplayPreferenceChange $old $new))){
            $displayChanges++
            if($old.kind-ceq'DWord'){[pscustomobject]@{name=[string]$old.name;before=[long]$old.value;after=[long]$new.value;kind='DWord'};continue}
            $ownedReset=$true
        }
        if(($old.name-cnotin@('KingdomDifficulty_h4200925179','unity.player_session_count_h922449978','unity.player_sessionid_h1351336811')-and
            -not$ownedReset)-or$old.kind-cne'Binary'-or$new.kind-cne'Binary'){
            throw ('PlayerPrefs delta is outside the observed native startup changes.'+(Get-KmcPreferenceDeltaText $before $after))
        }
        [void][Convert]::FromBase64String([string]$old.value)
        [void][Convert]::FromBase64String([string]$new.value)
        [pscustomobject]@{name=[string]$old.name;before=[string]$old.value;after=[string]$new.value}
    }
    if ($declaredConsole -and $displayChanges -eq 1) { throw 'Incomplete Cavalier console display rewrite.' }
}

function Assert-KmcNativeUmmStartupDelta {
    param([string]$Before,[string]$After,[switch]$RemovalObserver,[switch]$BaseGameOnly,[switch]$WithObserver,[string[]]$StagedModIds)
    if($BaseGameOnly-and$RemovalObserver){throw 'Base-game and removal-observer settings authorities cannot be combined.'}
    if($WithObserver-and-not$BaseGameOnly){throw 'The co-staged observer authority exists only in the isolated base-game mode.'}
    if($BaseGameOnly){Assert-KmcBaseGameUmmStartupDelta -Before $Before -After $After -WithObserver:$WithObserver -StagedDependencyIds @($StagedModIds|Where-Object{-not[string]::IsNullOrWhiteSpace($_)});return}
    [xml]$original=$Before;[xml]$current=$After
    # Unchanged parameters are the ordinary case now and the safest possible
    # outcome, so they pass on their own. This assertion was written when UMM
    # was still appending the SkipIntro entry on startup; that entry has since
    # become part of the settled installation, present on both sides, and
    # requiring the append made a byte-identical file fail.
    if($current.OuterXml-ceq$original.OuterXml){return}
    if($RemovalObserver){
        # F2 r32: UMM also moves LastUpdateCheck forward and prunes the entry of a mod whose folder was absent from the run's
        # own staged Mods tree (the owner's Params.xml still listed CheatMenu after its folder was removed). Both are the shared
        # native rules of the base-game delta; the prune needs the run's staged Mods ids, otherwise nothing is pruned.
        Step-KmcUmmLastUpdateCheck $original $current
        # UMM records the staged observer in place of an existing KMC entry, or
        # appends it when the owner's settled parameters contain no KMC entry.
        # Both cases must leave every other parsed parameter exactly unchanged.
        $kmcBefore=@($original.SelectNodes("//Mod[@Id='KingmakerMountedCombat']"))
        $observerBefore=@($original.SelectNodes("//Mod[@Id='KmcRemovalObserver']"))
        $kmcAfter=@($current.SelectNodes("//Mod[@Id='KingmakerMountedCombat']"))
        $observerAfter=@($current.SelectNodes("//Mod[@Id='KmcRemovalObserver']"))
        if($kmcBefore.Count-gt1-or$observerBefore.Count-ne0-or$kmcAfter.Count-ne0-or$observerAfter.Count-ne1-or
            [string]$observerAfter[0].GetAttribute('Enabled')-cne'true'){
            throw 'UMM parameter delta is outside the removal-observer replacement.'
        }
        if($kmcBefore.Count-eq1){
            $observerAfter[0].SetAttribute('Id','KingmakerMountedCombat')
        }else{
            $modList=$current.SelectSingleNode('//ModParams')
            if($null-eq$modList){$modList=$current.SelectSingleNode('//ModParamsList')}
            if($null-eq$modList-or$observerAfter[0].ParentNode-ne$modList-or
                $modList.LastChild-ne$observerAfter[0]-or$observerAfter[0].OuterXml-cne
                '<Mod Id="KmcRemovalObserver" Enabled="true"><Hotkey><keyCode>None</keyCode><modifiers>0</modifiers></Hotkey></Mod>'){
                throw 'UMM parameter delta is outside the exact removal-observer append.'
            }
            [void]$modList.RemoveChild($observerAfter[0])
        }
        $pruned=if($null-ne$StagedModIds){Remove-KmcUmmAbsentModEntries $original @(@($StagedModIds)+@('KingmakerMountedCombat')) -FolderNames}else{$original}
        if($current.OuterXml-cne$original.OuterXml-and$current.OuterXml-cne$pruned.OuterXml){throw 'UMM parameters include a change beyond the removal-observer replacement.'}
        return
    }
    # Ordinary UMM startup can advance its update check, with or without the historical SkipIntro append.
    Step-KmcUmmLastUpdateCheck $original $current
    if($current.OuterXml-ceq$original.OuterXml){return}
    # Any remaining difference must be exactly the historical SkipIntro append.
    $old=@($original.SelectNodes("//Mod[@Id='SkipIntro']"))
    $added=@($current.SelectNodes("//Mod[@Id='SkipIntro']"))
    if($old.Count-ne0-or$added.Count-ne1-or$added[0].OuterXml-cne
        '<Mod Id="SkipIntro" Enabled="true"><Hotkey><keyCode>None</keyCode><modifiers>0</modifiers></Hotkey></Mod>'){
        throw 'UMM parameter delta is outside the observed native startup append.'
    }
    [void]$added[0].ParentNode.RemoveChild($added[0])
    if($current.OuterXml-cne$original.OuterXml){throw 'UMM parameters include an unrelated change.'}
}

# The top-level mod folders of the run's own staged Mods tree, read from its staged manifest sidecar (digest-checked against
# the transaction state recorded before launch). The removal-observer startup rule prunes only entries absent from these.
function Get-KmcRunStagedModIds([string]$RunId){
    $lab=Get-KmcLabRoot
    $state=Read-KmcJson (Get-KmcTransactionStatePath (Join-Path $lab 'runtime-state') $RunId)
    if([string]$state.runId-cne$RunId){throw 'Staged Mods record belongs to another run.'}
    # A state without a staged manifest sidecar (older schema) admits no prune at all.
    if($null-eq$state.PSObject.Properties['stagedManifestSidecar']){return $null}
    if([string]$state.stagingMode-cne'live-clone-minus-kmc-plus-observer'){throw 'Staged Mods record is not a removal-observer staging.'}
    $entries=Read-KmcModsStagedManifestSidecar -State $state -StagingRoot (Join-Path $lab 'runtime-staging') -RunId $RunId
    $ids=[string[]]@($entries|Where-Object{$_.kind-ceq'directory'-and-not([string]$_.path).Contains('/')}|ForEach-Object{[string]$_.path})
    # The staged tree must carry the observer itself; an empty or foreign id list would prune every entry.
    if($ids-cnotcontains'KmcRemovalObserver'){throw 'Staged Mods record lacks the removal observer.'}
    return ,$ids
}
# Sprint 1 UPG-01: the retained dependency ids a base-game transaction declared (durable state, never a caller's claim).
function Get-KmcRunRetainedDependencyIds([string]$RunId){
    $lab=Get-KmcLabRoot
    $state=Read-KmcJson (Get-KmcTransactionStatePath (Join-Path $lab 'runtime-state') $RunId)
    if([string]$state.runId-cne$RunId){throw 'Staged Mods record belongs to another run.'}
    if($null-eq$state.PSObject.Properties['retainedDependencies']){return ,[string[]]@()}
    if([int]$state.schemaVersion-ne4-or[string]$state.stagingMode-cnotin@('base-game-only-kmc','base-game-only-kmc-observer')){throw 'Retained dependencies belong only to a base-game staging record.'}
    return ,[string[]]@($state.retainedDependencies|ForEach-Object{[string]$_.id})
}
# b210 c3: a native crash left the transaction prepared/staged, so profile recovery (which needs an otherwise-restored
# transaction under the stale lock) could not run first, and after transaction recovery the lock is closed. The completed
# transaction is the receipt: the run's combined, Mods and save transaction states all restored under the snapshot's own
# token with every restoration proof true and no error, no runtime lock held and no prior profile-recovery receipt.
# -ProfileRecoveryLock: the only admitted lock is this run's own 'profile-recovery' lock (a stale one left by an interrupted
# recovery, which the tool adopts, or the one it now holds, so every check is repeated under the lock).
function Get-KmcProfileRecoveryLockPayload([string]$LockPath){
    Assert-KmcRecoveryLeafNoLinks $LockPath 'profile-recovery lock'
    $stream=New-Object IO.FileStream($LockPath,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite)
    try{$reader=New-Object IO.StreamReader($stream,[Text.UTF8Encoding]::new($false));$text=$reader.ReadToEnd()}finally{$stream.Dispose()}
    $payload=$text|ConvertFrom-Json
    Assert-KmcExactProperties $payload @('schemaVersion','runId','token','ownerProcessId','createdAtUtc','purpose') 'profile-recovery lock'
    return $payload
}

function Assert-KmcCompletedTransactionRecovery {
    param([Parameter(Mandatory=$true)][string]$StateRoot,[Parameter(Mandatory=$true)][string]$EvidenceRoot,
        [Parameter(Mandatory=$true)][string]$RunId,[Parameter(Mandatory=$true)]$Snapshot,[switch]$ProfileRecoveryLock,$HeldLock)
    if($RunId-cnotmatch'^[A-Za-z0-9._-]{1,120}$'-or[string]$Snapshot.runId-cne$RunId-or[string]$Snapshot.token-cnotmatch'^[0-9a-f]{64}$'){
        throw 'Post-transaction profile recovery has no exact run snapshot.'
    }
    $lockPath=Join-Path ([IO.Path]::GetFullPath($StateRoot)) 'active-transaction.lock'
    if($null-ne$HeldLock){
        # The held lock is read through its own exclusive handle (a second open would be a sharing violation).
        if($ProfileRecoveryLock){throw 'A held lock and a stale lock cannot both be admitted.'}
        $payload=Assert-KmcRuntimeLockOwner $HeldLock
        if([IO.Path]::GetFullPath([string]$HeldLock.Path)-cne[IO.Path]::GetFullPath($lockPath)-or$null-eq$payload.PSObject.Properties['purpose']-or
            [string]$payload.runId-cne$RunId-or[string]$payload.purpose-cne'profile-recovery'){throw 'The held runtime lock is not this run''s profile-recovery lock.'}
    }
    elseif($ProfileRecoveryLock){
        if(-not(Test-Path -LiteralPath $lockPath -PathType Leaf)){throw 'Post-transaction profile recovery lost its profile-recovery lock.'}
        $payload=Get-KmcProfileRecoveryLockPayload $lockPath
        if([string]$payload.runId-cne$RunId-or[string]$payload.purpose-cne'profile-recovery'){throw 'The runtime lock is not this run''s profile-recovery lock.'}
    }
    elseif(Test-Path -LiteralPath $lockPath){throw 'Post-transaction profile recovery requires that no runtime lock is held.'}
    $combinedPath=Get-KmcRunTransactionStatePath $StateRoot $RunId
    if(-not(Test-Path -LiteralPath $combinedPath -PathType Leaf)){throw 'Post-transaction profile recovery has no combined transaction receipt.'}
    $combined=Read-KmcRunTransactionState -StatePath $combinedPath
    $errors=@();if($null-ne$combined.PSObject.Properties['restorationErrors']){$errors=@($combined.restorationErrors|Where-Object{$null-ne$_})}
    foreach($name in @('modsRestored','saveProtectionPassed','baselineImmutable','workingRestored','saveWriteAllowlistPassed','restoredModsDigest','restoredSaveInventoryDigest','restoredAtUtc')){
        if($null-eq$combined.PSObject.Properties[$name]){throw ('Post-transaction profile recovery receipt lacks '+$name+'.')}
    }
    if([string]$combined.runId-cne$RunId-or[string]$combined.token-cne[string]$Snapshot.token-or[string]$combined.phase-cne'restored'-or
        $combined.modsRestored-isnot[bool]-or-not$combined.modsRestored-or$combined.saveProtectionPassed-isnot[bool]-or-not$combined.saveProtectionPassed-or
        $combined.baselineImmutable-isnot[bool]-or-not$combined.baselineImmutable-or$combined.workingRestored-isnot[bool]-or-not$combined.workingRestored-or
        $combined.saveWriteAllowlistPassed-isnot[bool]-or-not$combined.saveWriteAllowlistPassed-or$errors.Count-ne0){
        throw 'Post-transaction profile recovery has no completed transaction recovery for this run and token.'
    }
    # The Cavalier's lab-only publication run is no-save: it never creates a Working-save transaction, and its combined
    # restoration proved the save metadata exactly equal to the pre-run inventory instead. Only that run's exact no-save shape
    # is admitted without a save receipt; a save receipt present for it is ambiguous and refused. Every other run keeps both receipts.
    $parts=@(@('Mods',(Get-KmcTransactionStatePath $StateRoot $RunId)),@('save',(Get-KmcSaveTransactionStatePath $StateRoot $RunId)))
    $cavalierNoSave=[string]$combined.mode-ceq'no-save-v1'-and$null-ne$combined.PSObject.Properties['startupSmokeScenario']-and
        [string]$combined.startupSmokeScenario-cin@('cavalier-public-create','cavalier-public-base','cavalier-mammoth-save','cavalier-mammoth-cold','cavalier-public-cold','cavalier-removal','cavalier-public-pre','cavalier-removal-absent','cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold')
    if($cavalierNoSave){
        if(Test-Path -LiteralPath $parts[1][1]){throw 'Post-transaction profile recovery found a save transaction for a no-save Cavalier publication run.'}
        if($null-eq$combined.PSObject.Properties['saveInventoryDigestBefore']-or[string]$combined.saveInventoryDigestBefore-cnotmatch'^[0-9a-f]{64}$'-or
            [string]$combined.restoredSaveInventoryDigest-cne[string]$combined.saveInventoryDigestBefore){
            throw 'Post-transaction profile recovery has no exact save inventory proof for the no-save Cavalier publication run.'
        }
        # Never a replay: the launcher writes this marker only after its own restoration and verification succeeded. An unmarked
        # run is a late exit or a refused settlement (for example a dialog at exit), which this recovery exists to finish.
        $settledReceipt=Join-Path ([IO.Path]::GetFullPath($EvidenceRoot)) ($RunId+'/cavalier-profile-settled.json')
        if(Test-Path -LiteralPath $settledReceipt){throw 'The no-save Cavalier publication run already settled its profile; post-transaction recovery is refused.'}
        $parts=@(,$parts[0])
    }
    foreach($part in $parts){
        if(-not(Test-Path -LiteralPath $part[1] -PathType Leaf)){throw ('Post-transaction profile recovery has no '+$part[0]+' transaction receipt.')}
        $value=Read-KmcJson $part[1]
        if([string]$value.runId-cne$RunId-or[string]$value.token-cne[string]$Snapshot.token-or[string]$value.phase-cne'restored'){
            throw ('Post-transaction profile recovery '+$part[0]+' transaction is not restored under this run and token.')
        }
    }
    $receipt=Join-Path ([IO.Path]::GetFullPath($EvidenceRoot)) ($RunId+'/profile-recovery.json')
    if(Test-Path -LiteralPath $receipt){throw 'Profile recovery already has a receipt for this run.'}
    return $combined
}

# Only the failed L11 attempt changed from the matched remote display to the console
# during play. Never authorize the single height delta in ordinary settlement. Both
# post-transaction preflight and the held recovery must see the same immutable evidence.
function Assert-KmcCavalierL11Recovery($Snapshot, [string]$CurrentPrefs, [string]$ReceiptHash) {
    $id='cav02-demanding-l11-01'
    $lab=Get-KmcLabRoot
    $root=Join-Path $lab ('runtime-evidence/'+$id)
    if ($Snapshot.runId -cne $id -or $ReceiptHash -cne 'f58255825e68b306d0ca989bc4d13adc6025c17c10c6fc32d008248befe73f53' -or
        (Get-KmcTextSha256 $Snapshot.playerPrefsJson) -cne '819224c99986016f06aeebb837c3f1ef5b3af4bc3124c7f73de7119e0adefe05' -or
        (Get-KmcTextSha256 $CurrentPrefs) -cne 'f451283536f85250150817472ae1fc8aa43cf9630c41782f068dfc59ce70cb07' -or
        $Snapshot.paramsSha256 -cne 'd5985a921f303a92cad04b3be03e31977e11886f96ecc5e2ab6d12af3a489e2a' -or
        (Get-KmcSha256 $Snapshot.paramsPath) -cne 'c92d8a52f615560f2a6b4714b1473c752c032267489a8101edf09a55c9e985aa') {
        throw 'L11 recovery requires the exact recorded settings and launch receipt.'
    }
    # The ordinary receipt reader has already checked plan, request, token and snapshot.
    $pins=[ordered]@{
        'orchestration.json'='eff27767c5942dee1f0d88f226f880e86fd935ab40ad36ad46346525ff35402a'
        'runtime-game-result.json'='7b7889d0d364e52e7d020e07e01026d88a25076738565e2970873364fe468c86'
        'runtime-result.json'='cb05384bacd42e0728fc23337b6fff63c44c14689db260157d774ad51a5876c4'
        'isolated-campaign-root.json'='54b5368e3468861c4dacc0b933e7046e103d3cc72753332f9e6e22d87f8456d3'
        'profile-cache-changes.json'='663df6ccab05897dbdb1341e797a4c19c106a3e82477434a0b98ed3abac62c26'
    }
    foreach ($name in $pins.Keys) {
        $path=Join-Path $root $name
        Assert-KmcRecoveryLeafNoLinks $path 'L11 recovery proof'
        if ((Get-KmcSha256 $path) -cne $pins[$name]) { throw "L11 recovery evidence changed: $name." }
    }
    $record=Read-KmcJson (Join-Path $root 'orchestration.json')
    if ($record.runId -cne $id -or $record.stage -cne 'restoration-blocked' -or $record.kingmakerProcessId -ne 19820 -or
        $record.cavalierDisplayReceiptSha256 -cne $ReceiptHash) { throw 'L11 process attribution differs.' }
}

function Get-KmcStartupPreferenceChanges($Snapshot,$BackupRoot,$Prefs,$ReceiptHash,[bool]$PostTransaction) {
    $console=Read-KmcCavalierConsoleReceipt $Snapshot $BackupRoot $ReceiptHash
    if ($PostTransaction -and $Snapshot.runId -ceq 'cav02-demanding-l11-01') {
        if ($null -ne $console) { throw 'L11 did not start in console mode.' }
        Assert-KmcCavalierL11Recovery $Snapshot $Prefs $ReceiptHash
        # Both complete preference images are pinned. Verify the three deltas, including
        # the original DWord kind, without changing the ordinary paired-display policy.
        $before=ConvertFrom-Json $Snapshot.playerPrefsJson
        $after=ConvertFrom-Json $Prefs
        $changes=@(foreach ($old in $before) {
            $matches=@($after | Where-Object name -ceq $old.name)
            if ($matches.Count -ne 1) { throw 'L11 preference identity differs.' }
            $new=$matches[0]
            if (($old | ConvertTo-Json -Depth 8 -Compress) -ceq ($new | ConvertTo-Json -Depth 8 -Compress)) { continue }
            if ($old.name -ceq 'Screenmanager Resolution Height_h2627697771' -and (Test-KmcExactDisplayPreferenceChange $old $new)) {
                [pscustomobject]@{name=$old.name;kind='DWord';before=$old.value;after=$new.value}
            } elseif ($old.name -cin @('unity.player_session_count_h922449978','unity.player_sessionid_h1351336811') -and
                      $old.kind -ceq 'Binary' -and $new.kind -ceq 'Binary') {
                [void][Convert]::FromBase64String($old.value)
                [void][Convert]::FromBase64String($new.value)
                [pscustomobject]@{name=$old.name;before=$old.value;after=$new.value}
            } else { throw 'Unexpected L11 preference delta.' }
        })
        if ($changes.Count -ne 3 -or $before.Count -ne 66 -or $after.Count -ne 66) { throw 'Incomplete L11 recovery delta.' }
        return $changes
    }
    Get-KmcPersistencePreferenceChanges -BeforeJson $Snapshot.playerPrefsJson -AfterJson $Prefs -ObservedResetRunId $Snapshot.runId -ConsoleReceipt $console
}

function Restore-KmcPersistenceStartupSettings {
    [CmdletBinding(SupportsShouldProcess=$true,ConfirmImpact='High')]
    param($Lock,$Snapshot,[string]$BackupRoot,[string]$ExpectedCurrentParamsSha256,[string]$ExpectedCurrentPrefsSha256,[switch]$RemovalObserver,[switch]$BaseGameOnly,
        [string]$RecoveredTransactionToken,[string]$CavalierDisplayReceiptSha256)
    [void](Assert-KmcRuntimeLockOwner $Lock);Assert-KmcNoGameProcesses
    # A post-transaction profile recovery holds its own fresh 'profile-recovery' lock for the run; the snapshot then binds to the
    # completed transaction's token (Assert-KmcCompletedTransactionRecovery) instead of the lock's.
    $purpose=$Lock.PSObject.Properties['Purpose']
    $postTransaction=$null-ne$purpose-and[string]$purpose.Value-ceq'profile-recovery'
    if($postTransaction){
        if($Lock.RunId-cne$Snapshot.runId-or$RecoveredTransactionToken-cnotmatch'^[0-9a-f]{64}$'-or$RecoveredTransactionToken-cne$Snapshot.token){throw 'Profile restoration has no matching completed transaction.'}
    }
    elseif(-not[string]::IsNullOrEmpty($RecoveredTransactionToken)-or$null-ne$purpose){throw 'A recovered transaction token needs the profile-recovery lock.'}
    elseif($Lock.RunId-cne$Snapshot.runId-or$Lock.Token-cne$Snapshot.token){throw 'Profile restoration has no matching owned transaction.'}
    $tokenForState=if($postTransaction){$RecoveredTransactionToken}else{[string]$Lock.Token}
    $intake=Read-KmcJson (Join-Path (Get-KmcLabRoot) 'environment-intake.json')
    $withObserver=$false
    if($BaseGameOnly){
        if($RemovalObserver){throw 'Base-game and removal-observer settings authorities cannot be combined.'}
        $baseStatePath=Get-KmcTransactionStatePath (Join-Path (Get-KmcLabRoot) 'runtime-state') ([string]$Lock.RunId)
        $baseState=Read-KmcJson $baseStatePath
        Assert-KmcBaseGameSettingsAuthority -State $baseState -RunId ([string]$Lock.RunId) -Token $tokenForState -GameRoot ([string]$intake.requestedLayout.kingmakerInstallDir)
        # The co-staged entry set comes from durable owned state, never a caller switch.
        $withObserver=[string]$baseState.stagingMode-ceq'base-game-only-kmc-observer'
    }
    $expectedParams=[IO.Path]::GetFullPath((Join-Path $intake.requestedLayout.kingmakerInstallDir 'Kingmaker_Data/Managed/UnityModManager/Params.xml'))
    if([IO.Path]::GetFullPath($Snapshot.paramsPath)-cne$expectedParams-or
        [IO.Path]::GetFullPath($Snapshot.profile)-cne[IO.Path]::GetFullPath((Split-Path $intake.requestedLayout.kingmakerSaveRoot))){
        throw 'Profile restoration paths differ from exact current lab intake.'
    }
    $saved=Assert-KmcChildPath (Join-Path $BackupRoot ('profile-'+$Lock.RunId+'/Params.xml')) $BackupRoot 'captured UMM parameters'
    Assert-KmcRecoveryLeafNoLinks $saved 'captured UMM parameters'
    Assert-KmcRecoveryLeafNoLinks $expectedParams 'current UMM parameters'
    if((Get-KmcSha256 $saved)-cne$Snapshot.paramsSha256){throw 'Captured UMM parameters changed.'}
    $paramsHash=Get-KmcSha256 $expectedParams
    $prefs=Get-KmcPersistencePlayerPrefs
    if($paramsHash-cne$ExpectedCurrentParamsSha256-or(Get-KmcTextSha256 $prefs)-cne$ExpectedCurrentPrefsSha256){
        throw 'Current settings changed after the restoration review; refusing a stale overwrite.'
    }
    $profile=Get-KmcQualificationTreeInventory -Root $Snapshot.profile -Scope save-root -ExcludeRelativeRoots @('Saved Games','output_log.txt')
    # A young zero-length native cache leaf is deferred here, never admitted: the runner's Wait-KmcPersistenceProfileUnchanged
    # or the recovery tool's own pre-check (settled-empty admission) decides it.
    $createdAnalytics=@(Get-KmcPersistenceProfileRecoveryDelta $Snapshot $profile -EmptyNewLeaf Defer)
    Assert-KmcObservedPreparationTimeoutRecord $Snapshot.runId
    $changes=@(Get-KmcStartupPreferenceChanges $Snapshot $BackupRoot $prefs $CavalierDisplayReceiptSha256 $postTransaction)
    $restoreParams=$paramsHash-cne$Snapshot.paramsSha256
    if($restoreParams){
        if($RemovalObserver){Assert-KmcNativeUmmStartupDelta -Before ([IO.File]::ReadAllText($saved)) -After ([IO.File]::ReadAllText($expectedParams)) -RemovalObserver -StagedModIds (Get-KmcRunStagedModIds ([string]$Lock.RunId))}
        else{Assert-KmcNativeUmmStartupDelta -Before ([IO.File]::ReadAllText($saved)) -After ([IO.File]::ReadAllText($expectedParams)) -BaseGameOnly:$BaseGameOnly -WithObserver:$withObserver -StagedModIds $(if($BaseGameOnly){Get-KmcRunRetainedDependencyIds ([string]$Lock.RunId)}else{$null})}
    }
    if(-not$PSCmdlet.ShouldProcess('exact Kingmaker UMM parameters and attributed native preference deltas',
        'restore verified actual intake after the attributed process exit')){return}
    [void](Assert-KmcRuntimeLockOwner $Lock);Assert-KmcNoGameProcesses
    if((Get-KmcSha256 $expectedParams)-cne$paramsHash-or(Get-KmcPersistencePlayerPrefs)-cne$prefs){
        throw 'Settings changed immediately before restoration.'
    }
    if($createdAnalytics.Count-ne0){
        $directory=@($createdAnalytics|Where-Object kind -CEQ 'directory')
        if($directory.Count-ne1){throw 'Observed cache recovery lacks its exact directory.'}
        $source=Assert-KmcChildPath (Join-Path $Snapshot.profile $directory[0].path) $Snapshot.profile 'exact new owned analytics cache'
        $destination=Assert-KmcChildPath (Join-Path $BackupRoot ('profile-'+$Lock.RunId+'/created-analytics-178998321600004.7fa040cf')) $BackupRoot 'owned analytics evidence'
        Assert-KmcDirectoryTreeCloneable $source 'owned analytics cache'
        if(Test-Path -LiteralPath $destination){throw 'Analytics quarantine already exists; refusing an ambiguous move.'}
        $now=Get-KmcQualificationTreeInventory -Root $Snapshot.profile -Scope save-root -ExcludeRelativeRoots @('Saved Games','output_log.txt')
        [void]@(Get-KmcPersistenceProfileRecoveryDelta $Snapshot $now -EmptyNewLeaf Defer)
        # Both resolved absolute roots and the exact four contents were checked.
        # Same-volume rename keeps evidence intact; no recursive delete is used.
        [IO.Directory]::Move($source,$destination)
        $verified=Get-KmcQualificationTreeInventory -Root $Snapshot.profile -Scope save-root -ExcludeRelativeRoots @('Saved Games','output_log.txt')
        if((Get-KmcPersistenceProfileDigest $verified)-cne$Snapshot.profileDigest){throw 'Profile differs after exact cache quarantine.'}
    }
    if($restoreParams){
        [IO.File]::WriteAllBytes($expectedParams,[IO.File]::ReadAllBytes($saved))
        [IO.File]::SetLastWriteTimeUtc($expectedParams,[IO.File]::GetLastWriteTimeUtc($saved))
    }
    if($changes.Count-ne0){
        $key=Open-KmcPersistencePreferenceKey $true
        try{
            if($null-eq$key){throw 'Exact PlayerPrefs key disappeared.'}
            Set-KmcPersistencePreferenceChanges $key $changes
            $key.Flush()
        }finally{if($null-ne$key){$key.Dispose()}}
    }
    [void](Assert-KmcPersistenceProfileUnchanged $Snapshot -EmptyNewLeaf Defer)
}

# Exact one-run cache delta: native Unity analytics archived four new files on
# exit. No preexisting profile entry changed. Keep the archive as lab evidence.
function Test-KmcObservedValidationAnalyticsEntry {
    param([string]$RunId,$Entry)
    if($RunId-cne'20260921-chunk5-P06-future-A'){return $false}
    $root='Unity/2b02a6f4-4611-4ce0-b230-f9998567c3af/Analytics/ArchivedEvents/178998321600004.7fa040cf'
    if($Entry.path-ceq$root){return $Entry.kind-ceq'directory'-and$Entry.length-eq0-and$null-eq$Entry.sha256}
    $pins=@{
        c=@(1,'6b86b273ff34fce19d6b804eff5a3f5747ada4eaa22f1d49c01e52ddb7875b4b')
        e=@(1367,'865b2b8da5e0dfb27245ba38f50debd5d221a2e117d32fdaa69455b07105eead')
        g=@(1,'d4735e3a265e16eee03f59718b9b5d03019c07d8b6c51f90da3a666eec13ab35')
        s=@(366,'fcb8d4ca679b2110deb0e304797f489539370adb40e611762cf5db1967e872e0')
    }
    foreach($leaf in $pins.Keys){
        if($Entry.path-ceq($root+'/'+$leaf)){
            return $Entry.kind-ceq'file'-and$Entry.length-eq$pins[$leaf][0]-and$Entry.sha256-ceq$pins[$leaf][1]
        }
    }
    return $false
}

function Get-KmcPersistenceProfileRecoveryDelta {
    param($Snapshot,$Current,[ValidateSet('Refuse','Admit','Defer')][string]$EmptyNewLeaf='Refuse')
    [void](Get-KmcPersistenceProfileCacheDelta $Snapshot.inventory $Current -EmptyNewLeaf $EmptyNewLeaf)
    [void](Get-KmcPersistenceProfileAnalyticsDelta $Snapshot.inventory $Current)
    if((Get-KmcPersistenceProfileIdentityDigest $Current $Snapshot.inventory)-ceq
        (Get-KmcPersistenceProfileIdentityDigest $Snapshot.inventory $Current)){return @()}
    $run=$Snapshot.runId
    if($run-cne'20260921-chunk5-P06-future-A'-or$Snapshot.token-cne'e8a5fd891fd0d5f75c750242c1f4e19ed985708e94fdfe09fc33057ab9513337'){
        throw 'Profile/cache bytes changed outside the exact owned recovery seam.'
    }
    $evidence=Join-Path (Get-KmcLabRoot) ('runtime-evidence/'+$run+'/runtime-game-result.json')
    Assert-KmcRecoveryLeafNoLinks $evidence 'exact owned P06 native outcome'
    if((Get-KmcSha256 $evidence)-cne'6fb1fed240ea6dba377616b8d205f097f321a03678f055985f8ab0167ca3c215'){
        throw 'Owned P06 native outcome changed before cache recovery.'
    }
    $retained=[pscustomobject]@{entries=@($Current.entries|Where-Object{-not(Test-KmcObservedValidationAnalyticsEntry $run $_)})}
    $created=@($Current.entries|Where-Object{Test-KmcObservedValidationAnalyticsEntry $run $_})
    if($created.Count-ne5-or(Get-KmcPersistenceProfileDigest $retained)-cne$Snapshot.profileDigest-or
        @($Snapshot.inventory.entries|Where-Object{Test-KmcObservedValidationAnalyticsEntry $run $_}).Count-ne0){
        throw 'Cache recovery would change preexisting or unobserved profile entries.'
    }
    return $created
}

function Read-KmcPersistenceProfileSnapshot {
    param([string]$Path)
    # Durable snapshots are UTF-8 without a BOM; Windows PowerShell's default
    # Get-Content encoding otherwise corrupts non-ASCII native cache filenames.
    return [IO.File]::ReadAllText($Path,[Text.Encoding]::UTF8)|ConvertFrom-Json
}
