param($Run)
# Sprint 04C (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). As supreme-l20, with M one step higher and, on a confirmed critical only, one more
# real and unmultiplied roll of the weapon's dice without any bonus; no save and no condition.
function Hit([string]$Step, [int]$Factor, [bool]$Confirmed, [bool]$Charge = $true) {
    $s = Get-KmcPlanStrike $Run $Step -Charge $Charge
    Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual $s.roll.confirmed $Confirmed "$Step confirmation"
    Assert-KmcPlanFactor $s $Factor $Step -Sneak 1 -Extra ([int]($Confirmed -and $Charge)) -Added $(if ($Charge) { Get-KmcPlanMastery $Run $Step } else { 0 })
    Assert-KmcPlanEqual ((@($s.roll.prepared) | ForEach-Object { "$($_[0]) $($_[2])" }) -join ', ') '1d8 Physical, 1d6 Fire' "$Step weapon damage"
    Assert-KmcPlanEqual @($s.chunks | Where-Object { $_.type -ceq 'Fire' })[0].before 3 "$Step fire"; Assert-KmcPlanEqual @($s.chunks | Where-Object { $_.precision })[0].before 4 "$Step precision"
    return $s
}
Case 'C04C-1 the Gendarme path holds Transfixing Charge alone, from level 20, and no Tactician' {
    foreach ($sheet in $Run.actors.rider.sheet,(Get-KmcPlanRow $Run 'level-20').result.sheet) {
        Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' 'archetype'
        $all = @($sheet.features) + @($sheet.abilities)
        if (@($all | Where-Object { [string]$_ -clike 'Cavalier*Tactician*' -or [string]$_ -clike 'CavalierSupremeCharge*' }).Count) { throw 'A base-path feature remains.' }
        # A pool can outlive the feature that brought it, also when it is empty.
        if (@($sheet.resources | Where-Object { [string]$_ -clike '*:6fcc16a6de4db5a16f804dfad3dcc7d8:*' }).Count) { throw "The Tactician pool remains at $($sheet.level)." }
        if (@($sheet.resources).Count -eq 0) { throw "No resource was recorded at $($sheet.level)." }
        Assert-KmcPlanEqual @($all | Where-Object { [string]$_ -clike 'CavalierTransfixingChargeFeature:*' }).Count ([int]($sheet.level -eq 20)) 'capstone'
    }
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'level-20').result.sheet.level 20 'level'
}
Case 'C04C-3 level 19 multiplies nothing' { Assert-KmcPlanEqual $Run.actors.rider.sheet.level 19 'level'; [void](Hit 'charge-nineteen' 1 $false) }
Case 'C04C-3 a hit triples the weapon''s own damage, precision and energy once' { [void](Hit 'charge-hit' 3 $false) }
Case 'C04C-3 a confirmed critical multiplies it by 4 and rolls the weapon dice once more' { $s = Hit 'charge-critical' 4 $true; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier' }
Case 'C04C-3 an unconfirmed threat stays at 3' { $s = Hit 'charge-unconfirmed' 3 $false; Assert-KmcPlanEqual $s.roll.threat $true 'threat' }
Case 'C04C-3 a miss deals nothing' { foreach ($step in 'charge-miss','charge-spearmiss') { $s = Get-KmcPlanStrike $Run $step; Assert-KmcPlanEqual $s.roll.hit $false "$step hit"; if (@(Get-KmcPlanEvents $Run $step 'deal' @{ by = 'rider' }).Count) { throw "The miss of $step dealt damage." } } }
Case 'C04C-3 critical immunity stays at 3 with no extra dice' { $s = Hit 'charge-immune' 3 $false; Assert-KmcPlanEqual $s.roll.immuneCritical $true 'immunity'; Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.d20) 20 'die' }
Case 'C04C-3 a longspear hit quadruples' { $s = Hit 'charge-spearhit' 4 $false; Assert-KmcPlanTrue ([string]$s.weapon.weapon -clike 'Longspear*') 'The weapon is not a longspear.' }
Case 'C04C-3 a longspear critical multiplies by 6 and rolls the weapon dice once more' { $s = Hit 'charge-spearcritical' 6 $true; Assert-KmcPlanEqual $s.roll.multiplier 3 'weapon multiplier' }
Case 'C04C-3 no strike stuns, staggers or asks for a save' {
    foreach ($step in @($Run.steps | Where-Object { $_.do -cin @('charge','attack') })) {
        if (@(Get-KmcPlanEvents $Run $step.id 'save').Count) { throw "$($step.id) asked for a save." }
        if (@(Get-KmcPlanEvents $Run $step.id 'buff+' | Where-Object { (Get-KmcPlanGuid $_.buff) -cin @('09d39b38bb7c6014394b6daced9bacd3','df3950af5a783bd4d91ab73eb8fa0fd3') }).Count -or
            @(Get-KmcPlanEvents $Run $step.id 'cond' | Where-Object { $_.condition -cin @('Stunned','Staggered') }).Count -or @($step.after | Where-Object { @($_.conditions | Where-Object { $_ -cin @('Stunned','Staggered') }).Count }).Count) { throw "$($step.id) stunned or staggered." }
    }
}
Case 'C04C-3 an ordinary critical of the same rider is the native one' { $s = Hit 'strike-ordinary' 2 $true $false; Assert-KmcPlanEqual $s.roll.multiplier 2 'weapon multiplier' }
