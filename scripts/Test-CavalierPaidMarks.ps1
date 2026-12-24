[CmdletBinding()]
param([ValidateSet('Release','Debug')][string]$Configuration = 'Release')
# Synthetic transport and tamper checks only. This gate has no game, save or campaign access.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
foreach ($file in 'CavalierStrikeAttempts.ps1','CavalierPlan.ps1','CavalierParty.ps1','CavalierOwn.ps1') { . (Join-Path $PSScriptRoot "runtime/$file") }
$script:accepted = 0
function PaidCheck([string]$Name, [scriptblock]$Exercise, [string]$Expected = '') {
    $why = ''
    try { & $Exercise | Out-Null } catch { $why = $_.Exception.Message }
    if (($Expected -and $why -notlike "*$Expected*") -or (!$Expected -and $why)) { throw "$Name expected '$Expected', got '$why'." }
    $script:accepted++
    Write-Output "PASS $Name"
}
$writer = 'cav08-plan-mark-save-01'; $coldId = 'cav08-mark-cold-01'
PaidCheck 'reviewed persistent encounter' {
    $choice = Get-KmcCavalierPlanSelection $writer
    if ($choice.name -cne 'mark-save' -or !(Test-KmcOwnPair $coldId $writer)) { throw 'bad plan binding' }
}
$doc = (Get-KmcCavalierPlanSelection $writer).text | ConvertFrom-Json
PaidCheck 'peace cannot replace combat' { ($doc.steps | Where-Object id -eq 'encounter') | Add-Member -NotePropertyName peace -NotePropertyValue $true; Assert-KmcCavalierPlanDocument $doc } 'persistent encounter'
foreach ($n in 1..4) {
    $run = "cav08-mark-cold-0$n"
    PaidCheck "exact custody $run" {
        if (!(Test-KmcMarkReload $run) -or !(Test-KmcOwnPair $run "cav08-plan-mark-save-0$n") -or
            (Test-KmcLionReload $run) -or (Test-KmcOwnPair $run 'cav08-plan-own-save-01') -or
            (Test-KmcOwnPair $run 'cav08-plan-lion-keep-01')) { throw 'wrong route' }
    }
}
foreach ($n in 1..2) {
    PaidCheck "exact custody of the peace pair $n" {
        $run = "cav08-peace-cold-0$n"; $save = "cav08-plan-peace-mark-0$n"
        if (!(Test-KmcMarkReload $run) -or !(Test-KmcMarkWriter $save) -or !(Test-KmcQuietMark $run) -or !(Test-KmcQuietMark $save) -or !(Test-KmcOwnPair $run $save) -or
            (Test-KmcOwnPair $run "cav08-plan-mark-save-0$n") -or (Test-KmcOwnPair "cav08-mark-cold-0$n" $save) -or (Test-KmcQuietMark "cav08-mark-cold-0$n") -or
            (Test-KmcQuietMark "cav08-plan-mark-save-0$n") -or (Test-KmcLionReload $run)) { throw 'wrong route' }
    }
}
$calm = (Get-KmcCavalierPlanSelection 'cav08-plan-peace-mark-01').text | ConvertFrom-Json
PaidCheck 'the reviewed calm encounter' { Assert-KmcCavalierPlanDocument $calm; if ($calm.name -cne 'peace-mark') { throw 'bad plan binding' } }
PaidCheck 'combat cannot replace peace' { ($calm.steps | Where-Object id -eq 'encounter').PSObject.Properties.Remove('peace'); Assert-KmcCavalierPlanDocument $calm } 'persistent encounter'
PaidCheck 'closed peace IDs' { if ((Test-KmcMarkReload 'cav08-peace-cold-03') -or (Test-KmcMarkWriter 'cav08-plan-peace-mark-03') -or (Test-KmcQuietMark 'cav08-peace-cold-03')) { throw 'unlisted route' } }
PaidCheck 'closed IDs' { if ((Test-KmcMarkReload 'cav08-mark-cold-05') -or (Test-KmcMarkWriter 'cav08-plan-mark-save-05')) { throw 'unlisted route' } }
function PaidExample([int]$Frame,[double]$Seconds,[bool]$Loaded,[bool]$Ended) {
    $live = !$Ended
    $holders = foreach ($i in 0,1) {
        $level = @(20,5)[$i]
        $max = @(7,2)[$i]
        @{
            id="who$i"; pet="animal$i"; master="who$i"; combat=$live; level=$level; petLevel=@(16,5)[$i]
            rank=$level; ownedPets=1; petBlueprint='4016c7db400ab721ff125aef9e65e202'
            pool=@{ feature=$true; featureCount=1; abilities=1; resourceMax=$max; resourceLeft=($max-1); marks=(2*[int]$live) }
            cast=$(if ($live) { [string]($i+1)*32 } else { $null }); source=$(if ($live) { '70ed298ac35cf7ea1aab9a0f9a3d4816' } else { $null })
            ability=$(if ($live) { 'baafaf605cf7ae6d09d4f054690406c5' } else { $null }); continuation=$(if ($live) { 0 } else { $null }); restored=$(if ($live) { $Loaded } else { $null })
            canReplace=$false; bound=$live; refusal=$(if ($live) { 'MarkAlreadyActive' } else { 'TargetDead' })
            effects=$(if ($Loaded) { @{ weapon='melee'; control='main'; damage=@(if ($live) { $level }); unmarked=@(if ($live) { -2 }); marked=@(); errors=@() } })
        }
    }
    @{ frame=$Frame; gameSeconds=$Seconds; campaign='game'; area='field'; hostile='encounter'; group="KMC.RuntimeHostile.$writer"; faction=('f'*32)
       blueprint='e7aa96d15a45238438ae4cfb476f6bb9'; inCombat=$live; inFight=$live; alive=$live; peaceful=$false; holders=@($holders)
       pairs=@(@{ rider='who0'; mount='animal0'; generation=2; id=('c'*32); state='Mounted'; seated=$true; riderAt=@(1,0,1); mountAt=@(1,0,1) })
       units=@(@{id='who0';pet='animal0'},@{id='who1';pet='animal1'},@{id='animal0';master='who0'},@{id='animal1';master='who1'})
       markCount=(2*[int]$live); rawMarks=(2*[int]$live) }
}
function PaidLoader($Id,$Scene,$Process) {
    @{ commit='head'; dllSha256='dll'; dllMvid='build'; branch='private'; runId=$Id; scenario=$Scene; status='PASS'; evidenceKind='runtime-loader-inventory'
       observations=@{ capturedInNativeProcess=$true; processId=$Process; modEntries=@(@{id='CallOfTheWild';active=$true;enabled=$true})
         loadedAssemblies=@(@{name='CallOfTheWild';mvid=$script:KmcOwnPostMvid;dynamic=$false;sha256='4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915'}) } }
}
function PaidOrder([scriptblock]$Alter, [switch]$Second, [switch]$Quiet) {
    $cast = 'CavalierChallengeAbility:baafaf605cf7ae6d09d4f054690406c5'
    $actions = foreach ($index in 0,1,2) {
        @{ k='command'; step='paid-rider'; unit='rider'; type='UnitUseAbility'; action='Swift'; ability=$cast
            to='t-kept'; command=56; free=$false; result=@('None','Success','Success')[$index]; n=(67+$index)
            phase=@('start','act','end')[$index]; t=(100+0.01*$index); paid=@(0,0,5.99) }
    }
    $actions += @{ k='buff+'; step='paid-rider'; unit='t-kept'; source=$cast; n=70; caster='rider'; seconds=$null
                   buff='CavalierChallengeBuff:70ed298ac35cf7ea1aab9a0f9a3d4816' }
    $run = @{ steps=@(@{ id='paid-rider'; before=@(@{unit='rider';actions=@(0,0,0)})
        result=@{acted=$true; clicked=$true; command=56; result='Success'; action='Swift'; ability=$cast} })
        events=$actions } | ConvertTo-Json -Depth 10 | ConvertFrom-Json
    if ($Second) {
        $run.steps[0].id = 'paid-second'
        $run.steps[0].result.PSObject.Properties.Remove('clicked')
        $run.steps[0].before[0].unit = 'second'
        foreach ($entry in $run.events) {
            $entry.step = 'paid-second'
            if ($entry.k -eq 'command') { $entry.unit = 'second' } else { $entry.caster = 'second' }
        }
    }
    & $Alter
    Assert-KmcPaidCommand $run $run.steps[0].id $(if ($Second) { 'second' } else { 'rider' }) -Quiet:$Quiet
}
PaidCheck 'native Challenge command and delivery' { PaidOrder {} }
PaidCheck 'direct Challenge by unmounted second actor' { PaidOrder {} -Second }
PaidCheck 'unmounted still pays' { PaidOrder { $run.events[1].free=$true } -Second } 'paid command'
PaidCheck 'unmounted never clicks' { PaidOrder { $run.steps[0].result | Add-Member clicked $true } -Second } 'delivery route'
PaidCheck 'mounted needs the click' { PaidOrder { $run.steps[0].result.clicked=$false } } 'delivery route'
PaidCheck 'no act' { PaidOrder { $run.events=$run.events[0,2,3] } } 'single paid'
PaidCheck 'no debit' { PaidOrder { $run.events[1].paid[2]=0 } } 'Swift debit'
PaidCheck 'wrong action' { PaidOrder { $run.events[1].action='Standard' } } 'paid command'
PaidCheck 'free act' { PaidOrder { $run.events[1].free=$true } } 'paid command'
PaidCheck 'wrong cast target' { PaidOrder { $run.events[1].to='other' } } 'paid command'
PaidCheck 'wrong cast actor' { PaidOrder { $run.events[1].unit='second' } } 'paid command'
PaidCheck 'different ability' { PaidOrder { $run.events[1].ability='Knight' } } 'paid command'
PaidCheck 'different buff caster' { PaidOrder { $run.events[3].caster='second' } } 'delivery'
PaidCheck 'crossed delivery' { PaidOrder { $run.events[3].unit='other' } } 'delivery'
PaidCheck 'duplicate mark' { PaidOrder { $run.events+=$run.events[3] } } 'delivery'
PaidCheck 'at peace the use alone is paid' { PaidOrder { $run.events[1].paid=@(0,0,0) } -Quiet }
PaidCheck 'an action paid at peace' { PaidOrder {} -Quiet } 'action at peace'
PaidCheck 'peace still needs a command' { PaidOrder { $run.events[1].paid=@(0,0,0); $run.events[1].free=$true } -Quiet } 'paid command'
$manual = @{ gameId='game';area='field';sha256=('a'*64) }
$sample = @{
    request=@{runId=$coldId;scenario='cavalier-own-cold';commit='head';dllSha256='dll';dllMvid='build';branch='private'
        cavalierCold=@{producerRunId=$writer;manual=$manual;mainId='main';chargeTargetId='encounter'}}
    producer=@{runId=$writer;foe=@{id='encounter'};checkpoint=@{manual=$manual};plan=@{steps=@(@{do='save';result=@{
        atSave=(PaidExample 300 400 $false $false);committed=(PaidExample 306 400.2 $false $false)}})}}
    witness=@{writer=(PaidLoader $writer 'cavalier-plan' 10);reader=(PaidLoader $coldId 'cavalier-own-cold' 11);writerProcess=10;readerProcess=11}
    cold=@{party=@{hostile='encounter';savedGameSeconds=400.1;first=@{gameSeconds=400.2};settled=(PaidExample 81 401 $true $false)
       later=(PaidExample 145 404 $true $false);deathFrame=146;dead=$true;final=(PaidExample 180 405 $true $true)
       closed=@(@{id='who0';target='encounter';reason='TargetDead';frame=147},@{id='who1';target='encounter';reason='TargetDead';frame=147})}}
} | ConvertTo-Json -Depth 20 -Compress
function PaidRead([scriptblock]$Alter) {
    $copy = $sample | ConvertFrom-Json
    $fight = $copy.cold.party
    & $Alter
    Assert-KmcCavalierOwnCold $copy.request $copy.cold $copy.producer $copy.witness
}
PaidCheck 'matching save and cold run' { PaidRead {} }
PaidCheck 'suppressed source after death' { PaidRead { $fight.final.rawMarks=1 } } 'identity'
PaidCheck 'unbound duplicate on another target' { PaidRead { $fight.later.rawMarks=3 } } 'identity'
foreach ($field in 'petLevel','rank','ownedPets','petBlueprint') {
    PaidCheck "consistently invalid Horse $field" {
        PaidRead {
            $save = $copy.producer.plan.steps[0].result
            foreach ($state in $save.atSave,$save.committed,$fight.settled,$fight.later,$fight.final) {
                $state.holders[0].$field = if ($field -ceq 'petBlueprint') { 'f'*32 } else { 2 }
            }
        }
    } 'wrong paid'
}
PaidCheck 'wrong companion rank on second rider' { PaidRead { $fight.later.holders[1].rank = 4 } } 'wrong paid'
PaidCheck 'other group' { PaidRead { $fight.settled.group='earlier' } } 'identity'
PaidCheck 'same actor new cast' { PaidRead { $fight.later.holders[1].cast='9'*32 } } 'replaced'
PaidCheck 'source-less mark' { PaidRead { $fight.settled.holders[0].bound=$false } } 'wrong paid'
PaidCheck 'stale decline' { PaidRead { $fight.later.holders[1].refusal='NoUsesLeft' } } 'replacement'
PaidCheck 'changed master' { PaidRead { $fight.final.holders[0].master='who1' } } 'wrong paid'
PaidCheck 'refunded' { PaidRead { $fight.final.holders[1].pool.resourceLeft=2 } } 'wrong paid'
PaidCheck 'double spend' { PaidRead { $fight.later.holders[0].pool.resourceLeft=5 } } 'wrong paid'
PaidCheck 'duplicate bonus' { PaidRead { $fight.settled.holders[0].effects.damage=@(20,20) } } 'terms'
PaidCheck 'armor term left behind' { PaidRead { $fight.final.holders[1].effects.unmarked=@(-2) } } 'terms'
PaidCheck 'one duplicate closure' { PaidRead { $fight.closed[1].id='who0' } } 'close once'
PaidCheck 'premature close' { PaidRead { $fight.closed[1].frame=101 } } 'close once'
PaidCheck 'time reversal' { PaidRead { $fight.later.gameSeconds=401 } } 'intervals'
PaidCheck 'same process' { PaidRead { $copy.witness.readerProcess=10 } } 'crossed'
PaidCheck 'source mismatch' { PaidRead { $copy.witness.reader.commit='wrong' } } 'loader commit'
PaidCheck 'producer mismatch' { PaidRead { $copy.producer.runId='bad' } } 'crossed'
PaidCheck 'swapped manual' { PaidRead { $copy.request.cavalierCold.manual.sha256='b'*64 } } 'crossed'
PaidCheck 'unpaid third mark' { PaidRead { $fight.later.markCount=3 } } 'identity'
PaidCheck 'other target' { PaidRead { $fight.closed[1].target='other' } } 'close once'
# The pair paid at peace: the same record, quiet until the loaded peace is released.
$quietWriter = 'cav08-plan-peace-mark-01'; $quietCold = 'cav08-peace-cold-01'
function QuietRead([scriptblock]$Alter) {
    $copy = $sample.Replace($writer, $quietWriter).Replace($coldId, $quietCold) | ConvertFrom-Json
    $fight = $copy.cold.party; $save = $copy.producer.plan.steps[0].result
    $fight | Add-Member joined ($fight.later | ConvertTo-Json -Depth 20 | ConvertFrom-Json)
    $fight.joined.frame = 170; $fight.joined.gameSeconds = 404.5
    $fight.deathFrame = 171; $fight.final.frame = 190; foreach ($row in $fight.closed) { $row.frame = 172 }
    $fight | Add-Member released 146; $fight | Add-Member peace @(0,1,1,0)
    foreach ($state in $save.atSave,$save.committed,$fight.settled,$fight.later) {
        $state.inCombat = $false; $state.inFight = $false; $state.peaceful = $true
        foreach ($holder in $state.holders) { $holder.combat = $false }
    }
    & $Alter
    Assert-KmcCavalierOwnCold $copy.request $copy.cold $copy.producer $copy.witness
}
PaidCheck 'marks paid at peace go into the fight after the load' { QuietRead {} }
PaidCheck 'the save was made in a fight' { QuietRead { $save.atSave.inCombat=$true } } 'identity'
PaidCheck 'the load was already a fight' { QuietRead { $fight.settled.inCombat=$true } } 'identity'
PaidCheck 'the peace was not held' { QuietRead { $fight.later.peaceful=$false } } 'identity'
PaidCheck 'a caster already fought' { QuietRead { $fight.settled.holders[1].combat=$true } } 'wrong paid'
PaidCheck 'the marks were lost at the load' { QuietRead { $fight.settled.markCount=0; $fight.settled.rawMarks=0 } } 'identity'
PaidCheck 'the use came back at the load' { QuietRead { $fight.settled.holders[0].pool.resourceLeft=7 } } 'wrong paid'
PaidCheck 'the mark is bound to nobody' { QuietRead { $fight.later.holders[1].bound=$false } } 'wrong paid'
PaidCheck 'no fight after the release' { QuietRead { $fight.joined.inCombat=$false } } 'identity'
PaidCheck 'the mark was lost when the fight began' { QuietRead { $fight.joined.holders[0].bound=$false } } 'wrong paid'
PaidCheck 'the mark was cast again in the fight' { QuietRead { $fight.joined.holders[0].cast='9'*32 } } 'replaced'
PaidCheck 'no record of the fight' { QuietRead { $fight.PSObject.Properties.Remove('joined') } } 'Unbound'
PaidCheck 'the fight came before the release' { QuietRead { $fight.joined.frame=140 } } 'release'
PaidCheck 'the enemy fell before the fight' { QuietRead { $fight.deathFrame=169 } } 'release'
PaidCheck 'the peace was released twice' { QuietRead { $fight.peace=@(0,1,1,0,1,0) } } 'exactly once'
PaidCheck 'a fight record under the peace run' { PaidRead { $fight | Add-Member released 146 } } 'Unbound'
Write-Output "Paid Challenge transport and reader PASS=$script:accepted FAIL=0"
