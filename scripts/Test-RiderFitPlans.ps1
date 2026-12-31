[CmdletBinding()]
param([string]$RepositoryRoot)
# The seat plans of KI11B3: Half-Orcs, a tall woman and left-handed riders on the six added animals, and a tall rider on the Wolf and the Leopard.
# Each plan names what it seats, on the same animal, growth and profile as the plan that already passed there; and its reader refuses a run that seated
# somebody else, stood too short, or in which the animal never struck. The rows are made up and the seat's own measures are stand-ins here (they are
# tested in Test-SaddleChecks.ps1 and Test-CavalierPlan.ps1). Offline; says nothing about the game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
if (-not $RepositoryRoot) { $RepositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')) }
$plans = Join-Path $RepositoryRoot 'scripts/runtime/cavalier-plans'
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; "PASS $Name" } else { $script:fail++; "FAIL $Name" } }
function Read-Plan([string]$Name) { return ConvertFrom-Json ([IO.File]::ReadAllText((Join-Path $plans "$Name.json"))) }
function Get-KmcPlanField($Value, [string]$Name) { if ($null -ne $Value -and $null -ne $Value.PSObject.Properties[$Name]) { return $Value.$Name } return $null }
function Get-KmcPlanRow($Run, [string]$Step) { $row = @($Run.rows | Where-Object { $_.step -ceq $Step }); if ($row.Count -ne 1) { throw "No row $Step." }; return $row[0] }

