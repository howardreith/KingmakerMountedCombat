param($Run)
# The life of barding-life once more while nothing is drawn of the suit (docs/missions/barding/SPRINT-08-COVERAGE.md): the same reader for all that a suit is, and here only what is seen of it.
. (Join-Path $PSScriptRoot 'barding-life.assert.ps1') $Run
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
Case 'nothing is drawn of the suit while the drawing is off, and one armor when it is on' {
    foreach ($id in 'nothing-drawn','plain-wear-studded','plain-charged','plain-fought','plain-travelled','nothing-now','plain-horse','nothing-again','plain-rebuy','end') { $r = Bard $id; None $r.drawn $id; Same 0 $r.service.parts "$id, armors in the whole game" }
    foreach ($id in 'plain-wear-studded','plain-fought','plain-travelled') { Same $studded (Bard $id).drawn.wears "$id, the suit" }
    Same $studded (Bard 'plain-horse').drawn.wears 'plain-horse, the suit'; if ((Bard 'plain-horse').drawn.unit -ceq (Bard 'plain-fought').drawn.unit) { throw 'The Horse is the Bear.' }
    foreach ($id in 'drawn-now','drawn-charged') { One (Bard $id).drawn 'Light/Leather' $id; Same $studded (Bard $id).drawn.wears "$id, the suit"; Same 1 (Bard $id).service.parts "$id, armors in the whole game" }
    One (Bard 'drawn-again').drawn 'Light/Leather' 'drawn-again'; Same 1 (Bard 'drawn-again').service.parts 'drawn-again, armors in the whole game'; Same 0 (Bard 'plain-rebuy').service.refusals 'armors refused'
}
# What a charge is to the rules, without what the damage dice and the clock make of it: every order with what it was, and how long after their first order each is free again; every weapon with its damage,
# every attack roll with its bonus and where that comes from, every damage with what is added to its dice and what is taken off, and what then reaches the foe beside what the dice gave; and the buffs.
# The attack dice are the plan's own, so that both charges strike. How each order ended is told with its beginning, by its own number, wherever the end was written: that can fall into the next step.
function Charge-Facts([string]$Step, [string]$Target) {
    $facts = @{}; $say = { param($who, $text) if (-not $facts.ContainsKey($who)) { $facts[$who] = @() }; $facts[$who] += $text.Replace($Target, 'the foe') }; $plain = { param($x) ConvertTo-Json -InputObject @($x) -Depth 8 -Compress }
    $first = @{}; $calc = @{}; $ends = @{}; foreach ($e in @($Run.events | Where-Object { [string]$_.k -ceq 'command' -and $_.phase -ceq 'end' })) { $ends["$($e.command)"] = [string]$e.result }
    foreach ($e in @($Run.events | Where-Object { [string]$_.step -ceq $Step })) {
        switch ([string]$e.k) {
            # What is still to wait for, and the time since the first order: together the whole price, to half a second.
            'command' { if ($e.phase -ceq 'end') { break }; if ($e.phase -ceq 'start') { if (-not $ends.ContainsKey("$($e.command)")) { throw "An order of the $($e.unit) in $Step that nobody saw end." }; & $say $e.unit "order $($e.type) at $($e.to) ended: $($ends["$($e.command)"])" }; if (-not $first.ContainsKey([string]$e.unit)) { $first[[string]$e.unit] = [double]$e.t }; $since = [double]$e.t - $first[[string]$e.unit]
                & $say $e.unit "order $($e.type) $($e.action) $($e.phase) at $($e.to) by $($e.ability), free $($e.free): $($e.result)$(if ($null -ne (Get-KmcPlanField $e 'paid')) { ', free again after ' + (@($e.paid | ForEach-Object { if ([double]$_ -gt 0) { ([Math]::Round(2 * ([double]$_ + $since)) / 2).ToString([Globalization.CultureInfo]::InvariantCulture) } else { '0' } }) -join '/') })" }
            'calc' { $calc["$($e.id)"] = (@($e.chunks | ForEach-Object { [double]$_.after }) | Measure-Object -Sum).Sum
                foreach ($c in @($e.chunks)) { & $say $e.by "damage $($c.dice) + $($c.bonus) and $($c.bonusTarget) by the foe, $($c.type), weapon $($c.weapon), precision $($c.precision), critical $($c.critical), factors $(@($c.factors) -join '/'), less $($c.reduction), immune $($c.immune), alignment $($c.alignment), ignores $($c.ignores), maximized $($c.maximized), rolled before $($c.preRolled), kept $($c.kept), between dice and wound $([double]$c.after - [double]$c.rolled)" } }
            'deal' { if (-not $calc.ContainsKey("$($e.calc)")) { throw 'A wound that nobody reckoned.' }; & $say $e.by "a wound at $($e.to) by $($e.source), fake $($e.fake), beside what was reckoned $([double]$e.damage - $calc["$($e.calc)"])" }
            'buff+' { & $say $e.unit "takes $($e.buff) for $($e.seconds)" }
            'weapon' { & $say $e.by "weapon $($e.weapon) edge $($e.edge)x$($e.multiplier) with $($e.statBonus) and $($e.additional): $(& $plain $e.damage) $(& $plain $e.modifiers)" }
            'roll' { & $say $e.by "roll at $($e.to), charge $($e.charge), bonus $($e.bonus): $(& $plain $e.sources) $(& $plain $e.modifiers)" }
            'attack' { & $say $e.by "attack $($e.weapon) at $($e.to), charge $($e.charge), opportunity $($e.opportunity), full $($e.full), number $($e.number) of $($e.count)" }
        }
    }
    return $facts
}
Case 'the rider charges on the suited Bear, by the same rules with nothing drawn and with the armor drawn' {
    foreach ($x in @(@('charge','t-far'), @('charge-again','t-again'))) { if (-not @(Get-KmcPlanEvents $Run $x[0] 'attack' @{ by = 'rider'; to = $x[1] }).Count) { throw "The rider did not charge ($($x[0]))." } }
    $without = Charge-Facts 'charge' 't-far'; $with = Charge-Facts 'charge-again' 't-again'
    foreach ($who in 'rider','riderMount') { if (-not $without.ContainsKey($who) -or @($without[$who]).Count -lt 6 -or -not @($without[$who] -clike 'a wound*').Count) { throw "The charge has no record of the $who." }; Same (@($without[$who]) -join "`n") (@($with[$who]) -join "`n") "the charge of the $who, with nothing drawn and drawn" }
    # Each looked at right after its own charge.
    Same (Numbers (Bard 'plain-charged').after) (Numbers (Bard 'drawn-charged').after) 'the Bear after its charge, with nothing drawn and drawn'
    "    $(@($without.rider).Count) records of the rider and $(@($without.riderMount).Count) of the Bear are the same"
}
