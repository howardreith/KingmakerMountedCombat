param($Run)
# Sprint 04C (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). As supreme-l20, with M one step higher and, on a confirmed critical only, one more
# unmultiplied roll of the weapon's dice without its bonus.
function Hit([string]$Step, [int]$Factor, [bool]$Confirmed, [int]$Chunks = 2) {
    $s = Get-KmcPlanStrike $Run $Step
    Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual $s.roll.confirmed $Confirmed "$Step confirmation"
    Assert-KmcPlanFactor $s $Factor $Step $Chunks
    $own = @($s.chunks | Where-Object { $_.weapon })[0]
    $extra = @($s.chunks | Where-Object { -not $_.weapon -and $_.type -ceq 'Physical' -and -not $_.precision })
    Assert-KmcPlanEqual $extra.Count ([int]$Confirmed) "$Step extra weapon dice"
    foreach ($chunk in $extra) { Assert-KmcPlanEqual $chunk.dice $own.dice "$Step extra dice"; Assert-KmcPlanEqual $chunk.bonus 0 "$Step extra bonus" }
    return $s
}
Case 'C04C-1 the Gendarme path holds its own capstone and no Tactician' {
    foreach ($sheet in $Run.actors.rider.sheet,(Get-KmcPlanRow $Run 'level-20').result.sheet) {
        Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' 'archetype'
        $all = @($sheet.features) + @($sheet.abilities)
        if (@($all | Where-Object { [string]$_ -clike 'Cavalier*Tactician*' -or [string]$_ -clike 'CavalierSupremeCharge*' }).Count) { throw 'A base-path feature remains.' }
        Assert-KmcPlanEqual @($all | Where-Object { [string]$_ -clike 'CavalierTransfixingChargeFeature:*' }).Count ([int]($sheet.level -eq 20)) 'capstone'
    }
}
Case 'C04C-3 level 19 multiplies nothing' { [void](Hit 'charge-nineteen' 1 $false) }
Case 'C04C-3 a hit triples the weapon''s own damage' { [void](Hit 'charge-hit' 3 $false) }
Case 'C04C-3 a confirmed critical multiplies it by 4 and rolls the weapon dice once more' { $s = Hit 'charge-critical' 4 $true 3; Assert-KmcPlanEqual $s.weapon.multiplier 2 'weapon multiplier' }
Case 'C04C-3 an unconfirmed threat stays at 3' { $s = Hit 'charge-unconfirmed' 3 $false; Assert-KmcPlanEqual $s.roll.threat $true 'threat' }
Case 'C04C-3 a miss deals nothing' { $s = Get-KmcPlanStrike $Run 'charge-miss'; Assert-KmcPlanEqual $s.roll.hit $false 'hit'; if (@(Get-KmcPlanEvents $Run 'charge-miss' 'deal').Count) { throw 'A miss dealt damage.' } }
Case 'C04C-3 critical immunity stays at 3 with no extra dice' { $s = Hit 'charge-immune' 3 $false; Assert-KmcPlanEqual $s.roll.immuneCritical $true 'immunity' }
Case 'C04C-3 precision and energy apply once' {
    $s = Hit 'charge-mixed' 3 $false 3
    $precision = @($s.chunks | Where-Object { $_.precision })
    Assert-KmcPlanEqual $precision.Count 1 'precision chunks'; Assert-KmcPlanEqual $precision[0].before 4 'precision damage'; Assert-KmcPlanEqual @($s.chunks | Where-Object { $_.type -ceq 'Fire' })[0].before 3 'fire damage'
}
Case 'C04C-3 a longspear hit quadruples' { $s = Hit 'charge-spearhit' 4 $false; Assert-KmcPlanTrue ([string]$s.weapon.weapon -clike 'Longspear*') 'The weapon is not a longspear.' }
Case 'C04C-3 a longspear critical multiplies by 6 and rolls the weapon dice once more' { $s = Hit 'charge-spearcritical' 6 $true 3; Assert-KmcPlanEqual $s.weapon.multiplier 3 'weapon multiplier' }
Case 'C04C-3 no strike stuns, staggers or asks for a save' {
    if (@($Run.events | Where-Object { $_.k -ceq 'save' -and [string]$_.step -clike 'charge-*' }).Count) { throw 'A charge asked for a save.' }
    if (@($Run.events | Where-Object { $_.k -ceq 'buff+' -and (Get-KmcPlanGuid $_.buff) -cin @('09d39b38bb7c6014394b6daced9bacd3','df3950af5a783bd4d91ab73eb8fa0fd3') }).Count) { throw 'A charge stunned or staggered.' }
}
