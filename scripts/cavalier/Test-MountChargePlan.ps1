# Dot-sourced by Test-CavalierPlan.ps1, whose helpers it uses: the mount's own part in a mounted charge (owner, 25 December 2026) in the plan charge-tb
# played offline with the product's own service, then worlds with one defect and records altered in one way.
$charging = New-KmcPlanSample $kmc 'cav08-plan-charge-tb-01'; Accept $charging 'charge-tb with a mount that charges'; $effect = 'ChargeBuff:f36da144a379d534cad8e21667079066'
function Roll($Plan, [string]$Step, [string]$By) { return @($Plan.events | Where-Object { $_.k -ceq 'roll' -and $_.step -ceq $Step -and $_.by -ceq $By })[0] }
function Term([int]$Value, [string]$Of = $effect) { return [pscustomobject]@{ v = $Value; s = $Of } }
function Defense($Plan, [string]$Step) { return (Row $Plan $Step).result.follow.defense }
foreach ($case in @(
    @('follow-uncharged','lacks an order for riderMount','the mount''s strike is no charge attack'),
    @('mount-bonus-lost','lacks an order for riderMount','nothing marks the mount''s strike'),
    @('mount-bonus-lost','charge penalty as '''', not once -2','the mount''s charge costs it nothing'),
    @('mount-own-effect','holds the game''s own charge effect','the mount is given the game''s own charge effect'))) {
    Refused (Read-Sample (New-KmcPlanSample $kmc 'cav08-plan-charge-tb-01' $case[0]) $null) $case[1] "a world where $($case[2])"
}
# Native charge-joint-04 and charge-tb-09: another mod worked out the bonus of each roll once before the roll's own body did, and the mount's +2 was in the
# first one only. The worlds here do the same; one without that mod, a confirmed critical and an attack that a cavalier takes over read alike.
Accept (New-KmcPlanSample $kmc 'cav08-plan-charge-tb-01' 'bonus-once') 'charge-tb where nothing works out the bonus of a roll early'
Accept (New-KmcPlanSample $kmc 'cav08-plan-lion-liege-01' 'bonus-once') 'lion-liege where nothing works out the bonus of a roll early'
foreach ($variant in '','bonus-once') {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans 'charge-tb.json'))); $low = @($plan.steps | Where-Object { $_.id -ceq 'charge-low' })[0]; @($low.dice | Where-Object { $_.unit -ceq 'riderMount' })[0].values = @(20)
    $low.dice = @($low.dice) + [pscustomobject]@{ unit = 'riderMount'; roll = 'confirm'; die = '1d20'; values = @(20) }; $plan.steps = @($plan.steps | Select-Object -First ([array]::IndexOf(@($plan.steps | ForEach-Object { $_.id }), 'charge-low') + 1))
    $r = Roll (ConvertFrom-Json -InputObject ([CavalierChassisProbe]::PlayOrderPlan($kmc, (ConvertTo-Json $plan -Depth 20), $variant))) 'charge-low' 'riderMount'; $terms = @($r.sources | Where-Object { $_.s -ceq $effect } | ForEach-Object { $_.v }) -join ','
    Check ($r.confirmed -and $r.d20 -eq 20 -and $terms -ceq '2' -and $r.charge) "the mount's confirmed critical$(if ($variant) { " ($variant)" }) holds its charge's +2 once: confirmed=$($r.confirmed) terms=$terms bonus=$($r.bonus)"
}
# A mod can let a maneuver take the place of a charge's attack where the game triggers its rule. The mount's strike shows it no charge (each sample
# above asked); a command that is marked would.
$taken = ''; try { $null = New-KmcPlanSample $kmc 'cav08-plan-charge-tb-01' 'mount-marked-command' } catch { $taken = $_.Exception.ToString() }
Check ($taken.Contains('a maneuver took the place of the mount''s strike')) "a mount's command marked as a charge loses its strike to a maneuver: $($taken.Split("`n")[0])"
# Something turns the mount's strike on another creature: neither a charge attack nor its +2 (review of 25 December 2026). The trace refuses such a record.
$rerouted = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans 'charge-tb.json')))
$rerouted.steps = @($rerouted.steps | Select-Object -First ([array]::IndexOf(@($rerouted.steps | ForEach-Object { $_.id }), 'charge-low') + 1)) | ForEach-Object { if ($_.id -ceq 'spawn-low') { $_; [pscustomobject]@{ id = 'spawn-other'; do = 'spawn'; target = 'foe'; as = 't-other'; actor = 'rider'; lane = 11 } } else { $_ } }
$stray = @((ConvertFrom-Json -InputObject ([CavalierChassisProbe]::PlayOrderPlan($kmc, (ConvertTo-Json $rerouted -Depth 20), 'mount-rerouted'))).events | Where-Object { $_.k -ceq 'roll' -and $_.by -ceq 'riderMount' })
Check ($stray.Count -eq 1 -and $stray[0].to -ceq 't-other' -and -not $stray[0].charge -and @($stray[0].sources | Where-Object { $_.s -ceq $effect }).Count -eq 0) "a mount's strike turned on another creature is an ordinary attack: $($stray.Count) to=$($stray[0].to) charge=$($stray[0].charge)"
# An effect from a save: it stays with its mount after a dismount, ends with itself, and one of a charge on foot is never the mount's.
$saved = (ConvertFrom-Json -InputObject ([CavalierChassisProbe]::PlayOrderPlan($kmc, (Get-KmcCavalierPlanSelection 'cav08-plan-charge-tb-01').text, 'charge-saved', '', $true))).saved
foreach ($case in @(@('mounted ridden','-2'), @('mounted dismounted','-2'), @('mounted over',''), @('foot ridden',''), @('foot dismounted',''), @('foot over',''), @('mounted adopted','-2'), @('foot adopted',''),
    @('foot first adopted','-2'), @('foot first ridden','-2'), @('mounted first adopted','-2'), @('mounted first ridden','-2'))) {
    Check ([string]$saved.($case[0]) -ceq $case[1]) "the mount's armor and maneuver defense from a saved charge effect, $($case[0]): '$($saved.($case[0]))', expected '$($case[1])'"
}
foreach ($case in @(
    @('holds the mount''s charge bonus 0 times, not 1','a charge strike of the mount without its +2',{ param($p) (Roll $p 'charge-low' 'riderMount').sources = @() }),
    @('holds the mount''s charge bonus 2 times, not 1','the +2 twice',{ param($p) (Roll $p 'charge-low' 'riderMount').sources = @((Term 2), (Term 2)) }),
    @('holds 4 for the mount''s charge, not 2','a doubled +2',{ param($p) (Roll $p 'charge-low' 'riderMount').sources[0].v = 4 }),
    @('holds the mount''s charge bonus 1 times, not 0','the mount''s +2 on the rider''s own strike',{ param($p) $r = Roll $p 'charge-low' 'rider'; $r.sources = @($r.sources) + (Term 2) }),
    @('holds the mount''s charge bonus 1 times, not 0','the +2 on an ordinary attack',{ param($p) (Roll $p 'strike-low' 'rider').sources = @((Term 2)) }),
    @('holds the mount''s charge bonus 1 times, not 0','the +2 on an opportunity attack',{ param($p) (Roll $p 'charge-guarded' 't-guard').sources = @((Term 2)) }),
    @('holds a bonus of the rider''s','the game''s own +2 beside the mount''s',{ param($p) (Roll $p 'charge-low' 'riderMount').modifiers = @([pscustomobject]@{ v = 2; d = 'None'; s = $effect }) }),
    @('holds a bonus of the rider''s','the Cavalier''s own charge bonus on the mount',{ param($p) $r = Roll $p 'charge-low' 'riderMount'; $r.sources = @($r.sources) + (Term 2 'CavalierChargeFeature:41015fdb0353c510c32210b0f3c52db9') }),
    @('lacks the declared attack of riderMount','a mount''s strike that is no charge attack',{ param($p) @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'charge-low' -and $_.by -ceq 'riderMount' })[0].charge = $false }),
    @('is not its own charged one','a mount''s strike that owns the rider''s charge effects',{ param($p) @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'charge-low' -and $_.by -ceq 'riderMount' })[0].qualifies = $true }),
    @('Banner bonus in charge-first is ''''','a mount without its rider''s Banner',{ param($p) (Roll $p 'charge-first' 'riderMount').modifiers = @() }),
    @('is multiplied by 2, not 1','a mount whose damage the charge doubles',{ param($p) @((At $p 'charge-low' 'calc'), (@($p.events | Where-Object { $_.k -ceq 'calc' -and $_.step -ceq 'charge-low' -and $_.by -ceq 'riderMount' })[0]))[1].chunks[0].critical = 2 }),
    @('charge penalty as '''', not once -2','an attack on the mount during the charge without its -2',{ param($p) (Roll $p 'charge-guarded' 't-guard').acSources = @() }),
    @('charge penalty as ''-2,-2'', not once -2','the -2 twice',{ param($p) (Roll $p 'charge-guarded' 't-guard').acSources = @((Term -2), (Term -2)) }),
    @('charge penalty as ''-4'', not once -2','a doubled -2',{ param($p) (Roll $p 'charge-guarded' 't-guard').acSources[0].v = -4 }),
    @('charge penalty as ''-2'', not none','the mount''s -2 on a hostile',{ param($p) (Roll $p 'charge-low' 'rider').acSources = @((Term -2)) }),
    @('charge penalty as ''-2'', not none','a -2 that outlives the rider''s effect',{ param($p) $on = @($p.events | Where-Object { $_.k -ceq 'buff+' -and $_.step -ceq 'charge-guarded' -and $_.buff -ceq $effect })[0].instance
        $off = @($p.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $on })[0]; $off.n = 0.5 + @($p.events | Where-Object { $_.k -ceq 'buff+' -and $_.instance -eq $on })[0].n }),
    @('holds the penalty of the game''s own charge effect','the game''s own -2 on the mount',{ param($p) (Roll $p 'charge-guarded' 't-guard').acModifiers = @([pscustomobject]@{ v = -2; d = 'None'; s = $effect }) }),
    @('does not show the mount''s defense','a charge without the mount''s defense',{ param($p) (Row $p 'charge-first').result.follow.PSObject.Properties.Remove('defense') }),
    @('armor after charge-first holds ''-2,-2''','a -2 twice at the end',{ param($p) (Defense $p 'charge-first').armor = @((Term -2), (Term -2)) }),
    @('maneuver after charge-first holds ''''','a maneuver defense without the -2',{ param($p) (Defense $p 'charge-first').maneuver = @() }),
    @('armor after charge-low holds ''-2'' of the charge, not ''''','a -2 after the effect',{ param($p) (Defense $p 'charge-low').lasts = $false }),
    @('the charge effect at the end of charge-first','a turn at whose end the effect was over',{ param($p) $d = Defense $p 'charge-first'; $d.lasts = $false; $d.armor = @(); $d.maneuver = @() }),
    @('holds the game''s own charge effect after charge-first','the game''s own effect on the mount at the end',{ param($p) (Defense $p 'charge-first').own = 1 })
)) { Refuse $charging $case[0] $case[1] $case[2] }
# The mount's strike read alone, as on the Bear, whose dice no plan forces: there nothing else compares the attack with its roll.
function Follow([scriptblock]$Edit, [bool]$Charges = $true) {
    $p = (ConvertFrom-Json -InputObject $charging).game.cavalierIsolatedCold.combatFixture.plan; $a = @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'charge-low' -and $_.by -ceq 'riderMount' })[0]
    $r = @($p.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll })[0]; $row = Row $p 'charge-low'; if ($Edit) { $null = & $Edit $a $r $row.result.follow }
    # The writers before the decision did not record the strike's plan either.
    if (-not $Charges) { foreach ($e in $p.events) { $e.PSObject.Properties.Remove('plan') } }
    $run = [pscustomobject]@{ steps = $p.steps; events = $p.events; mountCharges = $Charges; strikePlans = $Charges }; return Reason { Assert-KmcPlanFollowThrough $run $row @((ConvertFrom-Json -InputObject (Get-KmcCavalierPlanSelection 'cav08-plan-charge-tb-01').text).steps | Where-Object { $_.id -ceq 'charge-low' })[0] }
}
foreach ($case in @(@('a hit',$null,$true), @('a miss',{ param($a, $r, $f) $r.hit = $false; $f.strike = 'miss' },$true), @('an ordinary strike of a writer before the decision',{ param($a, $r) $a.charge = $false; $r.charge = $false; $r.sources = @() },$false))) {
    $why = Follow $case[1] $case[2]; Check ($null -eq $why) "the mount's strike with natural dice, $($case[0]), is read$(if ($why) { ': ' + $why })"
}
foreach ($case in @(
    @('without its one +2','a charged attack whose roll is no charge and lacks the +2',{ param($a, $r) $r.charge = $false; $r.sources = @() }),
    @('without its one +2','a roll that is no charge but holds the +2',{ param($a, $r) $r.charge = $false }),
    @('without its one +2','a charged roll without the +2',{ param($a, $r) $r.sources = @() }), @('without its one +2','the +2 twice',{ param($a, $r) $r.sources = @((Term 2), (Term 2)) }),
    @('without its one +2','a +2 that is no number',{ param($a, $r) $r.sources[0].v = $true }), @('belongs to another attack','an attack id that is no number',{ param($a, $r) $r.attack = $true }),
    @('belongs to another attack','a parent that is no number',{ param($a, $r) $r.parent = $true }), @('belongs to another attack','an attacker that is no name',{ param($a, $r) $r.by = $true }),
    @('belongs to another attack','a target that is no name',{ param($a, $r) $r.to = $true }), @('belongs to another attack','a roll of another step',{ param($a, $r) $r.step = 'charge-first' }), @('belongs to another attack','a roll of another attacker',{ param($a, $r) $r.by = 'rider' }),
    @('belongs to another attack','a roll at another target',{ param($a, $r) $r.to = 't-first' }), @('belongs to another attack','a roll that names another attack',{ param($a, $r) $r.attack = $a.id + 1000 }),
    @('belongs to another attack','a roll inside another rule',{ param($a, $r) $r.parent = $a.id + 1000 }))) { Refused (Follow $case[2]) $case[0] "the mount's strike with natural dice, $($case[1])" }
# The recorded runs before that decision hold a mount that strikes an ordinary blow: their own writers are read so, and no other.
Refuse $charging 'lacks the declared attack of riderMount' 'a charging mount of a writer before the decision' { param($p, $f, $o) $o.request.commit = $script:KmcPlanPlainMounts[0]; $f.candidate = $o.request.commit }
Check (@($script:KmcPlanPlainMounts | Where-Object { $_ -cnotmatch '^[0-9a-f]{40}$' }).Count -eq 0 -and @($script:KmcPlanPlainMounts | Select-Object -Unique).Count -eq $script:KmcPlanPlainMounts.Count) 'each earlier writer is one whole commit, named once'
