[CmdletBinding()]
param([ValidateSet('Release','Debug')][string]$Configuration='Release')
# Synthetic evidence and a temporary file-sharing check only.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
foreach ($source in 'CavalierStrikeAttempts','CavalierPlan','CavalierOwn') {
    . (Join-Path $PSScriptRoot "runtime/$source.ps1")
}
$script:passed = 0
function PassageCase([string]$Name,[scriptblock]$Test,[string]$Reject='') {
    $errorText = ''
    try { $null = & $Test } catch { $errorText = $_.Exception.Message }
    if (($Reject -and !$errorText.Contains($Reject)) -or (!$Reject -and $errorText)) { throw "$Name expected '$Reject' but found '$errorText'." }
    Write-Output "    PASS $Name"
    $script:passed++
}

# The live handle grants no publication and cannot adopt a file left by another run.
$privateDir = [IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) ('kmc-passage-' + [guid]::NewGuid().ToString('N')))).FullName
try {
    $phase = Join-Path $privateDir 'cavalier-publication-live.lock'
    $authorization = Join-Path $privateDir 'cavalier-publication-authorization.json'
    $id = 'cav08-interrupt-cold-01'
    foreach ($wrong in 'cav08-interrupt-cold-03','cav08-own-cold-29','cav08-plan-own-save-15','CAV08-RECOVER-COLD-02') {
        PassageCase "reject $wrong" { New-KmcActiveColdPhase $privateDir 'cavalier-own-cold' $wrong } 'Not an admitted'
    }
    PassageCase 'wrong scenario' { New-KmcActiveColdPhase $privateDir 'cavalier-plan' $id } 'Not an admitted'
    PassageCase 'isolated live lock' {
        $live = New-KmcActiveColdPhase $privateDir 'cavalier-own-cold' $id
        try {
            if (!(Test-Path -LiteralPath $phase) -or (Test-Path -LiteralPath $authorization)) { throw 'Publication or absent phase' }
            try { $other = New-KmcActiveColdPhase $privateDir 'cavalier-own-cold' $id; $other.Dispose(); throw 'Borrowed live handle' }
            catch [IO.IOException] { }
        } finally { $live.Dispose() }
    }
    [IO.File]::WriteAllText($authorization,'retain')
    PassageCase 'publication cannot be reused' { New-KmcActiveColdPhase $privateDir 'cavalier-own-cold' $id } 'Unexpected publication'
} finally {
    foreach ($path in $phase,$authorization) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path } }
    [IO.Directory]::Delete($privateDir)
}

