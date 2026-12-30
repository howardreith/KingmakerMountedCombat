param($Run)
# The charged foe falls, or another reaction comes, in the middle of a charge with Pounce. The generic reader holds the declared change to its moment.
. (Join-Path $PSScriptRoot '../MountedPounceChecks.ps1')
# Nobody but the charged foe is struck by the pair in this step, reactions aside, and the second foe stood in the mount's reach.
function Assert-OnlyCharged([string]$Step, [string]$Foe) {
    $stray = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $Step -and $_.by -cin 'rider','riderMount' -and -not $_.opportunity -and $_.to -cne $Foe })
    if ($stray.Count) { throw "$($stray[0].by) struck $($stray[0].to) in $Step." }
}
# Whether the mount reached the second foe where the charge ended, or in the moment of the declared change.
function Assert-SecondReached([string]$Step, [bool]$Reached) {
    $second = if ($Step -cin 'cut','fell-alone','reaction') { 't-f' } else { 't-b' }
    $result = (Get-KmcPlanRow $Run $Step).result; $rows = if ($null -ne (Get-KmcPlanField $result 'meanwhile')) { $result.meanwhile.others } else { $result.follow.others }
    Assert-KmcPlanEqual (Test-KmcPlanReached $rows $second) $Reached "$Step the mount reaches the second foe"
}
Case 'beside a second foe the Smilodon bites once and claws four times, all at the charged one' {
    Assert-PounceCharge $Run 'joint' $PounceSmilodon $true $true; Assert-OnlyCharged 'joint' 't-a'; Assert-SecondReached 'joint' $true
}
Case 'when the charged foe falls before the mount''s first blow, its late attack is one ordinary bite at the second foe' {
    $blow = @(Get-PounceSwings $Run 'fell-first' 'riderMount'); Assert-KmcPlanEqual (Get-PounceKinds $blow) 'Bite' 'the late attack'; Assert-KmcPlanEqual $blow[0].to 't-b' 'its target'; Assert-SecondReached 'fell-first' $true
    Assert-PounceCooling $Run 'fell-first'; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'fell-first' 't-a').life 'Dead' 'the charged foe'
}
Case 'a late Pounce of the Smilodon is the same one paid full attack' { Assert-PounceCharge $Run 'late' $PounceSmilodon $true $false; Assert-OnlyCharged 'late' 't-c' }
Case 'when the charged foe falls after three blows, the other claws are lost: none goes to the second foe' {
    Assert-KmcPlanEqual (Get-PouncePlan $Run 'cut').count 5 'planned blows'; Assert-OnlyCharged 'cut' 't-d'; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'cut' 't-d').life 'Dead' 'the charged foe'
    Assert-SecondReached 'cut' $true
}
Case 'with no other foe in reach the mount makes no attack and pays nothing' {
    Assert-PounceCooling $Run 'fell-alone'; Assert-SecondReached 'fell-alone' $false; Assert-KmcPlanEqual @(Get-PounceSwings $Run 'fell-alone' 'riderMount').Count 0 'the mount''s blows'
    if (@(Get-KmcPlanEvents $Run 'fell-alone' 'command' @{ unit = 'riderMount' } | Where-Object { $_.type -cin 'MountedPairAttackCommand','UnitAttack' }).Count) { throw 'The mount began an attack.' }
}
Case 'a reaction in the middle of the Pounce has nothing of the charge and takes nothing from it' {
    Assert-PounceCharge $Run 'reaction' $PounceSmilodon $true $true; Assert-OnlyCharged 'reaction' 't-g'
    Assert-SecondReached 'reaction' $true; Assert-PounceReaction $Run 'reaction'
}
