param($Run)
# Every design the merchants have, one after the other on one Horse (BardingSuits.cs): what it costs, what it does and says, and what it brings back. The designs are the plan's own; the numbers are written here
# and in BardingChecks.ps1 and not taken from the product.
. (Join-Path $PSScriptRoot 'BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
# The check before the mod is removed names every suit of the party by its name, and who wears it, and nothing else.
function Found($Look, [string]$What) { Same (@($Look.suits | Where-Object { $_ } | ForEach-Object { "party inventory [inventory] holds $($KmcSuits[([string]$_.item -split ':')[-1]][0])$(if ($_.worn) { ', worn by Horse' })" } | Sort-Object) -join '; ') (@($Look.guarded | Where-Object { $_ } | Sort-Object) -join '; ') "$What, what the check before a removal finds" }
# By what a suit gives without magic: what it takes from armor checks, and from the speed of a Horse.
$kinds = @{ 2 = @(0, 0); 3 = @(-1, 0); 4 = @(-2, 0); 6 = @(-4, -15); 9 = @(-6, -15) }
$names = @($Run.plan.steps | Where-Object { [string]$_.id -clike 'wear-*' } | ForEach-Object { ([string]$_.id).Substring(5) }); $whole = @($KmcSuits.Keys | Where-Object { $KmcSuits[$_][0] -clike '*Barding*' -and $(if ($Run.plan.name -ceq 'barding-tiers-light') { $KmcSuitArmor[$_] -lt 6 } else { $KmcSuitArmor[$_] -ge 6 }) })
Same (@($whole | Sort-Object) -join ',') (@($names | ForEach-Object { Declared $Run "wear-$_" 'item' } | Sort-Object) -join ',') 'the designs of the plan'
Unbroken $Run @{}; $bare = (Bard 'bare').after
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'barding' })) { Found (Bard $step.id).before "$($step.id), before"; Found (Bard $step.id).after $step.id }
Case 'each design is bought for its price' { foreach ($n in $names) { $suit = $KmcSuits[(Declared $Run "buy-$n" 'item')]; Traded (Bard "buy-$n") $suit[1] $true; Same $suit[0] (Bard "buy-$n").name "$n, its name" } }
Case 'each goes on with the numbers, the magic and the words of its tier' {
    $worn = ''; $wears = ''
    foreach ($n in $names) {
        $guid = Declared $Run "wear-$n" 'item'; $suit = $KmcSuits[$guid]; $base = $KmcSuitArmor[$guid]; $gives = $base + $suit[3]; $check = [Math]::Min(0, $kinds[$base][0] + $(if ($suit[3]) { 1 } else { 0 })); $r = Bard "wear-$n"; $a = $r.after
        $mine = Brought (Bard "buy-$n"); Moved $r $suit[0] $mine $worn ([string]$gives); if ($wears) { Asked $r $KmcSuits[$wears][0] $suit[0] 'Horse' } else { Offered $r $suit[0] $suit[0] }; $worn = $mine; $wears = $guid
        Same ([int]$bare.ac + $gives) $a.ac "$($suit[0]), armor class"; Same ([int]$bare.flatFooted + $gives) $a.flatFooted "$($suit[0]), flat-footed"; Same $bare.touch $a.touch "$($suit[0]), touch"; Same 'Horse' $r.animal "$($suit[0]), who wears it"; Same ([int]$bare.defense.blow + $gives) $a.defense.blow "$($suit[0]), a blow"; Same $bare.defense.touch $a.defense.touch "$($suit[0]), a touch"; Same $bare.defense.brilliant $a.defense.brilliant "$($suit[0]), a brilliant weapon"; Same ([int]$bare.speed + $kinds[$base][1]) $a.speed "$($suit[0]), speed"
        foreach ($k in 'mobility','athletics','stealth') { Same ([int]$bare.$k + $check) $a.$k "$($suit[0]), $k" }; Same (Attacks $bare) (Attacks $a) "$($suit[0]), attacks"; Same $KmcMagic[$suit[3]] (Magic $a.worn) "$($suit[0]), its magic"; Same '' (@($a.gifts) -join ',') "$($suit[0]), a gift"
        "    $($suit[0]): armor class $($bare.ac) to $($a.ac), speed $($a.speed), checks $check, $($suit[1]) gold"
    }
}
Case 'each is sold back for a quarter of its price' { foreach ($n in $names) { $guid = Declared $Run "sell-$n" 'item'; Same (Declared $Run "buy-$n" 'item') $guid "$n, what is sold"; Traded (Bard "sell-$n") ([int][Math]::Floor($KmcSuits[$guid][1] / 4)) $false; Same (Brought (Bard "buy-$n")) ([string](Bard "sell-$n").thing) "$n, the very piece" } }
Case 'nothing is left on the Horse and nothing of it in the bags' { Moved (Bard 'off') 'taking the last one off' '' ([string](Bard 'off').before.worn.id) ''; $end = (Bard 'end').after; Same (Numbers $bare) (Numbers $end) 'the bare Horse'; Same 0 @($end.suits | Where-Object { $null -ne $_ }).Count 'suits in the bags'; Accounted $Run }
