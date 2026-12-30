# What the plans of a mount's own Pounce in its rider's charge share (cavalier-plans/pounce-*.json and chosen-pounce.json). The generic reader has already
# bound every blow to the mount's one command, its payment, its target and the one +2 (Assert-KmcPlanFollowThrough); these say how many of which kind, and when.
$script:PounceSmilodon = 'Bite,Claw,Claw,Claw,Claw'; $script:PounceElk = 'Gore,Hoof,Hoof'
function Get-PounceSwings($Run, [string]$Step, [string]$By) { return @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = $By } | Where-Object { -not $_.opportunity } | Sort-Object n) }
# Not the weapon's category: the game calls a Hoof by another one.
function Get-PounceKinds($Swings) { return (@(foreach ($a in $Swings) { if (([string]$a.weapon).Split(':')[0] -cnotmatch 'Bite|Claw|Gore|Hoof') { throw "Unknown natural weapon $($a.weapon)." }; $Matches[0] }) | Sort-Object) -join ',' }
# The plan of the mount's strike as the game made it when that strike began.
function Get-PouncePlan($Run, [string]$Step) {
    $order = (Get-KmcPlanRow $Run $Step).result.alsoOrder
    $plan = Get-KmcPlanStrikePlan @(Get-KmcPlanEvents $Run $Step 'command' @{ phase = 'act' } | Where-Object { $_.command -eq $order }) $Step ([string]@($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].target)
    if ($null -eq $plan) { throw "$Step does not show the plan of the mount's strike." }; return $plan
}
# One charge: the rider's blows, the mount's by kind, beside him or after him, and a foe that lives.
function Assert-PounceCharge($Run, [string]$Step, [string]$Kinds, [bool]$Pounce, [bool]$Together, [int]$Rider = 1) {
    $row = Get-KmcPlanRow $Run $Step; $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]
    Assert-KmcPlanEqual $row.result.admissions 1 "$Step mounted charges"
    Assert-KmcPlanEqual (Get-PounceSwings $Run $Step 'rider').Count $Rider "$Step rider's blows"
    Assert-KmcPlanEqual (Get-PounceKinds (Get-PounceSwings $Run $Step 'riderMount')) $Kinds "$Step mount's blows"
    Assert-KmcPlanEqual (Get-PouncePlan $Run $Step).pounce $Pounce "$Step Pounce when the mount's strike began"
    Assert-KmcPlanEqual $row.result.follow.together $Together "$Step struck beside the rider"
    Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step ([string]$want.target)).life 'Conscious' "$Step foe"
    if (-not $Together) { Assert-PounceCooling $Run $Step }
}
# The delayed path was needed: when the rider's strike began the mount still owed the end of a Standard action it had really paid.
function Assert-PounceCooling($Run, [string]$Step) {
    $order = (Get-KmcPlanRow $Run $Step).result.order; $began = @(Get-KmcPlanEvents $Run $Step 'command' @{ phase = 'act' } | Where-Object { $_.command -eq $order })[0]
    $struck = [double]$began.t - [double]$began.attackAge
    $paid = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.unit -ceq 'riderMount' -and $_.n -lt $began.n -and $_.free -eq $false -and $null -ne (Get-KmcPlanField $_ 'paid') -and [double]@($_.paid)[0] -gt 0 } | Sort-Object n)
    if ($paid.Count -eq 0) { throw "Before $Step the mount had paid for nothing." }
    $free = [double]$paid[-1].t + [double]@($paid[-1].paid)[0]
    if ($struck -ge $free) { throw "At the rider's strike in $Step the mount was free again since $($struck - $free) s." }
}
# Everything a charge gave is over: the mount's ordinary blow has nothing of it.
function Assert-PounceOrdinary($Run, [string[]]$Steps, [string]$Target) {
    $blows = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $Steps -ccontains [string]$_.step -and $_.by -ceq 'riderMount' -and -not $_.opportunity })
    if ($blows.Count -lt 1) { throw 'The mount made no ordinary attack.' }
    foreach ($a in $blows) {
        $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll }); if ($a.to -cne $Target -or $a.charge -ne $false -or $roll.Count -ne 1 -or $roll[0].charge -ne $false -or @(Get-KmcPlanChargeRows $roll[0].sources).Count) { throw 'The mount''s ordinary attack still has something of the charge.' }
        if (@($Run.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $a.order -and $null -ne (Get-KmcPlanField $_ 'plan') }).Count) { throw 'The mount''s ordinary attack was planned as a charge.' }
    }
    return $blows
}