# The readers as they are, beside stand-ins for the measures of a seat.
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-fit-' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($folder)
foreach ($name in 'Assert-BarebackSweep.ps1','Assert-BarebackTall.ps1') { [IO.File]::Copy((Join-Path $RepositoryRoot "scripts/runtime/$name"), (Join-Path $folder $name)) }
[IO.File]::WriteAllText((Join-Path $folder 'BarebackSeatChecks.ps1'), @'
function Get-BarebackSeat($Run, [string]$Step) { return (Get-KmcPlanRow $Run $Step).seat }
function Test-BarebackRule($Row, [string]$Step, [string]$Species, [string]$PetUnit, [string]$Size) { if ([string]$Row.companion.unit -cne $PetUnit) { throw "$Step rides another animal." }; return $true }
function Assert-BarebackSeated($Row, [string]$Step, [string]$Profile) { if ([string]$Row.profile -cne $Profile) { throw "$Step sits on $($Row.profile)." } }
function Assert-BarebackWatch($Run, [string]$Step, [int]$Frames, [int]$Moving) { }
function Get-BarebackShots($Run, [string]$Step, [int]$Count) { return @((Get-KmcPlanRow $Run $Step).shots) }
function Assert-BarebackStood($Watch, [string]$Step, [string]$Wait, [double]$Least) { if ([double]$Watch.turned -lt $Least) { throw "Not exercised: the trunk turned $($Watch.turned) degrees." } }
function Get-BarebackWatchfulTurn([string]$Species) { return @{ 'Dog' = 15; 'Wolf' = 6 }[$Species] }
function Case([string]$Name, [scriptblock]$Body) { try { & $Body; $script:said += 'ok ' + $Name } catch { $script:said += 'no ' + $Name + ': ' + $_.Exception.Message } }
'@)
$animals = [ordered]@{ dog = 'Dog'; wolf = 'Wolf'; elk = 'Elk'; smilodon = 'Smilodon'; leopard = 'Leopard'; monitorlizard = 'Monitor Lizard' }
# What a sound run of the plan writes down.
function New-Run($Plan, [string]$PetUnit, [string]$Profile, [string]$Strikes) {
    $body = $null; $clock = 0.0; $rows = @(); $plate = $null
    foreach ($step in $Plan.steps) {
        if ($null -ne (Get-KmcPlanField $step 'body')) { $body = ([string]$step.body).Split(':') }
        if ($step.id -ceq 'plate') { $plate = $step.item }
        # A row is stamped as its step begins.
        $row = [ordered]@{ step = $step.id; t = $clock; result = [pscustomobject]@{ dismounted = $true; released = '0f0e0d0c-0b0a-0908-0706-050403020100'; sinceLast = [pscustomobject]@{ turned = 20.0; striking = 5 } }; shots = @([pscustomobject]@{ name = 'bareback-front-strike1' }) }
        if ($step.do -ceq 'observe') {
            $race = @{ halforc = 'HalfOrcRace'; elf = 'ElfRace'; human = 'HumanRace' }[$body[0]]
            $row.seat = [pscustomobject]@{ profile = $Profile; companion = [pscustomobject]@{ unit = $PetUnit; id = '0f0e0d0c-0b0a-0908-0706-050403020100' }
                rig = [pscustomobject]@{ race = $race; gender = $body[1]; mirror = [bool]($body[-1] -ceq 'left'); skeleton = $body[1] + $race; armor = $plate } }
        }
        $rows += [pscustomobject]$row
        $clock += $(if ((Get-KmcPlanField $step 'for') -ceq 'seconds') { [double]$step.count } else { 1 })
    }
    $events = @(1..4 | ForEach-Object { [pscustomobject]@{ k = 'attack'; step = 'on-pair'; by = $(if ($_ % 2) { 'rider' } else { 'riderMount' }); to = 't-pair'; opportunity = $false; weapon = $Strikes; t = 200.0 + 3 * $_ } })
    return [pscustomobject]@{ plan = $Plan; rows = $rows; events = $events; finish = [pscustomobject]@{ mounted = 0 } }
}
function Read-Run($Run, [string]$Reader, [string]$Species, [string]$PetUnit, [string]$Profile) {
    $script:said = @()
    try { . (Join-Path $folder $Reader) $Run $Species $PetUnit $Profile } catch { $script:said += 'no end: ' + $_.Exception.Message }
    return ,$script:said
}
function Judge([string]$Name, $Said, [int]$Cases, [string]$Refusal) {
    $no = @($Said | Where-Object { $_ -clike 'no *' })
    if ($Refusal) { Check ($no.Count -gt 0 -and ($no -join ' ') -clike "*$Refusal*") "${Name}: refused ($Refusal)$(if ($no.Count -eq 0) { ' - but nothing was' } elseif (($no -join ' ') -cnotlike "*$Refusal*") { ' - but said ' + ($no -join '; ') })" }
    else { Check ($no.Count -eq 0 -and @($Said).Count -eq $Cases) "${Name}: accepted$(if ($no.Count) { ' - but said ' + ($no -join '; ') })" }
}
# The launcher takes each plan as it is, under its declared runs only.
$answers = & { foreach ($part in 'CavalierStrikeAttempts.ps1','CavalierPlan.ps1') { . (Join-Path $RepositoryRoot "scripts/runtime/$part") }
    foreach ($name in @($animals.Keys | ForEach-Object { "bearboar-$_-halforc" }) + 'bearboar-wolf-tall' + 'bearboar-leopard-tall') {
        # Only with the laptop's own mods does a Leopard grow enough for a Medium rider.
        foreach ($set in 'cav07','cav08') { $said = ''; try { $said = (Get-KmcCavalierPlanSelection "$set-plan-$name-01").name } catch { $said = $_.Exception.Message }; [pscustomobject]@{ name = $name; set = $set; said = $said } } } }
foreach ($answer in $answers) {
    $due = $(if ($answer.name -clike '*leopard*') { $answer.set -ceq 'cav07' } elseif ($answer.name -cmatch 'dog|monitorlizard') { $answer.set -ceq 'cav08' } else { $true })
    Check ($(if ($due) { $answer.said -ceq $answer.name } else { $answer.said -clike 'No reviewed plan lists*' })) "$($answer.name) under $($answer.set): $(if ($due) { 'taken' } else { 'refused' })$(if ($due -and $answer.said -cne $answer.name) { ' - but: ' + $answer.said })"
}
try {
    $wanted = 'halforc:Male','halforc:Female','halforc:Male:left','elf:Female','elf:Male:left','human:Male:left'
    foreach ($key in $animals.Keys) {
        $passed = Read-Plan "bearboar-$key-bodies"; $plan = Read-Plan "bearboar-$key-halforc"
        $bodies = @($plan.steps | ForEach-Object { Get-KmcPlanField $_ 'body' } | Where-Object { $_ })
        Check (($bodies -join ',') -ceq ($wanted -join ',')) "$key seats Half-Orcs of both sexes, a tall woman and three left-handed riders"
        Check (@($bodies | Where-Object { $_ -cin @($passed.steps | ForEach-Object { Get-KmcPlanField $_ 'body' }) }).Count -eq 0) "$key repeats no rider of the plan that passed"
        $same = foreach ($one in $plan, $passed) { (@($one.steps | Where-Object { $_.id -cin 'companion','grow','timed','release' } | ForEach-Object { ConvertTo-Json $_ -Compress }) -join '|') }
        Check ($same[0] -ceq $same[1]) "$key is the same animal, grown the same way"
        $lines = foreach ($one in 'halforc','bodies') { @([IO.File]::ReadAllLines((Join-Path $plans "bearboar-$key-$one.assert.ps1")))[-1] }
        Check ($lines[0] -ceq $lines[1] -and $lines[0] -cmatch "\`$Run '([^']+)' '([0-9a-f]{32})' '([^']+)'`$") "$key is read by the same rules"
        $species, $unit, $profile = $Matches[1], $Matches[2], $Matches[3]
        Check ($species -ceq $animals[$key]) "$key names the $species"
        Judge "$key" (Read-Run (New-Run $plan $unit $profile '') 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 ''
        if ($key -cne 'dog') { continue }
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'seat-halforc-female-0').seat.rig.race = 'HumanRace'; Judge 'a human instead of a Half-Orc' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'seats HumanRace'
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'seat-elf-male-0-left').seat.rig.mirror = $false; Judge 'a right-handed Elf instead of a left-handed one' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'mirror False'
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'seat-halforc-female-0').seat.rig.skeleton = 'MaleHalfOrcRace'; Judge 'the same skeleton twice' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'repeats the skeleton'
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'seat-human-male-0-left').seat.profile = 'medium-humanoid-wolf-v1'; Judge 'another seat' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'sits on medium-humanoid-wolf-v1'
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'off-elf-female-0').result.dismounted = $false; Judge 'a rider who stays up' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'did not dismount'
    }
    foreach ($key in 'wolf','leopard') {
        $plan = Read-Plan "bearboar-$key-tall"; $dog = Read-Plan 'bearboar-dog-tall'; $passed = Read-Plan "bearboar-$key-bodies"
        # The steps of the Dog's plan, which passed, with this animal in them.
        Check ((@($plan.steps | Where-Object { $_.id -cne 'timed' } | ForEach-Object id) -join ',') -ceq (@($dog.steps | ForEach-Object id) -join ',')) "$key goes through the steps of the Dog's tall rider"
        $same = foreach ($one in $plan, $passed) { (@($one.steps | Where-Object { $_.id -cin 'companion','grow','timed','release' } | ForEach-Object { ConvertTo-Json $_ -Compress }) -join '|') }
        Check ($same[0] -ceq $same[1]) "$key with a tall rider is the same animal, grown the same way"
        Check (@([IO.File]::ReadAllLines((Join-Path $plans "bearboar-$key-tall.assert.ps1")))[-1] -cmatch "Assert-BarebackTall\.ps1'\) \`$Run '([^']+)' '([0-9a-f]{32})' '([^']+)'`$") "$key is read as a tall rider"
        $species, $unit, $profile = $Matches[1], $Matches[2], $Matches[3]
        Judge "a tall rider on the $key" (Read-Run (New-Run $plan $unit $profile 'Bite1d6') 'Assert-BarebackTall.ps1' $species $unit $profile) 3 ''
        Judge "$key that strikes with nothing of its own" (Read-Run (New-Run $plan $unit $profile 'Longsword') 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'Not exercised: the carried'
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'stood').t = (Get-KmcPlanRow $r 'stand').t + 60; Judge "$key that stood a minute only" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'not 90'
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'fought').seat.rig.armor = $null; Judge "$key in a fight without the plate" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 "wears ''"
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'stood').result.sinceLast.turned = 2.0
        Judge "$key that never looked round" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 $(if ($key -ceq 'wolf') { 'Not exercised: the trunk' } else { '' })
    }
}
finally { [IO.Directory]::Delete($folder, $true) }
"PASS=$script:pass FAIL=$script:fail"
if ($script:fail) { exit 1 }
