[CmdletBinding()]
param([scriptblock]$ObserveStrike,[scriptblock]$ObserveSequence,[switch]$CheckReader)
# Offline test adapter only. Test doubles exercise this reader, never count as a game observation.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$cases=Join-Path $PSScriptRoot 'CavalierStrikeCases.ps1'
$canonical=[IO.File]::ReadAllText($cases).Replace([string][char]13,'')
$sha=[Security.Cryptography.SHA256]::Create()
try { $pin=[BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($canonical))).Replace('-','') }
finally { $sha.Dispose() }
if ($pin -ne 'f191816b31a0500144c44946abd7472356318df08e9830e575559cca1f0622ee') { throw 'Charge case inventory changed.' }
. $cases
$values=@('stockAttack','extraAttack','chargeAc','extraConfirmation','extraDamage','extraMultiplier',
    'challengeAcFromMark','challengeAcFromBystander','chargeAcAfterExpiry','extraAfterStrike')
function Assert-Delta($Actual,$Expected,$Label) {
    if (($Actual -isnot [int] -and $Actual -isnot [long]) -or $Actual -ne $Expected) {throw "Different $Label."}
}
function Assert-StrikeResult($Row,$Result) {
    if ($Result -is [array] -or $Result.key -cne $Row.key) {throw 'Wrong strike coordinate.'}
    foreach ($key in $values) { Assert-Delta $Result.$key $Row.$key $key }
    # After handoff the stock armor decision survives the eligible roll until native expiry.
    Assert-Delta $Result.acAfterDelivery $Row.chargeAc 'handoff armor'
    Assert-Delta $Result.attackAfterExpiry 0 'expired roll'
    Assert-Delta $Result.horseExtra 0 'Horse bonus'
    Assert-Delta $Result.previewExtra 0 'preview bonus'
    Assert-Delta $Result.secondContribution 0 'duplicate contribution'
}
function Assert-StrikeSequence($Row,$Result) {
    if ($Result -is [array] -or $Result.key -cne $Row.key -or $Result.deltas -isnot [array] -or $Result.deltas.Count -ne 4) {
        throw 'Wrong sequence coordinate or sample count.'
    }
    for ($n=0;$n -lt 4;$n++) { Assert-Delta $Result.deltas[$n] $Row.expected[$n] "roll $n" }
    if ($Result.heldAfterFirstEvent -isnot [bool] -or $Result.heldAfterFirstEvent -ne $Row.survives) {throw 'Incorrect pending state.'}
}
function Require-Rejection([scriptblock]$Check) {
    try { & $Check } catch { return }
    throw 'The charge test adapter admitted a mutation.'
}
if ($CheckReader -and ($ObserveStrike -or $ObserveSequence)) {throw 'Choose either test doubles or supplied observers.'}
if (!$CheckReader -and (!$ObserveStrike -or !$ObserveSequence)) {throw 'Supply both real observers or explicitly select -CheckReader.'}
$baseline=@(Get-CavalierStrikeCases)
$orders=@(Get-CavalierStrikeOrderCases)
if ($baseline.Count -ne 144 -or $orders.Count -ne 28 -or @(@($baseline.key)+@($orders.key)|Sort-Object -Unique).Count -ne 172) {
    throw 'Incomplete or repeated charge vector.'
}
$rejections=0
foreach ($row in $baseline) {
    if ($CheckReader) {
        $result=@{key=$row.key;acAfterDelivery=$row.chargeAc;attackAfterExpiry=0;horseExtra=0;previewExtra=0;secondContribution=0}
        foreach ($field in $values) { $result[$field]=$row.$field }
        foreach ($field in @($result.Keys)) {
            $bad=$result.Clone()
            if ($field -ceq 'key') { $bad.key='unrelated' } else { $bad[$field]+=2 }
            Require-Rejection { Assert-StrikeResult $row $bad }
            $rejections++
        }
        $bad=$result.Clone(); $bad.extraAttack=[string]$bad.extraAttack
        Require-Rejection { Assert-StrikeResult $row $bad }
        $rejections++
    } else {
        $inputRow=$row | Select-Object key,mode,shape,level,mounted,paidChallenge,outcome
        $result=& $ObserveStrike $inputRow
    }
    Assert-StrikeResult $row $result
}
foreach ($row in $orders) {
    if ($CheckReader) {
        $result=@{key=$row.key;deltas=$row.expected.Clone();heldAfterFirstEvent=$row.survives}
        foreach ($n in 0..3) {
            $bad=$result.Clone(); $bad.deltas=$result.deltas.Clone(); $bad.deltas[$n]+=2
            Require-Rejection { Assert-StrikeSequence $row $bad }
            $rejections++
        }
        $bad=$result.Clone(); $bad.heldAfterFirstEvent=!$row.survives
        Require-Rejection { Assert-StrikeSequence $row $bad }
        $bad=$result.Clone(); $bad.deltas=@(0,2,0)
        Require-Rejection { Assert-StrikeSequence $row $bad }
        $rejections+=2
    } else {
        $result=& $ObserveSequence $row.key
    }
    Assert-StrikeSequence $row $result
}
if ($CheckReader) {
    "PASS charge reader self-test only. 144 modifier vectors, 28 sequences and $rejections mutations. No product or native result."
} else {
    'PASS supplied offline observers against 172 expectations. No native qualification.'
}
