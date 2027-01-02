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
function Test-KmcPlanInteger($Value) { return $Value -is [int] -or $Value -is [long] }
function Get-KmcPlanField($Value, [string]$Name) { if ($null -ne $Value -and $null -ne $Value.PSObject.Properties[$Name]) { return $Value.$Name } return $null }
function Get-KmcPlanRow($Run, [string]$Step) { $row = @($Run.rows | Where-Object { $_.step -ceq $Step }); if ($row.Count -ne 1) { throw "No row $Step." }; return $row[0] }

# The readers as they are, beside stand-ins for the measures of a seat.
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-fit-' + [Guid]::NewGuid().ToString('N'))
try {
[void][IO.Directory]::CreateDirectory($folder)
foreach ($name in 'Assert-BarebackSweep.ps1','Assert-BarebackTall.ps1','Assert-RiderFit.ps1') { [IO.File]::Copy((Join-Path $RepositoryRoot "scripts/runtime/$name"), (Join-Path $folder $name)) }
# What is asked of the time between two looks is the repository's own rule, word for word.
$tokens = $null; $errors = $null; $checks = [Management.Automation.Language.Parser]::ParseFile((Join-Path $RepositoryRoot 'scripts/runtime/BarebackSeatChecks.ps1'), [ref]$tokens, [ref]$errors)
$own = @($checks.FindAll({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -cin 'Assert-BarebackHeadClear','Assert-BarebackWatch','Assert-BarebackWatched','Assert-BarebackStood','Get-BarebackWatchfulTurn' }, $false) | ForEach-Object { $_.Extent.Text })
if ($own.Count -ne 5) { throw 'The rules for the time between two looks were not found.' }
[IO.File]::WriteAllText((Join-Path $folder 'BarebackSeatChecks.ps1'), ($own -join "`n") + "`n" + @'
function Get-BarebackSeat($Run, [string]$Step) { return (Get-KmcPlanRow $Run $Step).result.seat }
function Test-BarebackRule($Row, [string]$Step, [string]$Species, [string]$PetUnit, [string]$Size) { if ([string]$Row.companion.unit -cne $PetUnit) { throw "$Step rides another animal." }; return $true }
function Assert-BarebackSeated($Row, [string]$Step, [string]$Profile) { if ([string]$Row.profile -cne $Profile) { throw "$Step sits on $($Row.profile)." } }
function Get-BarebackShots($Run, [string]$Step, [int]$Count) { return @((Get-KmcPlanRow $Run $Step).shots) }
function Case([string]$Name, [scriptblock]$Body) { try { & $Body; $script:said += 'ok ' + $Name } catch { $script:said += 'no ' + $Name + ': ' + $_.Exception.Message } }
'@)
$animals = [ordered]@{ dog = 'Dog'; wolf = 'Wolf'; elk = 'Elk'; smilodon = 'Smilodon'; leopard = 'Leopard'; monitorlizard = 'Monitor Lizard' }
# The columns of the looks the host keeps one by one are read from its own source.
$source = [IO.File]::ReadAllText((Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.BarebackPlan.cs'))
$lookFields = @(foreach ($start in 'JArray PlanLookFields()','string[] PlanLookPlaces','string[] PlanLookValues') { $at = $source.IndexOf($start); $open = $source.IndexOf('{', $at); [Regex]::Matches($source.Substring($open, $source.IndexOf('}', $open) - $open), '"([^"]+)"') | ForEach-Object { $_.Groups[1].Value } })
Check ($lookFields.Count -eq 60 -and @($lookFields | Select-Object -Unique).Count -eq 60) 'the host names sixty columns of a look'
$script:drawn = 800; $values = @($lookFields | Select-Object -Skip 5 | ForEach-Object { if ($_ -ceq 'headContact.unread') { '0' } elseif ($_ -cin 'headContact.fault','riderMesh.fault','untrusted') { 'null' } else { '0.1' } }) -join ','
function New-Lines([string]$Wait, [int]$Count) { return ,@(1..$Count | ForEach-Object { $script:drawn += 6; '["' + $Wait + '",' + $script:drawn + ',false,false,false,' + $values + ']' }) }
# The look at a seat between two steps, as the host reports it: of a pair that only stood, or one that moved.
function New-Look([string]$Wait, [int]$Moving, [double]$Turn) {
    return [pscustomobject]@{ frames = 140; framesByStep = [pscustomobject]@{ $Wait = 140 }; legsOnOneSideByStep = [pscustomobject]@{}; maximumHipsOffSeat = 0.008; worstHipsOffSeat = "$Wait@805"; lookFields = $lookFields; looks = New-Lines $Wait 140; looksLost = 0; moving = $Moving; acting = 0; striking = 5; fault = $null; framesLegsOnOneSide = 0; maximumHipsInside = 0.0; maximumHipsAboveSurface = 0.2; worstHips = ''; maximumThighInside = 0.0; maximumKneeInside = 0.0; maximumShinInside = 0.01; maximumFootInside = 0.02
        worstLeg = ''; maximumBackTiltDegrees = 3.0; maximumBackYawDegrees = $Turn + 2; worstYaw = 'stood@900'; stillYaw = (New-Object psobject -Property @{ $Wait = $Turn }); maximumDeclaredTopError = 0.01; maximumRiderEntityDistance = 0.3; headFrames = 140; headBoneFrames = 0; minimumHeadBoneToTrunk = $null; worstHeadBone = $null
        minimumHeadToTrunk = 0.5; worstHead = ''; framesHeadUnclear = 0; firstHeadUnclear = $null; minimumHeadGap = 0.3; meshFrames = 140; meshFault = $null; meshDeepest = [pscustomobject]@{ shin = 0.03; boot = 0.05 }; meshWorst = [pscustomobject]@{ shin = "$Wait@800"; boot = "$Wait@801" } }
}
# What a sound run of the plan writes down.
function New-Run($Plan, [string]$PetUnit, [string]$Profile, [string]$Strikes) {
    $body = $null; $clock = 0.0; $rows = @(); $plate = $null; $generation = 0; $wait = 'none'; $last = 'none'; $pet = '0f0e0d0c-0b0a-0908-0706-050403020100'
    foreach ($step in $Plan.steps) {
        if ($null -ne (Get-KmcPlanField $step 'body')) { $body = ([string]$step.body).Split(':') }
        if ($step.id -ceq 'plate') { $plate = $step.item }
        if ($step.do -ceq 'wait') { $wait = [string]$step.id }
        # A row is stamped as its step begins.
        $row = [ordered]@{ step = $step.id; t = $clock; result = [pscustomobject]@{ dismounted = $true; released = $pet; watched = $(if ($step.do -ceq 'dismount' -or $step.id -ceq 'rest') { New-Look $(if ($step.id -ceq 'rest') { 'settle' } else { $last }) 0 0 } else { $null }); seat = $null; pair = $null; preset = $null; body = $null; before = $(if ((Get-KmcPlanField $step 'fresh') -eq $true) { New-Look ([string]$step.id -creplace '^still','settle') 0 0 } else { $null }); sinceLast = New-Look $wait $(if ($step.id -cin 'ran','turned','fought') { 4 } else { 0 }) 8.0 }; shots = @([pscustomobject]@{ name = 'bareback-front-strike1' }) }
        if ($null -ne (Get-KmcPlanField $step 'body')) { $row.result.preset = [pscustomobject]@{ index = 0; asset = 'a'; name = "$($body[0]) first" }; $row.result.body = [pscustomobject]@{ skeleton = $body[1] + @{ halforc = 'HalfOrcRace'; elf = 'ElfRace'; human = 'HumanRace' }[$body[0]] } }
        if ($step.do -ceq 'mount') { $generation++; $row.result.pair = [pscustomobject]@{ id = "pair-$generation"; generation = $generation; rider = 'owner'; mount = $pet } }
        if ($step.do -ceq 'observe') {
            $race = @{ halforc = 'HalfOrcRace'; elf = 'ElfRace'; human = 'HumanRace' }[$body[0]]
            $row.result.seat = [pscustomobject]@{ profile = $Profile; seat = [pscustomobject]@{ besideBack = [pscustomobject]@{ leftKnee = -0.2; rightKnee = 0.2; leftFoot = -0.25; rightFoot = 0.25 }; riderMesh = [pscustomobject]@{ unweightedLegs = 0; unreadSkins = 0; lostMountSkins = 0; shinPoints = @(210, 205); bootPoints = @(310, 308) } }; companion = [pscustomobject]@{ unit = $PetUnit; id = $pet; blueprint = $PetUnit }; pair = [pscustomobject]@{ id = "pair-$generation"; generation = $generation }
                rig = [pscustomobject]@{ race = $race; gender = $body[1]; mirror = [bool]($body[-1] -ceq 'left'); preset = "$($body[0]) first"; skeleton = $body[1] + $race; armor = $plate } }
        }
        $rows += [pscustomobject]$row; $last = [string]$step.id
        $clock += $(if ((Get-KmcPlanField $step 'for') -ceq 'seconds') { [double]$step.count } else { 1 })
    }
    $events = @(1..4 | ForEach-Object { [pscustomobject]@{ k = 'attack'; step = 'on-pair'; by = $(if ($_ % 2) { 'rider' } else { 'riderMount' }); to = 't-pair'; opportunity = $false; weapon = $Strikes; t = 200.0 + 3 * $_ } })
    return [pscustomobject]@{ plan = $Plan; rows = $rows; events = $events; finish = [pscustomobject]@{ mounted = 0 }; units = [pscustomobject]@{ rider = [pscustomobject]@{ id = 'owner' } } }
}
function Read-Run($Run, [string]$Reader, [string]$Species, [string]$PetUnit, [string]$Profile) {
    $script:said = @()
    try { . (Join-Path $folder $Reader) $Run $Species $PetUnit $Profile; . (Join-Path $folder 'Assert-RiderFit.ps1') $Run } catch { $script:said += 'no end: ' + $_.Exception.Message }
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
    $wanted = 'halforc:Male:0','halforc:Female:0','halforc:Male:0:left','elf:Female:0','elf:Male:0:left','human:Male:0:left'
    foreach ($key in $animals.Keys) {
        $passed = Read-Plan "bearboar-$key-bodies"; $plan = Read-Plan "bearboar-$key-halforc"
        $bodies = @($plan.steps | ForEach-Object { Get-KmcPlanField $_ 'body' } | Where-Object { $_ })
        Check (($bodies -join ',') -ceq ($wanted -join ',')) "$key seats Half-Orcs of both sexes, a tall woman and three left-handed riders"
        Check (@($bodies | Where-Object { ($_ -creplace ':0(?=:|$)','') -cin @($passed.steps | ForEach-Object { Get-KmcPlanField $_ 'body' } | Where-Object { $_ }) }).Count -eq 0) "$key repeats no rider of the plan that passed"
        $same = foreach ($one in $plan, $passed) { (@($one.steps | Where-Object { $_.id -cin 'companion','grow','timed','release' } | ForEach-Object { ConvertTo-Json $_ -Compress }) -join '|') }
        Check ($same[0] -ceq $same[1]) "$key is the same animal, grown the same way"
        $lines = foreach ($one in 'halforc','bodies') { @([IO.File]::ReadAllLines((Join-Path $plans "bearboar-$key-$one.assert.ps1")) | Where-Object { $_ -clike '*Assert-BarebackSweep.ps1*$Run*' }) }
        Check (@($lines).Count -eq 2 -and $lines[0] -ceq $lines[1] -and $lines[0] -cmatch "\`$Run '([^']+)' '([0-9a-f]{32})' '([^']+)'`$") "$key is read by the same rules"
        $species, $unit, $profile = $Matches[1], $Matches[2], $Matches[3]
        Check ($species -ceq $animals[$key]) "$key names the $species"
        Judge "$key" (Read-Run (New-Run $plan $unit $profile '') 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 ''
        Check (@([IO.File]::ReadAllLines((Join-Path $plans "bearboar-$key-halforc.assert.ps1")))[-1] -ceq ". (Join-Path `$PSScriptRoot '../Assert-RiderFit.ps1') `$Run") "$key is bound to its bodies, its companion and its pairs"
        $still = @($plan.steps | Where-Object { [string]$_.id -cmatch '^(settle|still)-' }); Check ($still.Count -eq 12 -and @($still | Where-Object { $_.for -cne 'seconds' -or $_.count -ne 2 }).Count -eq 0 -and @($still | Where-Object { (Get-KmcPlanField $_ 'fresh') -eq $true }).Count -eq 6) "$key lets each seat settle for two seconds and watches it for two more"
        if ($key -ceq 'elk') {
            # Antlers are followed in every frame, on the way into the pose as in the seconds that judge the seat.
            foreach ($case in @('on the way into the pose', 'before', 'still-elf-female-0'), @('while the seat was watched', 'sinceLast', 'seat-elf-female-0')) {
                $r = New-Run $plan $unit $profile ''; $watch = (Get-KmcPlanRow $r $case[2]).result.($case[1]); $watch.headFrames = 100; $watch.headBoneFrames = 40; $watch.minimumHeadBoneToTrunk = 0.9
                Judge "antlers that were not measured in forty frames $($case[0])" (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'the antlers were measured on 100 of 140 frames'
            }
        }
        if ($key -ceq 'monitorlizard') { # Its head is followed by the bones alone.
            $r = New-Run $plan $unit $profile ''; $watch = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $watch.headFrames = 0; $watch.headBoneFrames = 140; $watch.minimumHeadBoneToTrunk = 0.9
            Judge 'an animal without antlers whose head is followed by its bones' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 ''
        }
        if ($key -cne 'dog') { continue }
        $bad = { param([string]$Name, [string]$Refusal, [scriptblock]$Change) $r = New-Run $plan $unit $profile ''; . $Change; Judge $Name (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 $Refusal }
        & $bad 'a Half-Elf instead of an Elf' 'not the body that was made' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.rig.race = 'HalfElfRace' }
        & $bad 'the skeleton of another body, once mounted' 'on foot it was' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.rig.skeleton = 'FemaleHumanRace' }
        & $bad 'a body that does not name its skeleton' 'which skeleton it made' { (Get-KmcPlanRow $r 'body-elf-female-0').result.body.skeleton = $null }
        & $bad 'another preset' 'not the body that was made' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.rig.preset = 'elf second' }
        & $bad 'a body made from another preset' 'did not make the first body' { (Get-KmcPlanRow $r 'body-elf-female-0').result.preset.index = 1 }
        & $bad 'another animal under one seat' 'not the companion' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.companion.id = 'another' }
        & $bad 'another animal mounted' 'not the companion' { (Get-KmcPlanRow $r 'on-elf-female-0').result.pair.mount = 'another' }
        & $bad 'a seat of an earlier pair' 'another pair than the one that mounted' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.pair.generation = 1 }
        & $bad 'another companion released' 'not its companion' { (Get-KmcPlanRow $r 'release').result.released = '1f0e0d0c-0b0a-0908-0706-050403020100' }
        & $bad 'a cover of a leg without bone weights at the look itself' 'did not measure the drawn rider whole: unweightedLegs 1' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.seat.riderMesh.unweightedLegs = 1 }
        & $bad 'an unread skin of the animal' 'did not measure the drawn rider whole: lostMountSkins 1' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.seat.riderMesh.lostMountSkins = 1 }
        & $bad 'a look that does not say what was read' 'did not measure the drawn rider whole: unreadSkins' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.seat.riderMesh.PSObject.Properties.Remove('unreadSkins') }
        foreach ($part in 'shinPoints','bootPoints') { foreach ($side in 0, 1) {
            & $bad "no $part on one side ($side)" "did not measure both legs: $part" { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.seat.riderMesh.$part[$side] = 0 } } }
        & $bad 'whole shins without a boot' 'did not measure both legs: bootPoints 0 and 0' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.seat.riderMesh.bootPoints = @(0, 0) }
        & $bad 'a look that does not count its boots' 'did not measure both legs: bootPoints' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.seat.riderMesh.PSObject.Properties.Remove('bootPoints') }
        & $bad 'a settled seat that nobody watched' 'was measured on' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast = $null }
        & $bad 'a fault while the seat was watched' 'no live surface' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.fault = 'no live surface' }
        & $bad 'a drawn rider that could not be measured' 'the drawn rider was measured' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.meshFault = 'no rider mesh' }
        & $bad 'legs that crossed over after settling' 'both legs were on one side' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.framesLegsOnOneSide = 1 }
        & $bad 'a boot nine centimetres deep after settling' 'while it only stood' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.meshDeepest.boot = 0.09 }
        & $bad 'somebody who still acted' 'still acted' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.acting = 1 }
        & $bad 'an animal that touched its rider with its head on the way into the seat' 'touched the drawn rider' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.framesHeadUnclear = 1 }
        & $bad 'a boot that was not measured on the way into the seat' 'On the way into the pose before still-elf-female-0' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.meshFault = '210 and 205 points were drawn on the shins, 310 and 0 on the boots at on-elf-female-0@800' }
        & $bad 'one frame without the drawn rider on the way into the seat' 'was measured in 139 of 140 frames' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.meshFrames = 139 }
        & $bad 'a lost surface on the way into the seat' 'could not be measured: no live surface' { $w = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $w.fault = 'no live surface under the seat'; $w.frames = $w.headFrames = $w.meshFrames = 11 }
        & $bad 'a way into the seat without one frame' 'Nobody watched the way into the pose' { $w = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $w.frames = $w.headFrames = $w.meshFrames = 0 }
        & $bad 'a frame of the Mount order, and none of the settling' 'measured on no frame of settle-elf-female-0' { $w = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $w.frames = $w.headFrames = $w.meshFrames = 1; $w.looks = New-Lines 'on-elf-female-0' 1; $w.framesByStep = [pscustomobject]@{ 'on-elf-female-0' = 1 } }
        & $bad 'a way into the seat that does not tell its steps' 'measured on no frame of settle-elf-female-0' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.PSObject.Properties.Remove('framesByStep') }
        & $bad 'a frame of the Mount order beside those of the settling' '' { $w = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $w.framesByStep = [pscustomobject]@{ 'on-elf-female-0' = 1; 'settle-elf-female-0' = 139 }; $w.looks[0] = $w.looks[0] -creplace 'settle-','on-' }
        & $bad 'legs that crossed over while the rider settled' 'both legs were on one side in 2 frames of settle-elf-female-0' { $w = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $w.framesLegsOnOneSide = 2; $w.legsOnOneSideByStep = [pscustomobject]@{ 'settle-elf-female-0' = 2 } }
        & $bad 'the legs of the rider as it swings up' '' { $w = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $w.framesLegsOnOneSide = 1; $w.legsOnOneSideByStep = [pscustomobject]@{ 'on-elf-female-0' = 1 } }
        & $bad 'a way into the seat that does not tell of the legs' 'nothing says whether both legs' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.PSObject.Properties.Remove('legsOnOneSideByStep') }
        & $bad 'hips far above the seat while the rider settled' 'While the rider settled before still-elf-female-0' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.maximumHipsAboveSurface = 0.4 }
        & $bad 'a rule position far away while the rider settled' 'the rule position reached 0.9' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.maximumRiderEntityDistance = 0.9 }
        & $bad 'a seat point off the coat while the rider settled' 'the seat point erred 0.1' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.maximumDeclaredTopError = 0.1 }
        & $bad 'hips six centimetres beside the saddle while the rider settled' 'the hips were 0.06 m off their place' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.maximumHipsOffSeat = 0.06 }
        & $bad 'a way into the seat that lost one of its looks' '139 of 140 looks were kept' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.looks = New-Lines 'settle-elf-female-0' 139 }
        & $bad 'one frame without the field of its looks' '0 of 1 looks were kept' { $w = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $w.frames = $w.headFrames = $w.meshFrames = 1; $w.PSObject.Properties.Remove('looks') }
        & $bad 'looks without their values' 'is not whole or was kept twice' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.looks = @('[]') * 140 }
        & $bad 'one look kept twice' 'is not whole or was kept twice' { $w = (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast; $w.looks[7] = $w.looks[6] }
        & $bad 'a look of the Mount order that stands for one of the settling' 'the looks are of the steps' { $w = (Get-KmcPlanRow $r 'still-elf-female-0').result.before; $w.looks[0] = $w.looks[0] -creplace 'settle-','on-' }
        & $bad 'one frame in two watches' 'is not whole or was kept twice' { $w = (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast; $o = (Get-KmcPlanRow $r 'seat-halforc-male-0').result.sinceLast; $w.looks[3] = $w.looks[3] -creplace ',\d+,false', (',' + (ConvertFrom-Json $o.looks[3])[1] + ',false') }
        & $bad 'looks with a nameless column' 'do not name their columns: legsOnOneSide' { $w = (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast; $w.lookFields = @($w.lookFields | ForEach-Object { $_ -creplace '^legsOnOneSide$','' }) }
        foreach ($case in @('fault', '"no skin"', "could not be measured: the animal's head"), @('unread', '1', "could not be measured: the animal's head"), @('touching', '4', '')) {
            & $bad "a dismount in which the head's '$($case[0])' is $($case[1])" $case[2] { $w = New-Look 'off-halforc-male-0-left' 0 0; $one = @($w.looks[5].Trim('[',']').Split(',')); $one[[Array]::IndexOf($lookFields, "headContact.$($case[0])")] = $case[1]; $w.looks[5] = '[' + ($one -join ',') + ']'; (Get-KmcPlanRow $r 'on-elf-female-0').result.watched = $w } }
        & $bad 'looks that do not name the saddle size' 'do not name their columns: saddleSize' { $w = (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast; $w.lookFields = @($w.lookFields | ForEach-Object { $_ -creplace '^saddleSize$','size' }) }
        & $bad 'a fault while the rider before came down' 'The dismount before on-elf-female-0 could not be measured' { $w = New-Look 'off-halforc-male-0-left' 0 0; $w.fault = 'no live surface'; (Get-KmcPlanRow $r 'on-elf-female-0').result.watched = $w }
        & $bad 'a last dismount that lost its looks' '0 of 140 looks were kept' { $w = New-Look 'off-human-male-0-left' 0 0; $w.looks = @(); (Get-KmcPlanRow $r 'release').result.watched = $w }
        & $bad 'legs that cross as the rider comes down' '' { $w = New-Look 'off-halforc-male-0-left' 0 0; $w.legsOnOneSideByStep = [pscustomobject]@{ 'off-halforc-male-0-left' = 1 }; (Get-KmcPlanRow $r 'on-elf-female-0').result.watched = $w }
        & $bad 'a watched seat without its looks' '0 of 140 looks were kept' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.looks = @() }
        & $bad 'a rider that sat down beside its saddle' 'the hips were 0.06 m off their place' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.maximumHipsOffSeat = 0.06 }
        & $bad 'a watch that does not say where the hips were' 'off their place on the saddle' { (Get-KmcPlanRow $r 'seat-elf-female-0').result.sinceLast.PSObject.Properties.Remove('maximumHipsOffSeat') }
        & $bad 'shins that cross' 'the left foot lies 0.2 and its knee -0.2 beside the back' { $at = (Get-KmcPlanRow $r 'seat-elf-female-0').result.seat.seat.besideBack; $at.leftFoot = 0.2; $at.rightFoot = -0.2 }
        & $bad 'legs that crossed after the last look' 'both legs were on one side' { (Get-KmcPlanRow $r 'off-elf-female-0').result.watched.framesLegsOnOneSide = 1 }
        & $bad 'a fault after the last look' 'no live surface' { $w = (Get-KmcPlanRow $r 'off-elf-female-0').result.watched; $w.fault = 'no live surface'; $w.frames = 0 }
        & $bad 'a rider off its saddle after the last look' 'the hips were 0.2 m off their place' { (Get-KmcPlanRow $r 'off-elf-female-0').result.watched.maximumHipsOffSeat = 0.2 }
        & $bad 'no frame due after the last look' '' { (Get-KmcPlanRow $r 'off-elf-female-0').result.watched = $null }
        & $bad 'a run of a build that does not end its watches' 'does not say what was watched' { (Get-KmcPlanRow $r 'off-elf-female-0').result.PSObject.Properties.Remove('watched') }
        & $bad 'a way into the seat that nobody watched' 'Nobody watched the way into the pose' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before = $null }
        & $bad 'a boot nine centimetres deep on the way into the seat' '' { (Get-KmcPlanRow $r 'still-elf-female-0').result.before.meshDeepest.boot = 0.09 }
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'seat-halforc-female-0').result.seat.rig.race = 'HumanRace'; Judge 'a human instead of a Half-Orc' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'seats HumanRace'
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'seat-elf-male-0-left').result.seat.rig.mirror = $false; Judge 'a right-handed Elf instead of a left-handed one' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'mirror False'
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'seat-halforc-female-0').result.seat.rig.skeleton = 'MaleHalfOrcRace'; Judge 'the same skeleton twice' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'repeats the skeleton'
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'seat-human-male-0-left').result.seat.profile = 'medium-humanoid-wolf-v1'; Judge 'another seat' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'sits on medium-humanoid-wolf-v1'
        $r = New-Run $plan $unit $profile ''; (Get-KmcPlanRow $r 'off-elf-female-0').result.dismounted = $false; Judge 'a rider who stays up' (Read-Run $r 'Assert-BarebackSweep.ps1' $species $unit $profile) 6 'did not dismount'
    }
    foreach ($key in 'wolf','leopard') {
        $plan = Read-Plan "bearboar-$key-tall"; $model = Read-Plan 'bearboar-smilodon-tall'; $passed = Read-Plan "bearboar-$key-bodies"
        # The steps of the Smilodon's plan, which passed, with this animal in them. The Dog's own was refused twice for the skirt of its rider's armour.
        Check ((@($plan.steps | Where-Object { $_.id -cne 'timed' } | ForEach-Object id) -join ',') -ceq (@($model.steps | ForEach-Object id) -join ',')) "$key goes through the steps of the Smilodon's tall rider"
        $same = foreach ($one in $plan, $passed) { (@($one.steps | Where-Object { $_.id -cin 'companion','grow','timed','release' } | ForEach-Object { ConvertTo-Json $_ -Compress }) -join '|') }
        Check ($same[0] -ceq $same[1]) "$key with a tall rider is the same animal, grown the same way"
        # Animal, unit and seat are those of the reader that already passed this animal under other riders.
        $read = foreach ($one in 'tall','bodies') { $text = [IO.File]::ReadAllText((Join-Path $plans "bearboar-$key-$one.assert.ps1")); if ($text -cmatch "(?m)Assert-Bareback(Tall|Sweep)\.ps1'\) \`$Run ('[^']+' '[0-9a-f]{32}' '[^']+')\r?`$") { "$($Matches[1]) $($Matches[2])" } }
        Check (@($read).Count -eq 2 -and $read[0].Substring(5) -ceq $read[1].Substring(6)) "$key is read as a tall rider, for the animal and the seat of the reader that passed"
        [void]($read[0] -cmatch "'([^']+)' '([0-9a-f]{32})' '([^']+)'`$"); $species, $unit, $profile = $Matches[1], $Matches[2], $Matches[3]
        Check (@([IO.File]::ReadAllLines((Join-Path $plans "bearboar-$key-tall.assert.ps1")))[-1] -clike '*Assert-RiderFit.ps1*') "$key with a tall rider is bound to its body, its companion and its pairs"
        foreach ($case in @('crossed legs in the first pictures', 'rest', 'sinceLast', 'both legs were on one side', { $w.framesLegsOnOneSide = 1 }), @('a deep boot in the first pictures', 'rest', 'sinceLast', 'while it only stood', { $w.meshDeepest.boot = 0.09 }),
            @('a rider lost while the enemy was cleared away', 'off', 'watched', 'no mounted rider', { $w.fault = 'no mounted rider' }), @('crossed legs while the enemy was cleared away', 'off', 'watched', 'both legs were on one side', { $w.framesLegsOnOneSide = 1 }),
            @('a rider off its saddle after the long wait', 'down', 'watched', 'm off their place', { $w.maximumHipsOffSeat = 0.1 }), @('a rider off its saddle on the run', 'ran', 'sinceLast', 'm off their place', { $w.maximumHipsOffSeat = 0.1 })) {
            $r = New-Run $plan $unit $profile 'Bite1d6'; $w = (Get-KmcPlanRow $r $case[1]).result.($case[2]); . $case[4]; Judge "$($case[0]) on the $key" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 $case[3] }
        # The armoured rider mounts straight into the fight: its leg swings over in the Mount order, and from then on no leg may.
        foreach ($case in @('up', 0, ''), @('hit-pair', 1, 'both legs were on one side')) { $r = New-Run $plan $unit $profile 'Bite1d6'; $w = (Get-KmcPlanRow $r 'fought').result.sinceLast; $w.legsOnOneSideByStep = [pscustomobject]@{ $case[0] = 1 }; $w.framesLegsOnOneSide = $case[1]
            Judge "legs that cross in '$($case[0])' on the $key" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 $case[2] }
        foreach ($look in 'ran','turned','stood','fought') { $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r $look).result.sinceLast.fault = 'no mounted rider to look at'
            Judge "a look that was due before '$look' and found nobody on the $key" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'no mounted rider to look at' }
        Judge "a tall rider on the $key" (Read-Run (New-Run $plan $unit $profile 'Bite1d6') 'Assert-BarebackTall.ps1' $species $unit $profile) 3 ''
        foreach ($case in @('a boot that was not measured', 'of 140 frames: 0 boots', { $w.meshFault = '0 boots' }), @('a lost surface', 'could not be measured: no live surface', { $w.fault = 'no live surface' }), @('no frame', 'Nobody watched', { $w.frames = 0 }), @('no frame of its own', 'measured on no frame of settle', { $w.framesByStep = [pscustomobject]@{ mount = 140 } }), @('crossed legs', 'on one side in 1 frames of settle', { $w.legsOnOneSideByStep = [pscustomobject]@{ settle = 1 } }),
            @('an animal that touched its rider with its head', 'touched the drawn rider', { $w.framesHeadUnclear = 1 }), @('hips beside the saddle', 'the hips were 0.06 m off their place', { $w.maximumHipsOffSeat = 0.06 })) {
            $r = New-Run $plan $unit $profile 'Bite1d6'; $w = (Get-KmcPlanRow $r 'rest').result.watched; . $case[2]; Judge "$($case[0]) before the tall rider on the $key rests" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 $case[1] }
        Judge "$key that strikes with nothing of its own" (Read-Run (New-Run $plan $unit $profile 'Longsword') 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'Not exercised: the carried'
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'stood').t = (Get-KmcPlanRow $r 'stand').t + 60; Judge "$key that stood a minute only" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'not 90'
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'fought').result.seat.rig.armor = $null; Judge "$key in a fight without the plate" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 "wears ''"
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'stood').result.sinceLast.stillYaw.stand = 2.0
        Judge "$key that never looked round" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 $(if ($key -ceq 'wolf') { 'the trunk turned at most 2' } else { '' })
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'stood').result.sinceLast.acting = 1; Judge "$key with somebody acting while it only stood" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'still acted in 1 frames'
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'stood').result.sinceLast.meshFrames = 1; Judge "$key measured in one frame while it stood" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'was measured in 1 of 140 frames'
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'turned').result.seat.rig.mirror = $true; Judge "$key with an Elf of the other hand" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'not the body that was made'
        $r = New-Run $plan $unit $profile 'Bite1d6'; (Get-KmcPlanRow $r 'fought').result.seat.rig.skeleton = 'MaleElfOther'; Judge "$key with another skeleton in the fight" (Read-Run $r 'Assert-BarebackTall.ps1' $species $unit $profile) 3 'on foot it was'
    }
}
finally { if ([IO.Directory]::Exists($folder)) { [IO.Directory]::Delete($folder, $true) } }
"PASS=$script:pass FAIL=$script:fail"
if ($script:fail) { exit 1 }