function New-PassageSample([string]$Name,[int]$Ordinal=1) {
    $id = "cav08-$Name-cold-0$Ordinal"
    $kind = Get-KmcCavalierPassage $id
    $source = [ordered]@{ mainId='main'; producerRunId="cav08-plan-own-save-$(13 + 2 * $Ordinal)"
        manual=@{area='c49315fe499f0e5468af6f19242499a2';gameId='campaign';sha256='a'*64} }
    $request = [ordered]@{scenario='cavalier-own-cold'; runId=$id; transactionToken="token-$id"; branch='review'; commit='c'*40
        dllMvid='mvid'; dllSha256='d'*64; cavalierCold=$source }
    $party = @{first=@{gameSeconds=60};hostile='foe'}
    $pair = @{id='b'*32; generation=2; rider='lion';mount='horse';state='Mounted';seated=$true;riderAt=@(2,3,4);mountAt=@(2,3,4)}
    $rider = @{ id='lion';level=15;blueprint='custom';pet='horse';master=$null;hp=80;ai=$true;pools=@(,@('challenge',3))
        toggles=@();buffs=@();loans=@();features=@('CavalierOrderLionProgression:9f37dea49684ec447b506bb8cff9749b:1');picks=@('order')
        origins=@(,@('CavalierOrderLionProgression:9f37dea49684ec447b506bb8cff9749b',1,$null,@())) }
    $horse = @{ id='horse';level=12;blueprint='AnimalCompanionUnitHorse:4016c7db400ab721ff125aef9e65e202';master='lion';pet=$null;hp=60;ai=$true
        pools=@();toggles=@();buffs=@();loans=@();features=@();picks=@();origins=@() }
    $others = @('main','owner','pet','paw','dog','foe' | ForEach-Object { @{id=$_} })
    $party.final = @{pairs=@($pair);units=@($rider,$horse)+$others;frame=100;gameSeconds=90}
    $row = [ordered]@{producer=$source.producerRunId;manual=$source.manual.sha256;pid=300;frames=35}
    if ($kind -ceq 'transfer') {
        $row.entry='104849f5f7ea36748aeeb036551047a9'; $row.autoSave='None'; $row.dispatches=1; $row.loadingFrames=5; $row.stableFrames=30
    } else {
        $row.unwound=$true; $row.cancelled=$kind -ceq 'interruption'; $row.completed=!$row.cancelled; $row.frames=1
        if ($row.completed) { $row.interruptedRun="cav08-interrupt-cold-0$Ordinal"; $row.pid=400; $row.frames=30 }
    }
    foreach ($side in 'before','after') {
        $arrived = $side -ceq 'after' -and $kind -ceq 'transfer'
        $row[$side] = @{ frame=101+[int]($side -ceq 'after')*$row.frames; gameSeconds=91; game='campaign'; main='main'
            area=$(if ($arrived) {'fd1b6fa9f788ca24e86bd922a10da080'} else {$source.manual.area})
            units=@($rider,$horse);pairs=@($pair);roster=@('main','owner','pet','paw','dog','lion','horse')
            riderView=1;mountView=2;agent=3+[int]$arrived;suspensions=[int]$arrived;resumes=[int]$arrived
            loads=1;writes=0;snapshots=0;failedPairs=0 }
    }
    $party[$kind]=$row
    [ordered]@{request=$request;cold=@{party=$party;isolation=@{root="copy-$id"}}} | ConvertTo-Json -Depth 24 -Compress | ConvertFrom-Json
}
function Read-Passage([scriptblock]$Edit) {
    $sample = New-PassageSample 'transfer'
    $row = $sample.cold.party.transfer
    & $Edit
    Assert-KmcCavalierPassage $sample.request $sample.cold
}
function Read-Recovery([scriptblock]$Edit,[int]$Ordinal=1) {
    $first = New-PassageSample 'interrupt' $Ordinal
    $next = New-PassageSample 'recover' $Ordinal
    $stop = $first.cold.party.interruption
    $recovery = $next.cold.party.recovery
    & $Edit
    Assert-KmcCavalierRecoveryPair $first.request $first.cold $next.request $next.cold
}
foreach ($i in 1,2) {
    PassageCase "one native transfer on producer $i" {
        $sample = New-PassageSample 'transfer' $i
        Assert-KmcCavalierPassage $sample.request $sample.cold
    }
    PassageCase "ordered recovery on producer $i" { Read-Recovery {} $i }
}
PassageCase 'wrong producer' { Read-Passage { $row.producer='cav08-plan-own-save-14' } } 'observation source'
PassageCase 'historical ID cannot carry this proof' { Read-Passage { $sample.request.runId='cav08-own-cold-29' } } 'foreign mounted observation'
PassageCase 'missing dedicated proof' { Read-Passage { $sample.cold.party.PSObject.Properties.Remove('transfer') } } 'Missing or foreign'
PassageCase 'substituted save' { Read-Passage { $row.manual='f'*64 } } 'observation source'
PassageCase 'no actual load' { Read-Passage { $row.loadingFrames=0 } } 'hub transition'
PassageCase 'duplicate load' { Read-Passage { $row.dispatches=2 } } 'hub transition'
PassageCase 'autosave mode' { Read-Passage { $row.autoSave='AfterEntry' } } 'hub transition'
PassageCase 'different route' { Read-Passage { $row.entry='f'*32 } } 'hub transition'
PassageCase 'same area' { Read-Passage { $row.after.area=$row.before.area } } 'mounted world'
PassageCase 'missing settle interval' { Read-Passage { $row.after.frame=110 } } 'timeline'
PassageCase 'wrong roster' { Read-Passage { $row.after.roster[1]='dog' } } 'Changed party roster'
PassageCase 'reused movement authority' { Read-Passage { $row.after.agent=$row.before.agent } } 'movement ownership'
PassageCase 'new owner generation' { Read-Passage { $row.after.pairs[0].generation++ } } 'another pair'
PassageCase 'off saddle' { Read-Passage { $row.after.pairs[0].seated=$false } } 'off his saddle'
PassageCase 'displaced' { Read-Passage { $row.after.pairs[0].mountAt[0]=8 } } 'off his saddle'
PassageCase 'refunded use' { Read-Passage { $row.after.units[0].pools[0][1]++ } } 'changes lion'
PassageCase 'forged use count type' { Read-Passage { $row.after.units[0].pools[0][1]='3' } } 'Malformed mounted pool'
PassageCase 'changed grant' { Read-Passage { $row.after.units[0].origins[0][2]='f:'+'1'*32 } } 'grant sources'
foreach ($key in 'suspensions','resumes','loads','writes','snapshots','failedPairs') {
    PassageCase "altered counter $key" { Read-Passage { $row.after.$key++ } } 'native counters'
}
PassageCase 'no cancel' { Read-Recovery { $stop.cancelled=$false } } 'controlled cancellation'
PassageCase 'no unwind' { Read-Recovery { $stop.unwound=$false } } 'controlled cancellation'
PassageCase 'incomplete recovery' { Read-Recovery { $recovery.completed=$false } } 'controlled cancellation'
PassageCase 'wrong predecessor' { Read-Recovery { $recovery.interruptedRun='other' } } 'interruption predecessor'
PassageCase 'same process' { Read-Recovery { $recovery.pid=$stop.pid } } 'fresh process'
PassageCase 'same transaction' { Read-Recovery { $next.request.transactionToken=$first.request.transactionToken } } 'fresh process'
PassageCase 'absent transaction' { Read-Recovery { $next.request.transactionToken='' } } 'fresh process'
PassageCase 'same copy' { Read-Recovery { $next.cold.isolation.root=$first.cold.isolation.root } } 'fresh process'
PassageCase 'changed product' { Read-Recovery { $next.request.dllMvid='other' } } 'Recovery changed'
PassageCase 'switched manual' { Read-Recovery { $next.request.cavalierCold.manual.sha256=$recovery.manual='c'*64 } } 'fresh process'
PassageCase 'same pair under a new owner' { Read-Recovery {
    foreach ($state in $next.cold.party.final,$recovery.before,$recovery.after) { $state.pairs[0].id='2'*32 }
} } 'another pair'
PassageCase 'same pair with changed uses' { Read-Recovery {
    foreach ($state in $next.cold.party.final,$recovery.before,$recovery.after) { $state.units[0].pools[0][1]++ }
} } 'changes lion'
Write-Output "TOTAL PASS=$script:passed FAIL=0"
