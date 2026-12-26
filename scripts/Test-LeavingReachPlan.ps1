[CmdletBinding()]
param()
# The reader of the native plan step-tb on synthetic records in the shape the engine writes: it accepts the expected run and refuses each
# single deviation for its own reason. No game, no evidence of play.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'runtime/CavalierStrikeAttempts.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')); $script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; "PASS $Name" } else { $script:fail++; "FAIL $Name" } }
$plan = ConvertFrom-Json -InputObject (Get-KmcCavalierPlanSelection 'cav08-plan-step-tb-01').text
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/step-tb.assert.ps1'

function State([string]$Unit, [double]$Z) { return [ordered]@{ unit = $Unit; at = @(1.0, 2.0, $Z); waits = $false; actions = @(0.0, 0.0, 0.0, 2) } }
function Leaving([bool]$Step, [double]$Z) {
    return [ordered]@{ engagedBefore = @($true, $true, 1.19, 1.65); foeBefore = (State 't-foe' $Z); stepping = $Step; orders = 1
        engagedAfter = @($false, $false, 3.4, 2.95); foeAfter = (State 't-foe' $Z); stepped = $(if ($Step) { @(1.31, 0.4, 0.4) } else { @(0.0, 0.0, 1.2) }) }
}
# Exactly the plan's own steps, each row with the states of the units the step names and their mounts, as RunCavalierPlan writes them.
function Record {
    $rows = @(foreach ($step in $plan.steps) {
        $named = @('actor','target','unit' | ForEach-Object { Get-KmcPlanField $step $_ } | Where-Object { $_ } | ForEach-Object { $_; if ($_ -ceq 'rider') { 'riderMount' } })
        $states = @($named | ForEach-Object { State $_ 0 })
        $result = if ($step.id -ceq 'step') { Leaving $true 5 } elseif ($step.id -ceq 'ride') { Leaving $false 7 } else { [ordered]@{} }
        [ordered]@{ id = $step.id; do = $step.do; before = $states; result = $result; after = $states }
    })
    $events = @([ordered]@{ n = 1; step = 'ride'; k = 'aoo'; unit = 't-foe'; to = 'riderMount'; left = 2 })
    return ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 8 -InputObject ([ordered]@{ steps = $rows; events = $events }))
}
# Runs the reader as Read-KmcCavalierPlan does and returns the first words of every failed case.
function Failed([scriptblock]$Edit) {
    $record = Record; & $Edit $record; $said = New-Object 'System.Collections.Generic.List[string]'; $names = New-Object 'System.Collections.Generic.List[string]'
    function Case([string]$Name, [scriptblock]$Body) { $names.Add($Name); try { & $Body | Out-Null } catch { $said.Add($Name.Substring(0, 2) + ' ' + $_.Exception.Message) } }
    . $reader $record
    if (($names -join '|') -cne (@($plan.cases) -join '|')) { $said.Add('the cases are not the plan''s') }
    return ,@($said)
}
function Row($Record, [string]$Id) { return @($Record.steps | Where-Object { $_.id -ceq $Id })[0].result }
function Ask($Record, [string]$Step, [string]$By, [string]$To) { $Record.events = @($Record.events) + [pscustomobject]@{ n = 9; step = $Step; k = 'aoo'; unit = $By; to = $To; left = 1 } }

$good = Failed { param($r) }
Check ($good.Count -eq 0) ('the expected run is accepted ' + ($good -join '; '))
$both = Failed { param($r) Ask $r 'ride' 't-foe' 'rider' }
Check ($both.Count -eq 0) ('a ride that provokes for the rider too is accepted ' + ($both -join '; '))
foreach ($bad in @(
    @('S1','opportunity attacks against the step','the step provokes for the rider',{ param($r) Ask $r 'step' 't-foe' 'rider' }),
    @('S1','opportunity attacks against the step','the step provokes for the mount',{ param($r) Ask $r 'step' 't-foe' 'riderMount' }),
    @('S1','opportunity attacks against the step','the step provokes as the turn ends',{ param($r) Ask $r 'end-step' 't-foe' 'rider' }),
    @('S1','could not have reacted','the hostile still waits for its first turn',{ param($r) (Row $r 'step').foeBefore.waits = $true }),
    @('S1','could not have reacted','the hostile has no reaction left',{ param($r) (Row $r 'step').foeBefore.actions[3] = 0 }),
    @('S1','did not threaten both','the hostile does not threaten the rider',{ param($r) (Row $r 'step').engagedBefore[0] = $false }),
    @('S1','did not leave','the step stays within reach',{ param($r) (Row $r 'step').engagedAfter[1] = $true }),
    @('S1','The hostile moved','the hostile moves during the step',{ param($r) (Row $r 'step').foeAfter.at[2] = 5.2 }),
    @('S1','not the hostile''s','the states are another unit''s',{ param($r) (Row $r 'step').foeBefore.unit = 'rider' }),
    @('S1','step mode','the step mode never came on',{ param($r) (Row $r 'step').stepping = $false }),
    @('S1','The step covered','the pair hardly moved',{ param($r) (Row $r 'step').stepped[0] = 0.3 }),
    @('S1','moved otherwise','the pair also walked',{ param($r) (Row $r 'step').stepped[2] = 0.9 }),
    @('S1','orders of the step','the step took a second order',{ param($r) (Row $r 'step').orders = 2 }),
    @('S2','The ride met','the ride provokes nothing',{ param($r) $r.events = @() }),
    @('S2','The ride met','the ride provokes twice for the mount',{ param($r) Ask $r 'ride' 't-foe' 'riderMount' }),
    @('S2','step mode','the ride was a step',{ param($r) (Row $r 'ride').stepping = $true }),
    @('S2','could not have reacted','the hostile could not answer the ride',{ param($r) (Row $r 'ride').foeBefore.waits = $true }),
    @('S3','opportunity attacks of the pair','the rider answers a foe that stands still',{ param($r) Ask $r 'ride' 'rider' 't-foe' }),
    @('S3','opportunity attacks of the pair','the mount answers a foe that stands still',{ param($r) Ask $r 'step' 'riderMount' 't-foe' }))) {
    $said = Failed $bad[3]
    Check ($said.Count -eq 1 -and $said[0] -clike ($bad[0] + ' *' + $bad[1] + '*')) ('refused: ' + $bad[2] + ' [' + ($said -join '; ') + ']')
}
# Every field the reader takes from the order is one the engine writes there.
$engine = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs'))
$from = $engine.IndexOf('private IEnumerator PlanLeave('); $body = $engine.Substring($from, $engine.IndexOf('// A cold run has no arena', $from) - $from)
$written = @([regex]::Matches($body, 'result\["(\w+)"\] =') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
$read = @([regex]::Matches([IO.File]::ReadAllText($reader), '\$result\.(\w+)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
Check ($read.Count -ge 6 -and @($read | Where-Object { $written -cnotcontains $_ }).Count -eq 0) ('the engine writes what the reader reads: ' + ($read -join ', '))
$trace = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/CavalierPlanTrace.cs'))
Check (@('unit','at','waits','actions' | Where-Object { -not $trace.Contains('["' + $_ + '"] =') }).Count -eq 0) 'the trace''s unit state has the fields the reader reads'
"  Leaving-reach plan reader: PASS=$($script:pass) FAIL=$($script:fail)"
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
