# The native plans named ally-*: what such a plan may say, and what its hires and levels must show. Dot-sourced by CavalierPlan.ps1. Their riders are Wizards, who
# have no companion until one declared level takes Call of the Wild's feat Animal Ally; the engine's side is RuntimeAutomationHost.AllyPlan.cs.
$script:KmcAllyFeat = 'cdf20424f0ed4e70bc80fd35bfc8a65e'; $script:KmcAllyFeatSlot = '247a4068296e8be42890143f451b4b45'; $script:KmcAllyWizard = 'ba34257984f4c41408ce1dc2004e342e'
# The granting feature and the animal, written here apart from the product.
$script:KmcAllyKinds = [ordered]@{
    Horse = @('7db7c50677e39f09feef56f3831fc723','4016c7db400ab721ff125aef9e65e202'); RidingDog = @('5c8e2b9a417f4d63a1d07e3bf26c9184','b7a14f25d3c94e0d8e6f1a2c5d90e431')
    Dog = @('f894e003d31461f48a02f5caec4e3359','918939943bf32ba4a95470ea696c2ba5')
}
function Test-KmcAllyPlan($Plan) { return [string](Get-KmcPlanField $Plan 'name') -clike 'ally-*' }
# The riders of a plan who have a companion at some time: every Cavalier, and of the Wizards those who take one.
function Get-KmcPlanPetOwners($Plan) {
    $names = @(Get-KmcPlanNames $Plan.actors); if (-not (Test-KmcAllyPlan $Plan)) { return $names }
    return @($names | Where-Object { $name = $_; @($Plan.steps | Where-Object { $_.do -ceq 'levelUp' -and $_.actor -ceq $name -and $null -ne (Get-KmcPlanField $_ 'grants') }).Count })
}

