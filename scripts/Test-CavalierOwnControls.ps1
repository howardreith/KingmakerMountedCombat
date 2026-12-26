[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierOwn.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierStrikeAttempts.ps1')

# Synthetic controls only. Read identities from the same service the diagnostic host uses.
$source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Integration/NativeMountedControlService.cs'))
function Lease([string]$Kind) {
    $field = if ($Kind -ceq 'MountCompanion') { 'Mount' } else { $Kind }
    $match = [regex]::Match($source, ('\b' + $field + 'AbilityGuid = "([a-f0-9]{32})"'))
    if (!$match.Success) { throw "Missing control identity for $Kind" }
    [pscustomobject]@{ kind = $Kind; guid = $match.Groups[1].Value; desired = $true; count = 1 }
}
function Owner([string]$Id, [string[]]$Kinds) {
    [pscustomobject]@{ unit = $Id; facts = @(foreach ($kind in $Kinds) { Lease $kind }) }
}
$riding = @('Dismount','RiderPrimary','MountPrimary','MountedCharge','MountState')
$onFoot = @('MountCompanion','MountState')
$fixture = [pscustomobject]@{
    game = @{ movementExperimentEnabled = $true; shippedPairedActivationEnabled = $true }
    holder = @{
        party = @{
            first = @{ units = @(@{ id = 'A'; pet = 'AA' }, @{ id = 'B'; pet = 'BB' }, @{ id = 'C'; pet = 'CC' }, @{ id = 'D'; pet = $null }) }
            final = @{ pairs = @(@{ state = 'Mounted'; rider = 'A'; mount = 'AA' }) }
        }
        controlOwners = @((Owner A $riding), (Owner B $onFoot), (Owner C $onFoot), (Owner D @()))
    }
} | ConvertTo-Json -Depth 12
$script:passed = 0
function Verify([string]$Name, [scriptblock]$Change, [bool]$Accept = $false) {
    $f = ConvertFrom-Json -InputObject $fixture
    & $Change $f $f.holder.controlOwners[0]
    $errorText = ''
    try { Assert-KmcOwnControlLeases $f.game $f.holder } catch { $errorText = $_.Exception.Message }
    if (($errorText -eq '') -ne $Accept -or ($errorText -and $errorText -cnotmatch 'OWN')) { throw "$Name unexpected result ($errorText)" }
    $script:passed++
    "PASS $Name $errorText"
}
Verify 'exact owners and mounted rider' {} $true
function Set-LionEnd($f,$r) {
    $f.game | Add-Member -NotePropertyMembers @{runId='cav08-lion-cold-03';relationshipState='Unmounted'}
    $f.holder.party | Add-Member -NotePropertyName ride -NotePropertyValue @{steps=@(1,2,3,@{action='finish';state=@{pairs=@()}})}
    $r.facts = (Owner A $onFoot).facts
}
Verify 'Lion ends on foot' { param($f,$r) Set-LionEnd $f $r } $true
Verify 'Lion stale final pair' { param($f,$r) Set-LionEnd $f $r; $f.holder.party.ride.steps[3].state.pairs=$f.holder.party.final.pairs }
Verify 'Lion stale controls' { param($f,$r) Set-LionEnd $f $r; $r.facts=(Owner A $riding).facts }
Verify 'Lion stale game state' { param($f,$r) Set-LionEnd $f $r; $f.game.relationshipState='Mounted' }
Verify 'reordered controls' { param($f,$r) [array]::Reverse($r.facts) } $true
foreach ($kind in $riding) {
    Verify "missing $kind" { param($f,$r) $r.facts = @($r.facts | Where-Object kind -CNE $kind) }
    Verify "wrong $kind identity" { param($f,$r) ($r.facts | Where-Object kind -CEQ $kind).guid = 'a' * 32 }
}
Verify 'extra riding control' { param($f,$r) $r.facts += Lease MountCompanion }
Verify 'repeated helper in place of another' { param($f,$r) $r.facts[1] = $r.facts[2] }
Verify 'helper on another owner' { param($f) $f.holder.controlOwners[1].facts += Lease RiderPrimary }
Verify 'ability on bystander' { param($f) $f.holder.controlOwners[3].facts += Lease MountState }
Verify 'duplicate owner' { param($f) $f.holder.controlOwners[1].unit = 'C' }
Verify 'missing owner' { param($f) $f.holder.controlOwners = $f.holder.controlOwners[0,1,3] }
Verify 'wrong rider' { param($f) $f.holder.party.final.pairs[0].rider = 'B' }
Verify 'paired controls off' { param($f) $f.game.shippedPairedActivationEnabled = $false }
Verify 'movement off' { param($f) $f.game.movementExperimentEnabled = $false }
# A retained identity at finish is legitimate only for the same finalized turn.
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Verify-Terminal([string]$Name, [scriptblock]$Change, [bool]$Accept = $false) {
    $g = [pscustomobject]@{scenario='cavalier-own-cold';runId='cav08-own-cold-10';relationshipState='Mounted'
        currentGameMode='Pause';pairedActivationPresent=$true;pairedPartnerContextPresent=$false}
    $pair = [pscustomobject]@{rider='r';mount='m';id='a'*32;generation=1}
    $p = [pscustomobject]@{final=[pscustomobject]@{inCombat=$true;turnBased=$true;pairs=@($pair)}
        endedPair=@('r','m',14,$true,$true);finishPair=@('r','m',14,$true,$true)
        endedPairKey=@($pair.id,1,'turn-14');finishPairKey=@($pair.id,1,'turn-14')}
    & $Change $g $p
    $ok=$true
    try { Assert-KmcOwnFinalActivation $g $p } catch { $ok=$false; if ($Accept) {throw} }
    if ($ok -ne $Accept) {throw "FAIL retained identity $Name"}
    $script:passed++
    "PASS retained identity $Name"
}
Verify-Terminal 'same finalized activation' {} $true
Verify-Terminal 'older observation' {param($g,$p) $p.PSObject.Properties.Remove('finishPair')}
Verify-Terminal 'other identity' {param($g,$p) $p.finishPairKey[2]='other'}
Verify-Terminal 'other generation' {param($g,$p) $p.finishPairKey[1]=2}
Verify-Terminal 'wrong pair' {param($g,$p) $p.finishPairKey[0]='b'*32}
Verify-Terminal 'wrong rider' {param($g,$p) $p.finishPair[0]='other'}
Verify-Terminal 'wrong mount' {param($g,$p) $p.finishPair[1]='other'}
Verify-Terminal 'next sequence' {param($g,$p) $p.finishPair[2]=15}
Verify-Terminal 'string sequence' {param($g,$p) $p.finishPair[2]='14'}
Verify-Terminal 'active' {param($g,$p) $p.finishPair[3]=$false}
Verify-Terminal 'string flag' {param($g,$p) $p.finishPair[3]='True'}
Verify-Terminal 'live context' {param($g,$p) $p.finishPair[4]=$false}
Verify-Terminal 'outer partner' {param($g,$p) $g.pairedPartnerContextPresent=$true}
Verify-Terminal 'unpaused' {param($g,$p) $g.currentGameMode='Default'}
Verify-Terminal 'real-time' {param($g,$p) $g.runId='cav08-own-cold-09'}
Verify-Terminal 'different scenario' {param($g,$p) $g.scenario='cavalier-plan'}
Verify-Terminal 'out of combat' {param($g,$p) $p.final.inCombat=$false}
Verify-Terminal 'mode' {param($g,$p) $p.final.turnBased=$false}
"CAVALIER OWN LEASES PASS=$script:passed FAIL=0"
