# Q05. Run the native damage calculation in the offline charge world, then test the full reader on copies.
& {
    $defense = New-KmcPlanSample $kmc 'cav08-plan-capstone-defense-01'
    $gpackets = New-KmcPlanSample $kmc 'cav08-plan-capstone-gpackets-01'
    Accept $defense 'Supreme Charge with and without DR 5/bludgeoning'
    Accept $gpackets 'Sword Gendarme with a failed and a confirmed threat, precision and fire'
    foreach ($fault in @('defense','missing-dr','charge-guarded reduction'),@('defense','mastery-none','charge-plain lacks the damage'),
        @('gpackets','mastery-twice','charge-unconfirmed lacks the damage'),@('gpackets','other-capstone','charge-unconfirmed weapon multiplier'),
        @('gpackets','double-fire','charge-unconfirmed lacks the declared damage die of rider')) {
        $json = New-KmcPlanSample $kmc "cav08-plan-capstone-$($fault[0])-01" $fault[1]
        Refused (Read-Sample $json $null) $fault[2] "Q05 $($fault[0]) in the world '$($fault[1])'"
    }
    Refuse $defense 'DR on the guarded target' 'five less damage without the target feature' {
        param($p) (Row $p 'spawn-guarded').result.target.features = @()
    }
    Refuse $defense 'injected DR' 'a substituted defense' {
        param($p) (Row $p 'spawn-guarded').result.injected.facts = @('ced0f4e5d02d5914a9f9ff74acacf26d')
    }
    # Transfer one point to another packet. The delivery, before/after totals and actual HP still agree.
    foreach ($other in 'precision','fire') {
        Refuse $defense 'charge-guarded reduction on' "DR charged partly to $other" {
            param($p)
            $chunks = (At $p 'charge-guarded' 'calc').chunks
            $weapon = @($chunks | Where-Object weapon)[0]
            $wrong = @($chunks | Where-Object { if ($other -ceq 'precision') { $_.precision } else { $_.type -ceq 'Fire' } })[0]
            $weapon.reduction--; $weapon.after++; $wrong.reduction++; $wrong.after--
        }
    }
    Refuse $defense 'charge-guarded ignores DR' 'a slashing longsword that ignores reduction' {
        param($p) @((At $p 'charge-guarded' 'calc').chunks | Where-Object weapon)[0].ignores = $true
    }
    Refuse $gpackets 'capstone is' 'a Gendarme with both capstones' {
        param($p) $p.actors.rider.sheet.features += 'CavalierSupremeChargeFeature:b335539a1d8c907e2f693e48f661438f:1'
    }
    Refuse $gpackets 'charge-unconfirmed threat' 'a failed threat recorded as an ordinary hit' {
        param($p) (At $p 'charge-unconfirmed' 'roll').threat = $false
    }
    Refuse $gpackets 'charge-unconfirmed confirmation' 'a failed threat that confirms' {
        param($p) (At $p 'charge-unconfirmed' 'roll').confirmed = $true
    }
    Refuse $gpackets 'charge-unconfirmed deals damage nothing prepared' 'a bonus die before confirmation' {
        param($p)
        $extra = @((At $p 'charge-confirmed' 'calc').chunks | Where-Object { !$_.weapon -and !$_.precision -and $_.type -ceq 'Physical' })[0]
        (At $p 'charge-unconfirmed' 'calc').chunks += $extra
    }
    Refuse $gpackets 'charge-confirmed lacks the damage 1d8+0 Physical' 'a critical without the extra die' {
        param($p) $calc = At $p 'charge-confirmed' 'calc'; $calc.chunks = @($calc.chunks | Where-Object { $_.weapon -or $_.precision -or $_.type -ceq 'Fire' })
    }
    Refuse $gpackets 'charge-confirmed lacks the damage 1d8+0 Physical' 'a critical extra die with another flat bonus' {
        param($p) $extra = Grow $p 'charge-confirmed' { !$_.weapon -and !$_.precision -and $_.type -ceq 'Physical' } 6
        $extra.rolled += 6; $extra.bonus += 6
    }
    Refuse $gpackets 'charge-unconfirmed multiplies damage beside the weapon' 'tripled precision' {
        param($p) @((At $p 'charge-unconfirmed' 'calc').chunks | Where-Object precision)[0].critical = 3
    }
    Refuse $gpackets 'charge-confirmed multiplies damage beside the weapon' 'quadrupled energy' {
        param($p) @((At $p 'charge-confirmed' 'calc').chunks | Where-Object type -ceq 'Fire')[0].critical = 4
    }
    Refuse $gpackets 'charge-unconfirmed weapon damage' 'a second prepared fire die' {
        param($p) (At $p 'charge-unconfirmed' 'roll').prepared[1][0] = '2d6'
    }
    Refuse $gpackets 'charge-confirmed asked for a save or caused a condition' 'a Will save after Transfixing Charge' {
        param($p) $p.events += [pscustomobject]@{ k='save'; step='charge-confirmed'; by='t-confirmed'; type='Will' }
    }
    Refuse $gpackets 'charge-confirmed asked for a save or caused a condition' 'a stunned foe after Transfixing Charge' {
        param($p) @((Row $p 'charge-confirmed').after | Where-Object unit -ceq 't-confirmed')[0].conditions += 'Stunned'
    }
}