# What is particular to these plans. Everything else a plan may say is checked with the others (Assert-KmcCavalierPlanDocument).
function Assert-KmcAllyPlan($Plan) {
    function Fail([string]$Text) { throw "Plan $($Plan.name): $Text" }
    if (-not (Test-KmcAllyPlan $Plan)) {
        foreach ($step in @($Plan.steps)) { foreach ($key in 'grants','prepared','other') { if ($null -ne $step.PSObject.Properties[$key]) { Fail "step $($step.id) uses $key, which only an ally plan knows." } }; if ($step.do -ceq 'prepare') { Fail "step $($step.id) prepares a spell outside an ally plan." } }
        return
    }
    $level = @{}; $has = @{}
    foreach ($name in @(Get-KmcPlanNames $Plan.actors)) {
        $actor = $Plan.actors.$name; $keys = @(Get-KmcPlanNames $actor)
        if ((@($keys | Where-Object { $_ -cne 'choices' }) -join ',') -cne 'class,race,level' -or $actor.class -isnot [string] -or $actor.class -cne 'Wizard') { Fail "actor $name is no Wizard without a companion." }
        if ($actor.race -isnot [string] -or $actor.race -cnotin @('human','halfling') -or -not (Test-KmcPlanInteger $actor.level) -or $actor.level -lt 1 -or $actor.level -gt 19) { Fail "actor $name race or level." }
        if ($keys -ccontains 'choices' -and $actor.choices -isnot [pscustomobject]) { Fail "actor $name choices are no list of levels." }
        if ((ConvertTo-Json (Get-KmcPlanField $actor 'choices') -Depth 5) -clike "*$script:KmcAllyFeat*") { Fail "actor $name has Animal Ally before any step declares it." }
        $level[$name] = [int]$actor.level; $has[$name] = $null
    }
    foreach ($step in @($Plan.steps)) {
        $where = "step $($step.id) ($($step.do))"; $actor = [string](Get-KmcPlanField $step 'actor')
        if ([string]$step.do -cnotin @('mode','arena','rest','prepare','cast','observe','wait','mount','dismount','move','levelUp','inject')) { Fail "$where has no place in an ally plan." }
        if ($step.do -cin @('arena','mount','dismount','move') -and $null -eq $has[$actor]) { Fail "$where needs the companion $actor does not have." }
        # No dice are declared here, and no word without a value: the engine would read either in its own way.
        foreach ($field in $step.PSObject.Properties) { if ($field.Name -ceq 'dice') { Fail "$where declares dice, which no ally plan does." }; if ($null -eq $field.Value) { Fail "$where gives $($field.Name) no value." } }
        # A companion is named only while its owner has it: not before the feat, and not after its release.
        foreach ($key in 'actor','unit','of','target','other','caster','also','beside','seen','taker','rules','units') { foreach ($named in @(Get-KmcPlanField $step $key)) { if ([string]$named -cmatch '^(rider|second)Mount$' -and $null -eq $has[$Matches[1]]) { Fail "$where names $named, which $($Matches[1]) does not have." } } }
        # Only the plan's own Wizards prepare, rest and cast: nobody else's spellbook is touched.
        if ($step.do -cin @('prepare','rest','cast') -and @($has.Keys) -cnotcontains $actor) { Fail "$where is not for one of the plan's own Wizards." }
        switch -CaseSensitive ([string]$step.do) {
            'cast' { if ((Get-KmcPlanField $step 'prepared') -ne $true) { Fail "$where casts no prepared spell." } }
            'inject' {
                # The only thing taken by the plan itself is the companion, at its end. Nothing is ever given.
                $owner = [string]$step.unit
                if ((@(Get-KmcPlanNames $step | Where-Object { $_ -cne 'id' -and $_ -cne 'do' }) -join ',') -cne 'unit,remove' -or $null -eq $has[$owner] -or [string]$step.remove -cne $script:KmcAllyKinds[$has[$owner]][0]) { Fail "$where does something else than release a companion that was taken." }
                $has[$owner] = $null
            }
            'levelUp' {
                foreach ($key in 'class','order','mount') { if ($null -ne (Get-KmcPlanField $step $key)) { Fail "$where chooses $key, which a Wizard does not." } }
                if (-not (Test-KmcPlanInteger $step.to)) { Fail "$where names no level." }
                $choices = Get-KmcPlanField $step 'choices'
                if ($null -ne $step.PSObject.Properties['grants']) {
                    $grants = $step.grants   # read directly: a list of one stays a list
                    $taken = Get-KmcPlanField $choices ([string]$step.to)
                    if ($grants -isnot [string] -or @($script:KmcAllyKinds.Keys) -cnotcontains $grants -or $null -ne $has[$actor] -or $step.to -ne $level[$actor] + 1 -or (@(Get-KmcPlanNames $choices) -join ',') -cne [string]$step.to -or
                        [string](Get-KmcPlanField $taken $script:KmcAllyFeatSlot) -cne $script:KmcAllyFeat -or [string](Get-KmcPlanField $taken $script:KmcAllyFeat) -cne $script:KmcAllyKinds[$grants][0]) { Fail "$where does not take its one companion by the feat's own list at that one level." }
                    $has[$actor] = $grants
                }
                elseif ((ConvertTo-Json $choices -Depth 5) -clike "*$script:KmcAllyFeat*") { Fail "$where takes Animal Ally without saying which companion comes." }
                $level[$actor] = [int]$step.to
            }
        }
    }
    foreach ($name in @($has.Keys)) { if ($null -ne $has[$name]) { Fail "the companion of $name is never released." } }
}

# A Wizard as he was hired and levelled, before any feat with a companion.
function Assert-KmcAllyHire([string]$Name, $Want, $Record) {
    $sheet = $Record.sheet; $before = $Record.before
    Assert-KmcPlanEqual $sheet.level $Want.level "$Name level"; Assert-KmcPlanEqual $sheet.cavalier 0 "$Name Cavalier levels"
    Assert-KmcPlanEqual $sheet.race $(if ($Want.race -ceq 'halfling') { 'Halfling' } else { 'Human' }) "$Name race"
    if ($sheet.orders -isnot [array] -or $sheet.orders.Count -or $sheet.archetypes -isnot [array] -or $sheet.archetypes.Count -or @($Record.levels).Count -lt $Want.level) { throw "$Name is not the declared Wizard." }
    if ($before -isnot [pscustomobject] -or (ConvertTo-Json $before.classes -Compress) -cne "[[`"$script:KmcAllyWizard`",$($Want.level)]]") { throw "$Name has levels of another class." }
    foreach ($key in 'pet','petId') { if (-not $before.PSObject.Properties[$key] -or ![string]::IsNullOrEmpty($before.$key)) { throw "$Name had a companion before the feat." } }
    Assert-KmcPlanEqual $before.sources 0 "$Name companion features before the feat"; Assert-KmcPlanEqual $before.mountControl $false "$Name Mount before the feat"
    if ($null -ne $Record.granted -or $Record.companionLevels -isnot [array] -or $Record.companionLevels.Count -or $Record.petLevels -isnot [array] -or $Record.petLevels.Count) { throw "$Name shows a companion before the feat." }
}
