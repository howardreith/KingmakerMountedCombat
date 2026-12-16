# Explicit, case-sensitive attempt sets. Old evidence shapes stay tied to their original IDs.
function Get-KmcStrikeAttempts([string]$Kind) {
    $ranger=@('cav02-strike-ranger-01','cav02-strike-ranger-02','cav02-strike-ranger-03','cav02-strike-ranger-04','cav02-strike-ranger-05','cav02-strike-ranger-06')
    $save=@('cav02-strike-save-01','cav02-strike-save-02','cav02-strike-save-03','cav02-strike-save-04')
    $cold=@('cav02-strike-cold-01','cav02-strike-cold-02','cav02-strike-cold-03','cav02-strike-cold-04')
    switch -CaseSensitive ($Kind) {
        Ranger {return $ranger}
        Registered {return $ranger[1..($ranger.Count-1)]}
        Modern {return $save+$ranger[2..($ranger.Count-1)]+@('cav02-strike-company-01','cav02-strike-miss-01')}
        Equipment {return $ranger[3..($ranger.Count-1)]+@('cav02-strike-company-01')}
        Corridor {return $ranger[4..($ranger.Count-1)]}
        Ground {return $ranger[5]}
        Stable {return @($ranger[5],$save[3],$cold[3])}
        Save {return $save}
        Cold {return $cold}
        Unpaused {return $cold[1..($cold.Count-1)]}
        Clock {return $cold[2..($cold.Count-1)]}
        default {throw 'Unrecognized Charge attempt group.'}
    }
}

function Test-KmcStrikePair([string]$Consumer,[string]$Producer) {
    $index=[array]::IndexOf(@(Get-KmcStrikeAttempts Cold),$Consumer)
    return $index -ge 0 -and $Producer -ceq @(Get-KmcStrikeAttempts Save)[$index]
}
