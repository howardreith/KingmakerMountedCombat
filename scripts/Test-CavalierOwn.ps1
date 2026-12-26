[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# The focused gate of what a player owns over a save (Sprint 08, plan own-save and scenario cavalier-own-cold). Offline only; nothing here is
# native evidence, and nothing offline says what a real save keeps.
#  1. The compiled guard of the one save step: request, plan, authority on real files, and the step's own conditions (CavalierOwnProbe.cs).
#  2. The plan's vocabulary, its declared leaf and its runs.
#  3. The readers on SYNTHETIC runs whose records of units and whose ends of effects are the product's own (CavalierOwnWorld.cs): correct runs
#     pass; a world with a deliberate defect, and a record altered in one way, are each refused for the named reason.
#  4. The launcher's own two admission blocks, from its source, on a sandbox lab with a settled save run.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body 6>$null; return '' } catch { return $_.Exception.Message } }
foreach ($file in 'RuntimeHarness.Common.ps1','RuntimeArtifactManifestEvidence.ps1','CavalierCombatFixture.ps1','CavalierDisplay.ps1','CavalierColdSource.ps1') { . (Join-Path $PSScriptRoot "runtime/$file") }
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierOwnProbe.cs
$writer = 'cav08-plan-own-save-01'

# ---- 1. the compiled guard
$sandbox = Join-Path ([IO.Path]::GetTempPath()) ('kmc-own-' + [guid]::NewGuid().ToString('N'))
$foundation = Join-Path (Get-KmcLabRoot) 'runtime-staging/persistence-cav02-foundation-horse-01/Saved Games/Manual_1_KMC_CAV.zks'
$present = Test-Path -LiteralPath $foundation -PathType Leaf
if (-not $present) { Write-Output '    NOT RUN the authority on real files: the foundation Manual is not present' }
try { Check ([CavalierOwnProbe]::Run($kmc, $(if ($present) { $foundation } else { $null }), $sandbox) -eq 0) 'the compiled guard holds' } finally { Remove-Item -LiteralPath $sandbox -Recurse -Force -ErrorAction SilentlyContinue }

# ---- 2. vocabulary, leaf and runs
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'; $good = (Get-KmcCavalierPlanSelection $writer).text
function Of($Plan, [string]$Id) { return @($Plan.steps | Where-Object { $_.id -ceq $Id })[0] }
function Broken([string]$Name, [string]$Why, [scriptblock]$Edit) { $plan = ConvertFrom-Json -InputObject $good; $null = & $Edit $plan; $got = Reason { Assert-KmcCavalierPlanDocument $plan }; Check ($got.Contains($Why)) "refused: $Name ($got)" }
function Before-Share($Plan, $Step) { $at = [array]::IndexOf(@($Plan.steps | ForEach-Object { $_.id }), 'share'); $Plan.steps = @($Plan.steps[0..($at - 1)]) + @([pscustomobject]$Step) + @($Plan.steps[$at..($Plan.steps.Count - 1)]) }
Broken 'a second save step' 'no save before it' { param($p) $at = [array]::IndexOf(@($p.steps | ForEach-Object { $_.id }), 'save'); $p.steps = @($p.steps[0..$at]) + @([pscustomobject]@{ id = 'again'; do = 'save' }) + @($p.steps[($at + 1)..($p.steps.Count - 1)]) }
Broken 'a save without the kept hostile' 'the kept hostile' { param($p) (Of $p 'spawn-kept').PSObject.Properties.Remove('peace') }
Broken 'a save after the kept hostile has gone' 'the kept hostile' { param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'save' }) + @([pscustomobject]@{ id = 'late'; do = 'save' }) }
Broken 'an attack beside the kept hostile' 'breaks the peace' { param($p) Before-Share $p @{ id = 'blow'; do = 'attack'; actor = 'main'; target = 't-kept' } }
Broken 'an ordinary hostile beside the kept one' 'breaks the peace' { param($p) Before-Share $p @{ id = 'third'; do = 'spawn'; target = 'mark'; as = 't-third'; actor = 'rider'; lane = 6 } }
Broken 'the kept hostile beside an ordinary one' 'no other hostile' { param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'clear-mark' }) }
Broken 'a save in turn-based mode' 'needs real time' { param($p) (Of $p 'real-time').turnBased = $true }
Broken 'a save step that names a file' 'unknown property' { param($p) (Of $p 'save') | Add-Member -NotePropertyName leaf -NotePropertyValue 'Manual_9.zks' }
$copy = Join-Path ([IO.Path]::GetTempPath()) ('kmc-own-plans-' + [guid]::NewGuid().ToString('N')); Copy-Item -LiteralPath $plans -Destination $copy -Recurse
try {
    $mf = Join-Path $copy 'manifest.json'; $text = Read-KmcPlanText $mf; $pf = Join-Path $copy 'own-save.json'; $body = Read-KmcPlanText $pf; $leaf = ', "save": "' + $script:KmcOwnLeaf + '"'
    function Listed([string]$Name, [string]$Manifest, [string]$Run = $writer) { [IO.File]::WriteAllText($mf, $Manifest); Check ($Manifest -cne $text -and (Reason { Get-KmcCavalierPlanSelection $Run $copy }) -cne '') "refused: $Name" }
    Check ($text.Contains($leaf) -and (Reason { Get-KmcCavalierPlanSelection $writer $copy }) -ceq '') 'the declared writer with its declared leaf is admitted'
    Listed 'the writer without its declared leaf' $text.Replace($leaf, '')
    Listed 'the writer with another leaf' $text.Replace($script:KmcOwnLeaf, 'Manual_2_KMC_CAV_PARTY.zks')
    Listed 'an undeclared sixth run of the writer' $text.Replace('"cav08-plan-own-save-02"', '"cav08-plan-own-save-06"')
    # A plan can acquire more run IDs. Change only the save field and check the precise refusal.
    $other = ConvertFrom-Json -InputObject $text
    $lion = @($other.plans | Where-Object name -CEQ 'lion-call')
    if ($lion.Count -ne 1 -or $lion[0].runs[0] -cne 'cav05-plan-lion-call-01') { throw 'Missing Lion control plan' }
    [IO.File]::WriteAllText($mf, (ConvertTo-Json -InputObject $other -Depth 6 -Compress))
    Check ((Reason { Get-KmcCavalierPlanSelection 'cav05-plan-lion-call-01' $copy }) -ceq '') 'the other plan without a save is admitted'
    $lion[0] | Add-Member -NotePropertyName save -NotePropertyValue $script:KmcOwnLeaf
    [IO.File]::WriteAllText($mf, (ConvertTo-Json -InputObject $other -Depth 6 -Compress))
    $why = Reason { Get-KmcCavalierPlanSelection 'cav05-plan-lion-call-01' $copy }
    Check ($why -ceq 'The plan manifest gives the run cav05-plan-lion-call-01 a save it does not have, or none.') "refused: the leaf on another plan's row ($why)"
    $without = $body.Replace('    {"id": "save", "do": "save"},' + "`n", ''); [IO.File]::WriteAllText($pf, $without); Listed 'the declared leaf without the save step' $text.Replace((Get-KmcPlanHash $body), (Get-KmcPlanHash $without))
    $other = Join-Path $copy 'lion-call.json'; $lion = Read-KmcPlanText $other; $added = $body.Replace('"name": "own-save"', '"name": "lion-call"'); [IO.File]::WriteAllText($other, $added); Listed 'the save step in another plan' $text.Replace((Get-KmcPlanHash $lion), (Get-KmcPlanHash $added)) 'cav05-plan-lion-call-01'
} finally { Remove-Item -LiteralPath $copy -Recurse -Force }
for ($i = 0; $i -lt 4; $i++) { $run = @(Get-KmcOwnColdAttempts)[$i]; Check ((Get-KmcCavalierPlannedScenario $run) -ceq 'cavalier-own-cold' -and (Test-KmcBoundProducerRun $run) -and (Test-KmcOwnPair $run ('cav08-plan-own-save-0' + ($i % 2 + 1))) -and -not (Test-KmcOwnPair $run ('cav08-plan-own-save-0' + (($i + 1) % 2 + 1)))) "$run is planned, bound and belongs to its one save run" }
Check ((Get-KmcCavalierPlannedScenario 'cav08-own-cold-11') -ceq '' -and -not (Test-KmcOwnWriter 'cav08-plan-own-save-06') -and -not (Test-KmcOwnWriter 'CAV08-PLAN-OWN-SAVE-01') -and -not (Test-KmcBoundProducerRun $writer)) 'nothing else is'

# ---- 3. the readers
function Copy-Evidence($Value) { return ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $Value -Depth 40 -Compress) }
$saved = ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc $writer); $real = ConvertFrom-Json -InputObject (New-KmcOwnColdSample $kmc 'cav08-own-cold-01'); $turns = ConvertFrom-Json -InputObject (New-KmcOwnColdSample $kmc 'cav08-own-cold-03')
$readSave = { param($e) Assert-KmcCavalierPlanEvidence $e.request $e.game.cavalierIsolatedCold; Assert-KmcPlanFinalControls $e.game $e.request }
foreach ($fresh in 'cav08-plan-own-save-10','cav08-plan-own-save-11','cav08-plan-own-save-12','cav08-plan-own-save-13',
        'cav08-plan-own-save-14','cav08-plan-own-save-15','cav08-plan-own-save-16','cav08-plan-own-save-17') {
    $sample = ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc $fresh)
    $got = Reason { & $readSave $sample }
    Check ($got -ceq '' -and @($sample.reports).Count -eq 0) "OFFLINE $fresh committed Weapon Focus on its own foundation $got"
    if ($fresh -cin 'cav08-plan-own-save-12','cav08-plan-own-save-13','cav08-plan-own-save-14','cav08-plan-own-save-15',
            'cav08-plan-own-save-16','cav08-plan-own-save-17') {
        $challenge = @($sample.game.cavalierIsolatedCold.combatFixture.plan.steps | Where-Object { $_.id -ceq 'challenge' })[0]
        $challenge.result.markPermission.allowed = $true
        Check ((Reason { & $readSave $sample }) -ceq '') 'a permitted mark save is an observation only'
        $challenge.result.markPermission.allowed = 'false'
        Check ((Reason { & $readSave $sample }) -clike '*active mark save permission*') 'no text permission'
        $challenge.result.markPermission.allowed = $false
        $challenge.result.markPermission.frame++
        Check ((Reason { & $readSave $sample }) -clike '*active mark save permission*') 'no permission from a different frame'
    }
}
$readCold = { param($e) Assert-KmcCavalierOwnColdEvidence $e.request $e.cold }; $readCross = { param($e) Assert-KmcCavalierOwnCold $e.request $e.cold $e.producer }
foreach ($case in @(@('the save run',$readSave,$saved), @('the cold run in real time',$readCold,$real), @('that run against its save run',$readCross,$real), @('the cold run turn by turn',$readCold,$turns), @('that run against its save run too',$readCross,$turns))) { $got = Reason { & $case[1] (Copy-Evidence $case[2]) }; Check ($got -ceq '' -and @($case[2].reports).Count -eq 0) "OFFLINE $($case[0]) is accepted$(if ($got) { ' -- ' + $got })" }
$shown = @(& $readCold (Copy-Evidence $real) 6>&1 | ForEach-Object { [string]$_ } | Where-Object { $_ -clike 'OWN first frame after the load: pair Mounted, seated True, rider at *, mount at * m apart' }); Check ($shown.Count -eq 1) 'the cold reader prints the pair on the first frame after the load'
function Refuse($Reader, $Case, [string]$Why, [string]$Name, [scriptblock]$Edit) { $e = Copy-Evidence $Case; $null = & $Edit $e; $got = Reason { & $Reader $e }; Check ($got.Contains($Why)) "refused: $Name$(if (-not $got.Contains($Why)) { ' -- ' + $(if ($got) { $got.Substring(0, [Math]::Min(300, $got.Length)) } else { 'accepted' }) })" }
$ids = $saved.game.cavalierIsolatedCold.combatFixture.plan.units; $everyone = 'rider','riderMount','main','second','secondMount','owner','ownerMount'
function Row($State, [string]$Name) { return @($State.units | Where-Object { $_.id -ceq $ids.$Name.id })[0] }
function Effect($State, [string]$Name, [string]$Like) { foreach ($row in (Row $State $Name).buffs) { if ([string]$row[0] -clike "*$Like*") { return ,$row } } }
function Pool($State, [string]$Name, [string]$Like) { foreach ($row in (Row $State $Name).pools) { if ([string]$row[0] -clike "*$Like*") { return ,$row } } }
function Choice($State, [string]$Name) { foreach ($row in (Row $State $Name).toggles) { if ([string]$row[0] -clike '*Reaction*') { return ,$row } } }
function Without($State, [string]$Name, [string]$Like) { $u = Row $State $Name; $u.buffs = @($u.buffs | Where-Object { [string]$_[0] -cnotlike "*$Like*" }) }
function K-Guid([string]$Name) { return [string]$kmc.GetType('KingmakerMountedCombat.Integration.HorseCompanionBlueprintService', $true).GetField($Name, [Reflection.BindingFlags]'Static,NonPublic,Public').GetRawConstantValue() }
function Save-Of($E) { return @($E.game.cavalierIsolatedCold.combatFixture.plan.steps | Where-Object { $_.do -ceq 'save' })[0].result }

# The save run.
foreach ($key in 'callbacks','nativeNumber','writes','loads','requestedFrame','completedFrame','saveAllowed','inCombat') {
    Refuse $readSave $saved 'one declared checkpoint' "a non-scalar checkpoint $key" { param($e) $e.game.cavalierIsolatedCold.combatFixture.checkpoint.$key=@() }
}
Refuse $readSave $saved 'original mounted pair' 'a new generation between mounting and saving' {
    param($e) $q=Save-Of $e; foreach($s in $q.atSave,$q.committed) { $s.pairs[0].generation=7 }
}
Refuse $readSave $saved 'original mounted pair' 'a replacement pair before saving' {
    param($e) $q=Save-Of $e; foreach($s in $q.atSave,$q.committed) { $s.pairs[0].id='b'*32 }
}
Refuse $readCold $turns 'opening round' 'a missing turn in the first round' {
    param($e) $p=$e.cold.party; $p.rounds=@($p.rounds[0]) + @($p.rounds | Select-Object -Skip 2)
}
$partial=Copy-Evidence $turns
$partial.cold.party.rounds=@($partial.cold.party.rounds | Select-Object -Skip 1)
$why=Reason { & $readCold $partial }
Check (!$why) "a contiguous partial opening round passes $why"
foreach ($row in @(@('save-loses','does not hold what the casts gave','Lion''s Call is lost while the save is written'), @('save-spends','the write changes','a use is spent while the save is written'))) { $bad = ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc $writer $row[0]); Refuse $readSave $bad $row[1] "a world where $($row[2])" { } }
Refuse $readSave $saved 'belong together' 'the save run without its save step' { param($e) $e.request.cavalierPlan.text = $e.request.cavalierPlan.text.Replace('"do": "save"', '"do": "observe", "units": []') }
Refuse $readSave $saved 'the record at the save is missing' 'a save without its record' { param($e) (Save-Of $e).atSave = $null }
Refuse $readSave $saved 'not a quiet real-time record' 'a save in a fight' { param($e) (Save-Of $e).atSave.inCombat = $true }
Refuse $readSave $saved 'the record at the save does not hold all 8 actors, each once.' 'a record of nobody' { param($e) (Save-Of $e).atSave.units = @() }
Refuse $readSave $saved 'the record at the save does not hold all 8 actors, each once.' 'a duplicate among eight actors' { param($e) $units = (Save-Of $e).atSave.units; $units[7] = $units[0] }
Refuse $readSave $saved 'shows no Danger Ward' 'a save without the ward' { param($e) foreach ($s in (Save-Of $e).atSave,(Save-Of $e).committed) { foreach ($n in $everyone) { Without $s $n 'PawWard' } } }
Refuse $readSave $saved 'not on for one' 'nobody who has agreed' { param($e) foreach ($s in (Save-Of $e).atSave,(Save-Of $e).committed) { (Choice $s 'main')[1] = $false } }
Refuse $readSave $saved 'one mounted pair' 'a save on foot' { param($e) (Save-Of $e).atSave.pairs = @() }
Refuse $readSave $saved 'off his saddle' 'a rider beside his mount' { param($e) (Save-Of $e).atSave.pairs[0].seated = $false }
Refuse $readSave $saved 'one mounted pair' 'another rider' { param($e) (Save-Of $e).atSave.pairs[0].rider = $ids.second.id }
foreach ($row in @(@('another leaf','fileName','Manual_2_KMC_CAV_PARTY.zks'), @('no hash','sha256',''), @('another campaign','gameId','22222222-1111-4111-8111-111111111111'))) { Refuse $readSave $saved 'not the one declared checkpoint' "a Manual with $($row[0])" { param($e) $e.game.cavalierIsolatedCold.combatFixture.checkpoint.manual.($row[1]) = $row[2] } }
foreach ($row in @(@('two writes','writes',2), @('two loads','loads',2), @('two callbacks','callbacks',2), @('another slot','nativeNumber',3), @('another input','inputSha256',('e' * 64)), @('a fight at the write','inCombat',$true), @('a write on a later frame than its record','requestedFrame',99999))) { Refuse $readSave $saved 'not the one declared checkpoint' $row[0] { param($e) $e.game.cavalierIsolatedCold.combatFixture.checkpoint.($row[1]) = $row[2] } }
Refuse $readSave $saved 'changed the foundation owner' 'a foundation owner changed by the save' { param($e) $e.game.cavalierIsolatedCold.combatFixture.checkpoint.after.marks = 1 }
Refuse $readSave $saved 'its one kept hostile' 'a save with another hostile' { param($e) $e.game.cavalierIsolatedCold.combatFixture.foe.id = $ids.main.id }
Refuse $readSave $saved 'guard was not held' 'a guard that was never released' { param($e) $e.game.cavalierIsolatedCold.combatFixture.plan.peace = @(0, 1) }
Refuse $readSave $saved 'For the King after the fight' 'For the King still spent after the fight' { param($e) $s = @($e.game.cavalierIsolatedCold.combatFixture.plan.steps | Where-Object { $_.id -ceq 'seen-peace' })[0]; foreach ($r in @($s.result.units | Where-Object { $_.unit -ceq 'rider' })[0].resources) { if ([string]$r[0] -clike 'CavalierLionKing*') { $r[1] = 0 } } }
Refuse $readSave $saved 'in the save is' 'a save with a Challenge given back' { param($e) foreach ($s in (Save-Of $e).atSave,(Save-Of $e).committed) { (Pool $s 'rider' 'CavalierChallenge')[1] = 5 } }
# The same error in both records of the save run: every later comparison would agree with it.
$both = { param($e) (Save-Of $e).atSave; (Save-Of $e).committed }
foreach ($fault in 'permanent','past horizon','external marker') {
    Refuse $readSave $saved 'Invalid timed cast' "extra Call on the hostile disguised as $fault in both records" {
        param($e)
        foreach ($s in & $both $e) {
            $copy = (Effect $s 'main' 'LionCall').Clone()
            switch ($fault) {
                'permanent' { $copy[4] = $null }
                'past horizon' { $copy[4] += 3600 }
                'external marker' { $copy[0] += '#marker' }
            }
            $u = @($s.units | Where-Object { $_.id -ceq $e.game.cavalierIsolatedCold.combatFixture.foe.id })[0]
            $u.buffs = @($u.buffs) + ,$copy
        }
    }
}
Refuse $readSave $saved 'one effect twice' 'duplicate Call in both save records' { param($e) foreach ($s in & $both $e) { $u = Row $s 'main'; $u.buffs = @($u.buffs) + ,(Effect $s 'main' 'LionCall') } }
Refuse $readSave $saved 'another source, caster or rank' 'another rank in both save records' { param($e) foreach ($s in & $both $e) { (Effect $s 'main' 'LionCall')[3] = 2 } }
Refuse $readSave $saved 'malformed effect' 'a string rank that looks like one' { param($e) foreach ($s in & $both $e) { (Effect $s 'main' 'LionCall')[3] = '1' } }
Refuse $readSave $saved 'does not hold what the casts gave' 'three milliseconds of drift in both save records' { param($e) foreach ($s in & $both $e) { $r = Effect $s 'main' 'LionCall'; $r[4] = [double]$r[4] + 0.003 } }
Refuse $readSave $saved 'does not hold what the casts gave' 'a share missing from one ally in both records' { param($e) foreach ($s in & $both $e) { Without $s 'main' 'ShakeItOff'; (Row $s 'main').loans = @() } }
Refuse $readSave $saved 'Unexpected timed grant CavalierTacticianShareOutflank' 'another share in its place in both records' { param($e) foreach ($s in & $both $e) { (Effect $s 'main' 'ShakeItOff')[0] = 'CavalierTacticianShareOutflank:d43627e1ca57cb5b9cd47bd854b277e2' } }
Refuse $readSave $saved '0 share(s) and 1 loan(s)' 'a loan left without its share in both records' { param($e) foreach ($s in & $both $e) { Without $s 'main' 'ShakeItOff' } }
Refuse $readSave $saved 'another source, caster or rank' 'a ward of another ability in both records' { param($e) foreach ($s in & $both $e) { foreach ($n in $everyone) { $r = Effect $s $n 'PawWardWill'; if ($null -ne $r) { $r[2] = 'CavalierPawWardReflexAbility:e76e0cda4da676941c99133c797f5d23' } } } }
Refuse $readSave $saved 'another source, caster or rank' 'a call of two casters in both records' { param($e) foreach ($s in & $both $e) { (Effect $s 'main' 'LionCall')[1] = $ids.second.id } }
Refuse $readSave $saved 'does not hold what the casts gave' 'a call with another end in both records' { param($e) foreach ($s in & $both $e) { $r = Effect $s 'main' 'LionCall'; $r[4] = [double]$r[4] + 6 } }
Refuse $readSave $saved 'shows second at level 7, not 8' 'another level in both records' { param($e) foreach ($s in & $both $e) { (Row $s 'second').level = 7 } }
Refuse $readSave $saved 'gives second another companion' 'another companion in both records' { param($e) foreach ($s in & $both $e) { (Row $s 'second').pet = $ids.ownerMount.id } }
Refuse $readSave $saved 'shows the Tactician choices' 'a lost Tactician choice in both records' { param($e) foreach ($s in & $both $e) { $u = Row $s 'rider'; $u.picks = @($u.picks | Where-Object { $_ -cnotlike 'CavalierTacticianSelection:*' }) } }
Refuse $readSave $saved 'who never made one' 'a Tactician choice of the foundation''s owner, who made none in the game' { param($e) foreach ($s in & $both $e) { (Row $s 'owner').picks = @((Row $s 'second').picks) } }
Refuse $readSave $saved 'shows the Tactician choices' 'a lost choice of the second hire in both records' { param($e) foreach ($s in & $both $e) { (Row $s 'second').picks = @() } }
$nine = 'CavalierTacticianSelection:0067e86b72d5971a30deeedbd6229b4e/9/'
foreach ($way in @(@('missing', { param($u) $u.picks = @($u.picks | Where-Object { [string]$_ -cnotlike "$nine*" }) }), @('doubled', { param($u) $u.picks = @($u.picks) + @($u.picks | Where-Object { [string]$_ -clike "$nine*" }) }), @('exchanged for another', { param($u) $u.picks = @($u.picks | ForEach-Object { ([string]$_).Replace('Outflank:422dab7309e1ad343935f33a4d6e9f11', 'ShakeItOff:6337b37f2a7c11b4ab0831d6780bce2a') }) }), @('moved to level 5', { param($u) $u.picks = @($u.picks | ForEach-Object { ([string]$_).Replace('/9/', '/5/') }) }))) {
    Refuse $readSave $saved 'shows the Tactician choices' "the Lion's second choice $($way[0]) in both records" { param($e) foreach ($s in & $both $e) { & $way[1] (Row $s 'rider') } } }
Refuse $readSave $saved 'that he chose, once' 'a chosen feat that the Lion does not have, in both records' { param($e) foreach ($s in & $both $e) { $u = Row $s 'rider'; $u.features = @($u.features | Where-Object { [string]$_ -cnotlike 'Outflank:*' }) } }
Refuse $readSave $saved 'who has none' 'a Tactician choice of the main character in both records' { param($e) foreach ($s in & $both $e) { (Row $s 'main').picks = @((Row $s 'second').picks) } }
Refuse $readSave $saved 'companion of another kind' 'the Paw''s dog under its own ID as a horse, in both records' { param($e) foreach ($s in & $both $e) { (Row $s 'secondMount').blueprint = 'AnimalCompanionUnitHorse:4016c7db400ab721ff125aef9e65e202' } }
Refuse $readSave $saved 'companion of another kind' 'the Lion''s horse under its own ID as a dog, in both records' { param($e) foreach ($s in & $both $e) { (Row $s 'riderMount').blueprint = 'AnimalCompanionUnitRidingDog:b7a14f25d3c94e0d8e6f1a2c5d90e431' } }
# What this mod registers is never foreign, whatever it is called.
$leak = 'AnimalCompanionRidingDogSize:92fb07c3d6e14a58bd23c8e1f47a0d69:1'; $give = { param($State, $Name, $Feature) $u = Row $State $Name; $u.features = @($u.features) + $Feature }
Refuse $readSave $saved 'the record after the write shows the Riding Dog''s size' 'the Riding Dog''s size on the Lion''s horse after the write' { param($e) & $give (Save-Of $e).committed 'riderMount' $leak }
Refuse $readSave $saved 'shows the Riding Dog''s size' 'the Riding Dog''s size on the Lion''s horse in both records' { param($e) foreach ($s in & $both $e) { & $give $s 'riderMount' $leak } }
Refuse $readSave $saved 'the write changes' 'Mounted Archery on the main character after the write' { param($e) & $give (Save-Of $e).committed 'main' "Feature:$((K-Guid 'MountedArcheryFeatureGuid')):1" }
Refuse $readSave $saved 'not the one of this candidate' 'a list of the mod''s own blueprints without the Riding Dog''s size' { param($e) $s = (Save-Of $e).committed; $s.registered = @($s.registered | Where-Object { $_ -cne '92fb07c3d6e14a58bd23c8e1f47a0d69' }) }
Refuse $readSave $saved 'changes' 'an unregistered feature during the write' { param($e) & $give (Save-Of $e).committed 'riderMount' 'SomeNativeFeature:0123456789abcdef0123456789abcdef:1' }
Refuse $readSave $saved 'mistakes whose feat' 'a feat of his own taken for a lent one in both records' { param($e) foreach ($s in & $both $e) { (Row $s 'second').loans[0][1] = $true } }
Refuse $readSave $saved 'was not cast exactly once' 'a second ward cast' { param($e) $ev = $e.game.cavalierIsolatedCold.combatFixture.plan.events; $act = @($ev | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.step -ceq 'ward' })[0]; $other = @($ev | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.step -ceq 'challenge' })[0]; $other.ability = $act.ability }
Refuse $readSave $saved 'one mounted pair' 'a pair without its identity' { param($e) foreach ($s in & $both $e) { $s.pairs[0].id = '' } }
$plain = ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc 'cav05-plan-lion-shield-01')
Refuse $readSave $plain 'without a save step carries a save' 'a checkpoint in a plan without a save step' { param($e) $e.game.cavalierIsolatedCold.combatFixture | Add-Member -NotePropertyName checkpoint -NotePropertyValue ([pscustomobject]@{ writes = 1 }) }

# The loaded state: by itself, and against the save.
$states = { param($e) $e.cold.party.first; $e.cold.party.settled; $e.cold.party.later }
Refuse $readCross $real 'ends ' 'a millisecond of drift across the load' {
    param($e)
    foreach ($s in & $states $e) { $r = Effect $s 'main' 'LionCall'; $r[4] = [double]$r[4] + 0.001 }
}
Refuse $readCold $real 'ends ' 'submillisecond change during settlement' {
    param($e)
    $r = Effect $e.cold.party.settled 'main' 'LionCall'; $r[4] = [double]$r[4] - 0.0001
}
Refuse $readCold $real 'which the first record did not' 'a millisecond of drift during combat' {
    param($e)
    $r = Effect $e.cold.party.expiries[0].world[0] 'main' 'LionCall'; $r[4] = [double]$r[4] + 0.001
}
Refuse $readCold $real 'shows no Danger Ward' 'a load without any ward' { param($e) foreach ($s in & $states $e) { foreach ($n in $everyone) { Without $s $n 'PawWard' } } }
Refuse $readCold $real 'one effect twice' 'an effect that is there twice' { param($e) foreach ($s in & $states $e) { $u = Row $s 'main'; $u.buffs = @($u.buffs) + ,(Effect $s 'main' 'LionCall') } }
Refuse $readCold $real 'loses the effect' 'an effect lost while the world settles' { param($e) foreach ($s in $e.cold.party.settled, $e.cold.party.later) { Without $s 'main' 'LionCall' } }
$later = ConvertFrom-Json -InputObject (New-KmcOwnColdSample $kmc 'cav08-own-cold-01' 'pair-later'); $said = @(& $readCold (Copy-Evidence $later) 6>&1 | ForEach-Object { [string]$_ } | Where-Object { $_ -clike 'OWN first frame*no mounted pair yet, it came back 4 frame(s) later; then: pair Mounted*' })
Check ($said.Count -eq 1 -and (Reason { & $readCross (Copy-Evidence $later) }) -ceq '') 'a pair that native presents four frames after the first one is accepted, and the reader says so'
Refuse $readCold $real 'source, run or mode' 'unexpected failed turn mode' { param($e) $e.cold.party | Add-Member -NotePropertyName mode -NotePropertyValue @($false,$true,$false,$false) -Force }
Refuse $readCold $real 'source, run or mode' 'unexpected terminal pair' { param($e) $e.cold.party | Add-Member -NotePropertyName endedPair -NotePropertyValue @() -Force }
Refuse $readCold $later 'not one pair that came back' 'wrapped delayed generation' { param($e) $r=$e.cold.party.pairSeen.pairs[0]; $r.generation=@($r.generation) }
Refuse $readCold $later 'not one pair that came back' 'text delayed generation' { param($e) $r=$e.cold.party.pairSeen.pairs[0]; $r.generation=[string]$r.generation }
Refuse $readCold $real 'another pair' 'wrapped final mount' { param($e) $r=$e.cold.party.final.pairs[0]; $r.mount=@($r.mount) }
Refuse $readCold $real 'another pair' 'wrapped settled identity' { param($e) $r=$e.cold.party.settled.pairs[0]; $r.id=@($r.id) }
Refuse $readCold $real 'No mounted pair came back' 'a pair that never came back' { param($e) $e.cold.party.first.pairs = @(); $e.cold.party.pairSeen = $null }
Refuse $readCold $real 'not one pair that came back' 'a pair that came back after the world had settled' { param($e) $e.cold.party.first.pairs = @(); $e.cold.party.pairSeen.frame = [long]$e.cold.party.settled.frame + 1 }
Refuse $readCold $real 'one mounted pair' 'a pair unmounted after the first frame' { param($e) $e.cold.party.settled.pairs[0].state = 'Unmounted' }
Refuse $readCold $real 'not one pair that came back' 'a first frame whose record and whose pair disagree' { param($e) $e.cold.party.first.pairs = @() }
Refuse $readCold $real 'off his saddle' 'a rider who never sits' { param($e) $e.cold.party.later.pairs[0].seated = $false }
Refuse $readCold $real 'off his saddle' 'an empty saddle array' { param($e) $e.cold.party.later.pairs[0].seated = @() }
Refuse $readCold $real 'off his saddle' 'a string saddle flag' { param($e) $e.cold.party.settled.pairs[0].seated = 'True' }
Refuse $readCold $later 'not one pair that came back' 'multiple pairs before a delayed return' { param($e) $p = $e.cold.party; $p.first.pairs = @($p.pairSeen.pairs[0], $p.pairSeen.pairs[0]) }
Refuse $readCold $later 'not one pair that came back' 'a malformed first pair collection' { param($e) $e.cold.party.first.pairs = $null }
Refuse $readCold $later 'not one pair that came back' 'a delayed return after an unrelated pending mount' {
    param($e) $p = $e.cold.party; $a = Copy-Evidence $p.pairSeen.pairs[0]; $a.state = 'Mounting'; $a.id = 'a' * 32; $p.first.pairs = @($a)
}
Refuse $readCold $real 'one mounted pair' 'a missing pair before the answer' { param($e) $e.cold.party.answer.before.pairs = @() }
Refuse $readCold $real 'another pair: its generation' 'a different generation before the answer' { param($e) $e.cold.party.answer.before.pairs[0].generation = 4 }
Refuse $readCold $real 'off his saddle' 'a rider off the saddle before the answer' { param($e) $e.cold.party.answer.before.pairs[0].seated = $false }
function Add-UnplannedBuff($State) {
    $u = Row $State 'rider'
    $u.buffs = @($u.buffs) + ,@('CavalierLionKingBuff:c82b35a26bcbb7c08163dc80636d2f22', $u.id, '', 1, ([double]$State.gameSeconds + 6))
}
Refuse $readCold $real 'Unexpected timed grant' 'a temporary Lion King grant between real-time observations' { param($e) Add-UnplannedBuff $e.cold.party.expiries[1].world[0] }
Refuse $readCold $turns 'Unexpected timed grant' 'a temporary Lion King grant during one turn' { param($e) Add-UnplannedBuff $e.cold.party.rounds[9].state }
Refuse $readCold $real 'precedes the serialized' 'a clock before the save' { param($e) $e.cold.party.savedGameSeconds = [double]$e.cold.party.first.gameSeconds + 5 }
Refuse $readCold $real 'The clock stood still' 'a clock that stands' { param($e) $e.cold.party.later.gameSeconds = $e.cold.party.settled.gameSeconds }
Refuse $readCold $real 'guard was not held' 'a guard that was never held' { param($e) $e.cold.party.peace = @() }
Refuse $readCold $real 'source, run or mode' 'a real-time run under a turn-based name' { param($e) $e.request.runId = 'cav08-own-cold-03' }
Refuse $readCold $real 'source, run or mode' 'a load of the other save run' { param($e) $e.request.cavalierCold.producerRunId = 'cav08-plan-own-save-02' }
# The expiry sequence and individual Ward results are evidence, including their JSON types.
Refuse $readCold $real 'expiry sequence' 'a second copy of the expiry history' {
    param($e) $p=$e.cold.party; $p.expiries += $p.expiries; $p.expiryCalm += $p.expiryCalm
}
Refuse $readCold $real 'expiry sequence' 'two ends at one frame' { param($e) $p=$e.cold.party; $p.expiries[1].frame = $p.expiries[0].frame }
Refuse $readCold $real 'expiry sequence' 'an earlier clock after a later frame' {
    param($e) $p=$e.cold.party; $p.expiries[1].previousGameSeconds = $p.expiries[0].gameSeconds - 1
}
Refuse $readCold $real 'ended in combat' 'a collection claiming no combat' { param($e) $e.cold.party.expiryCalm[0]=@() }
foreach ($field in 'passed','stat','dc','own','reroll') {
    Refuse $readCold $real 'malformed Ward' "an array in Ward $field" { param($e) $e.cold.party.answer.saves[-1].$field = @() }
}
Refuse $readCold $real 'malformed Ward' 'a string in the Ward roll result' { param($e) $e.cold.party.answer.saves[-1].passed='false' }
Refuse $readCold $real 'No end of an effect' 'no recorded end' { param($e) $e.cold.party.expiries = @() }
# The ends in real time: first the owed action, then the share, the ward and the call. The ally who agreed spent his ward already.
Refuse $readCold $real 'stops before the last' 'a run that stops early' { param($e) $e.cold.party.expiries = @($e.cold.party.expiries | Select-Object -First 2); $e.cold.party.expiryCalm = @($true, $true) }
Refuse $readCold $real 'lacks' 'a share that ends early' { param($e) $r = $e.cold.party.expiries[1]; $r.gameSeconds = [double]$r.gameSeconds - 3; $r.previousGameSeconds = [double]$r.previousGameSeconds - 3; $r.world[0].gameSeconds = [double]$r.world[0].gameSeconds - 3 }
Refuse $readCold $real 'still holds a previously expired' 'a ward that outlives its end' { param($e) $u = Row $e.cold.party.expiries[3].world[0] 'riderMount'; $u.buffs = @($u.buffs) + ,(Effect $e.cold.party.later 'riderMount' 'PawWard'); $u.toggles = @($u.toggles) + ,(Choice $e.cold.party.later 'riderMount') }
Refuse $readCold $real 'which the first record did not' 'an effect with another end' { param($e) $r = Effect $e.cold.party.expiries[0].world[0] 'main' 'LionCall'; $r[4] = [double]$r[4] + 6 }
Refuse $readCold $real '0 ward(s), 1 reaction(s)' 'a reaction that outlives its ward' { param($e) $u = Row $e.cold.party.expiries[2].world[0] 'riderMount'; $u.toggles = @($u.toggles) + ,(Choice $e.cold.party.later 'riderMount') }
Refuse $readCold $real '1 applied reaction effect(s)' 'the reaction''s own effect that outlives its ward' { param($e) $u = Row $e.cold.party.expiries[2].world[0] 'riderMount'; $u.buffs = @($u.buffs) + ,(Effect $e.cold.party.later 'main' 'PawReactionBuff') }
Refuse $readCold $real '1 applied reaction effect(s)' 'that effect still there at the end' { param($e) $u = Row $e.cold.party.final 'riderMount'; $u.buffs = @($u.buffs) + ,(Effect $e.cold.party.later 'main' 'PawReactionBuff') }
Refuse $readCold $real 'changes the ward''s reaction' 'a reaction switched on at the first end' { param($e) $u = Row $e.cold.party.expiries[0].world[0] 'riderMount'; (Choice $e.cold.party.expiries[0].world[0] 'riderMount')[1] = $true; $u.buffs = @($u.buffs) + ,(Effect $e.cold.party.later 'main' 'PawReactionBuff') }
Refuse $readCold $real 'changes' 'a use given back at an end' { param($e) (Pool $e.cold.party.expiries[0].world[0] 'second' 'WardWill')[1] = 1 }
Refuse $readCold $real 'another pair: its mount' 'another mount under the rider at one end' { param($e) $e.cold.party.expiries[1].world[0].pairs[0].mount = $ids.secondMount.id }
Refuse $readCold $real 'another pair: its mount' 'another mount under the rider in the final record' { param($e) $e.cold.party.final.pairs[0].mount = $ids.secondMount.id }
Refuse $readCold $real 'another pair: its id' 'the same two as a new pair' { param($e) $e.cold.party.expiries[2].world[0].pairs[0].id = '8' * 32 }
Refuse $readCold $real 'another pair: its generation' 'the same two in another generation' { param($e) $e.cold.party.final.pairs[0].generation = 4 }
# What a share and a ward leave behind, in both modes.
foreach ($mode in @(@('in real time', $real), @('turn by turn', $turns))) {
    Refuse $readCold $mode[1] 'not its own at the end' "the Riding Dog's size on the Lion's horse at the end, $($mode[0])" { param($e) & $give $e.cold.party.final 'riderMount' $leak }
    Refuse $readCross $mode[1] 'the save and load changes' "the Riding Dog's size on the Lion's horse after the load, $($mode[0])" { param($e) foreach ($s in $e.cold.party.first, $e.cold.party.settled, $e.cold.party.later, $e.cold.party.final) { & $give $s 'riderMount' $leak } }
    Refuse $readCold $mode[1] 'not its own at the end' "an unexplained feature at the end, $($mode[0])" { param($e) & $give $e.cold.party.final 'riderMount' 'SomeNativeFeature:0123456789abcdef0123456789abcdef:1' }
    Refuse $readCold $mode[1] 'not its own at the end' "a lent feat that stays, $($mode[0])" { param($e) $u = Row $e.cold.party.final 'main'; $u.features = @($u.features) + 'ShakeItOff:6337b37f2a7c11b4ab0831d6780bce2a:1' }
    Refuse $readCold $mode[1] 'not its own at the end' "a feat of his own lost with the share, $($mode[0])" { param($e) $u = Row $e.cold.party.final 'second'; $u.features = @($u.features | Where-Object { [string]$_ -cnotlike 'ShakeItOff:*' }) }
    Refuse $readCold $mode[1] 'not its own at the end' "another feature lost with the share, $($mode[0])" { param($e) $u = Row $e.cold.party.final 'rider'; $u.features = @($u.features | Select-Object -Skip 1) }
    Refuse $readCold $mode[1] 'The choices of' "an earned choice lost at the end, $($mode[0])" { param($e) (Row $e.cold.party.final 'rider').picks = @() }
    Refuse $readCold $mode[1] 'reaction(s)' "the reaction''s effect left at the end, $($mode[0])" { param($e) $u = Row $e.cold.party.final 'main'; $u.buffs = @($u.buffs) + ,(Effect $e.cold.party.later 'main' 'PawReactionBuff') }
}
# The arena's lane points in another direction in every native run (0 to 180 degrees were seen): the plan's places and reaches hold in all of them.
$crooked = @(foreach ($degrees in 0..23 | ForEach-Object { 15 * $_ }) { $got = Reason { & $readSave (ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc $writer "lane-$degrees")) }; if ($got) { "${degrees}: $got" } })
Check ($crooked.Count -eq 0) "the save run holds in all 24 directions of the lane$(if ($crooked.Count) { ': ' + ($crooked -join ' | ') })"
Refuse $readSave $saved 'm from second, out of sight, at ' 'an ally whom the ward did not reach is named with his distance and the caster''s sight of him' { param($e) $run = $e.game.cavalierIsolatedCold.combatFixture.plan; @(@($run.steps | Where-Object { $_.id -ceq 'ward' })[0].result.field | Where-Object { $_[0] -ceq 'main' })[0][3] = $false; $run.events = @($run.events | Where-Object { $_.k -cne 'buff+' -or $_.step -cne 'ward' -or $_.unit -cne 'main' }) }
# A wall that hides the first free place beside the Lion from the Paw, who casts the ward: the plan asks for a place that both see.
$got = Reason { & $readSave (ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc $writer 'wall-paw')) }; Check ($got -ceq '') "a place out of the Paw's sight is passed over: $got"
$blind = (Get-KmcCavalierPlanSelection $writer).text.Replace(', "seen": "second"', ''); $warded = { param($Text) (@((ConvertFrom-Json -InputObject ([CavalierChassisProbe]::PlayOrderPlan($kmc, $Text, 'wall-paw'))).events | Where-Object { $_.step -ceq 'ward' -and $_.k -ceq 'buff+' -and [string]$_.buff -clike 'CavalierPawWardWillBuff:*' } | ForEach-Object { $_.unit }) -join ',') }
Check ($blind -cne (Get-KmcCavalierPlanSelection $writer).text -and (& $warded $blind) -cnotlike '*main*' -and (& $warded (Get-KmcCavalierPlanSelection $writer).text) -clike '*main*') "without that question the ward misses him in the same world ($(& $warded $blind))"
# What the first native records show beside the plan's own effects: another mod's mark under its own identity, and the two banners.
$mark = 'GlitterdustBlindnessBuff(Clone):52e4be2ba79c8c94d907bdbaf23ec15f#CraftMagicItems(timer)'
Check (@($real.cold.party.first.units | Where-Object { @($_.buffs | Where-Object { [string]$_[0] -ceq $mark }).Count -eq 1 }).Count -eq 1 -and @((Row $real.cold.party.first 'owner').buffs | Where-Object { [string]$_[0] -clike 'CavalierBannerEffectBuff:*' }).Count -eq 2 -and @((Row $real.cold.party.first 'owner').picks).Count -eq 0) 'the offline records hold the other mod''s mark, both banners and an owner without a choice, as the native ones do'
Refuse $readCross $real 'changes' 'a missing external timer marker on load' { param($e) foreach ($s in $e.cold.party.first, $e.cold.party.settled, $e.cold.party.later, $e.cold.party.final) { $u = Row $s 'main'; $u.buffs = @($u.buffs | Where-Object { [string]$_[0] -cne $mark }) } }
Refuse $readCold $real 'changes' 'unexplained feature growth after loading' { param($e) foreach ($s in $e.cold.party.settled, $e.cold.party.later, $e.cold.party.final) { & $give $s 'main' 'SomeNativeFeature:0123456789abcdef0123456789abcdef:1' } }
Refuse $readCross $real 'changes' 'a duplicated foreign-looking grant' { param($e) $u = Row $e.cold.party.first 'main'; $u.features += @('SomeNativeFeature:0123456789abcdef0123456789abcdef:1','SomeNativeFeature:0123456789abcdef0123456789abcdef:1') }
Refuse $readCross $real 'changes' 'a foreign rank increase' { param($e) $u = Row $e.cold.party.first 'rider'; $u.features[0] = $u.features[0] -replace ':[0-9]+$', ':555' }
Refuse $readCross $real 'changes' 'an active toggle on the wrong actor' { param($e) $u = Row $e.cold.party.first 'main'; $u.toggles += ,@('RejectRageActivatableAbility:99ac2e97296b4cb8a616f2509ff84abc',$true) }
Refuse $readCross $real 'changes' 'an inactive toggle on the wrong actor' { param($e) $u = Row $e.cold.party.first 'main'; $u.toggles += ,@('RejectRageActivatableAbility:99ac2e97296b4cb8a616f2509ff84abc',$false) }
Refuse $readCross $real 'changes grant sources' 'a stale source on an otherwise identical feature' { param($e) $u = Row $e.cold.party.first 'rider'; $u.origins[0][2] = 'WrongSource:0123456789abcdef0123456789abcdef' }
Refuse $readCross $real 'Stale grant link' 'an unowned toggle link' { param($e) $u = Row $e.cold.party.first 'rider'; $u.origins[0][3] = ,@('RejectRageActivatableAbility:99ac2e97296b4cb8a616f2509ff84abc',$false) }
Refuse $readCross $real 'Missing grant source' 'an omitted feature source' { param($e) $u = Row $e.cold.party.first 'rider'; $u.origins = @($u.origins | Where-Object { $_[0] -cnotlike 'CavalierChallengeFeature:*' }) }
Refuse $readCold $real 'changes' 'a lasting effect of this mod that nobody cast' { param($e) foreach ($s in $e.cold.party.settled, $e.cold.party.later, $e.cold.party.final) { $u = Row $s 'main'; $u.buffs = @($u.buffs) + ,@('MountedCombatToggleBuff:e96b0d47c3a2485f8d21f07ea5c4193b', $u.id, $null, 1, $null) } }
Refuse $readCold $real 'changes' 'a banner that is lost on the way' { param($e) foreach ($s in $e.cold.party.settled, $e.cold.party.later) { Without $s 'owner' 'CavalierBannerEffectBuff' } }
# The order in which a unit's events are taken: the casts lie more than a round apart, and any order of initiative ends them in time.
$wardCases = @($turns)
foreach ($seat in 'order-1','order-2','order-3','order-4','order-5','order-6','order-7','order-r0','order-r3','order-r6') { $other = ConvertFrom-Json -InputObject (New-KmcOwnColdSample $kmc 'cav08-own-cold-03' $seat); $wardCases += $other; $got = Reason { & $readCold (Copy-Evidence $other) }; Check ($got -ceq '' -and [string]$other.cold.party.rounds[1].turn.unit -cne '') "the same ends with another initiative ($seat): $got" }
$close = ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc $writer 'casts-together'); $got = Reason { & $readSave $close }; Check ($got -clike '*end within one round*') "casts whose ends would wait for each other are refused before any reload: $got"
$close = ConvertFrom-Json -InputObject (New-KmcOwnColdSample $kmc 'cav08-own-cold-03' 'casts-together'); $got = Reason { & $readCold $close }; Check ($got -clike '*end within one round*') "and in the reload as well: $got"
# The ward that answers after the load.
$hit = { param($e) $e.cold.party.answer }
Refuse $readCold $real 'The answer changes a feat loan' 'a changed loan owner carried through the last record of the share' {
    param($e)
    $p = $e.cold.party
    foreach ($snapshot in @($p.answer.after) + @($p.expiries | ForEach-Object { $_.world[0] })) {
        $borrower = Row $snapshot 'main'
        if (@($borrower.loans).Count) { $borrower.loans[0][1] = !$borrower.loans[0][1] }
    }
}
Refuse $readCold $real 'The answer changes a feat loan' 'another borrowed feat in place of the one before the answer' {
    param($e)
    (Row $e.cold.party.answer.after 'main').loans[0][0] = 'Outflank:flipped'
}
Refuse $readCold $real 'did not answer' 'a restored ward that stays silent' { param($e) $a = & $hit $e; $a.saves[0].reroll = $null; $a.saves[0].d20 = 10; $a.after = Copy-Evidence $a.before }
Refuse $readCold $real 'a second die at 4 more' 'an answer without its bonus' { param($e) $a = & $hit $e; $a.saves[0].stat = $a.saves[0].beforeWard }
Refuse $readCold $real 'a second die at 4 more' 'the Ward statistic is not an array' { param($e) $s = (& $hit $e).saves[-1]; $s.beforeWard=@($s.beforeWard) }
Refuse $readCold $real 'a second die at 4 more' 'a fifth point from the Ward' { param($e) $s = (& $hit $e).saves[-1]; $s.stat=$s.beforeWard+5 }
Refuse $readCold $real 'malformed Ward' 'the roll changed the sheet' { param($e) $s = (& $hit $e).saves[-1]; $s.sheet++ }
Refuse $readCold $real 'did not cost the immediate action' 'an answer that costs nothing' { param($e) Without (& $hit $e).after 'main' 'Window' }
Refuse $readCold $real 'did not cost the immediate action' 'an answer owed for twelve seconds' { param($e) $r = Effect (& $hit $e).after 'main' 'Window'; $r[4] = [double]$r[4] + 6 }
Refuse $readCold $real 'did not cost the immediate action' 'a window without the Swift action owed beside it' { param($e) Without (& $hit $e).after 'main' 'MountedCombatOwed' }
Refuse $readCold $real 'did not cost the immediate action' 'a debt that ends later than its window' { param($e) $r = Effect (& $hit $e).after 'main' 'MountedCombatOwed'; $r[4] = [double]$r[4] + 0.5 }
Refuse $readCold $real 'did not cost the immediate action' 'a debt of another caster' { param($e) $r = Effect (& $hit $e).after 'main' 'MountedCombatOwed'; $r[1] = $ids.second.id }
Refuse $readCold $real 'still holds a previously expired' 'a debt that outlives its six seconds' { param($e) $u = Row $e.cold.party.expiries[1].world[0] 'main'; $u.buffs = @($u.buffs) + ,(Effect (& $hit $e).after 'main' 'MountedCombatOwed') }
Refuse $readCold $real 'changed the Swift cooldown' 'a cooldown charged outside combat' { param($e) (& $hit $e).saves[0].swift[1] = 6 }
Refuse $readCold $real 'shows 0 on a d20' 'a die of nought' { param($e) (& $hit $e).saves[0].d20 = @(2, 0, 2) }
Refuse $readCold $real 'shows 21 on a d20' 'a die of twenty-one' { param($e) (& $hit $e).saves[0].d20 = @(21, 5, 21) }
Refuse $readCold $real 'did not answer' 'an answer of another ward' { param($e) (& $hit $e).saves[0].reroll = 'Danger Ward: Reflex' }
Refuse $readCold $real 'more or less than the one ward' 'another ally''s ward spent too' { param($e) $u = Row (& $hit $e).after 'second'; Without (& $hit $e).after 'second' 'PawWard'; $u.toggles = @($u.toggles | Where-Object { [string]$_[0] -cnotlike '*Reaction*' }) }
Refuse $readCold $real 'not a natural 20' 'an earlier save that passed without one' { param($e) $a = & $hit $e; $one = Copy-Evidence $a.saves[0]; $one.reroll = $null; $one.d20 = 12; $one.passed = $true; $a.saves = @($one) + @($a.saves) }
Refuse $readCold $real 'source, run or mode' 'a real-time run without the failed save' { param($e) $e.cold.party.PSObject.Properties.Remove('answer') }
foreach ($row in @(@('an effect lost over the load','loses the effect',{ param($s) Without $s 'owner' 'LionCall' }), @('an effect that ends later than saved','ends ',{ param($s) $r = Effect $s 'main' 'LionCall'; $r[4] = [double]$r[4] + 1 }),
    @('another caster after the load','loses the effect',{ param($s) (Effect $s 'main' 'PawWard')[1] = $ids.rider.id }), @('another source after the load','loses the effect',{ param($s) (Effect $s 'main' 'PawWard')[2] = 'other:' + ('a' * 32) }),
    @('a Challenge given back by the load','changes',{ param($s) (Pool $s 'rider' 'CavalierChallenge')[1] = 5 }), @('For the King spent by the load','changes',{ param($s) (Pool $s 'rider' 'CavalierLionKing')[1] = 0 }),
    @('a choice moved to another ally by the load','changes',{ param($s) (Choice $s 'main')[1] = $false; (Choice $s 'second')[1] = $true; $b = Effect $s 'main' 'PawReactionBuff'; Without $s 'main' 'PawReactionBuff'; $u = Row $s 'second'; $u.buffs = @($u.buffs) + ,$b }),
    @('a companion of somebody else','changes',{ param($s) (Row $s 'rider').pet = $ids.secondMount.id }), @('another level','changes',{ param($s) (Row $s 'second').level = 7 }), @('a feature doubled by the load','changes',{ param($s) $u = Row $s 'rider'; $u.features = @($u.features) + @($u.features[0]) }),
    @('a feature lost over the load','changes',{ param($s) $u = Row $s 'rider'; $u.features = @($u.features | Select-Object -Skip 1) }), @('an earned choice lost over the load','changes',{ param($s) $u = Row $s 'rider'; $u.picks = @($u.picks | Where-Object { $_ -cnotlike 'CavalierTacticianSelection:*' }) }), @('another hit point total','changes',{ param($s) (Row $s 'owner').hp = 1 }))) {
    Refuse $readCross $real $row[1] $row[0] { param($e) foreach ($s in & $states $e) { & $row[2] $s } }
}
Refuse $readCross $real 'does not read its own producer' 'another Manual' { param($e) $e.producer.checkpoint.manual.sha256 = 'e' * 64 }
Refuse $readCross $real 'does not read its own producer' 'a producer without a save step' { param($e) $e.producer.plan.steps = @() }
Refuse $readCross $real 'serialized game clock' 'a clock the save run never wrote' { param($e) $e.cold.party.savedGameSeconds = [double]$e.cold.party.savedGameSeconds - 2 }
Refuse $readCross $real 'brought back another pair' 'the other cavalier in the saddle' { param($e) foreach ($q in $e.cold.party.first.pairs[0], $e.cold.party.pairSeen.pairs[0]) { $q.rider = $ids.second.id; $q.mount = $ids.secondMount.id } }
Refuse $readCross $real 'not one pair that came back' 'a first-frame pair different from the one observed' { param($e) $e.cold.party.pairSeen.pairs[0].id = '8' * 32 }
Refuse $readCross $real 'brought back another pair' 'the same two as a new pair' {
    param($e) foreach ($pair in $e.cold.party.first.pairs[0],$e.cold.party.pairSeen.pairs[0]) { $pair.id = '8' * 32 }
}

# Turn by turn.
Refuse $readCold $turns 'finalized pair' 'a third party activation' { param($e) $e.cold.party.endedPair[0]=$ids.main.id }
Refuse $readCold $turns 'finalized pair' 'no final activation' { param($e) $e.cold.party.endedPair[2]=0 }
Refuse $readCold $turns 'finalized pair' 'still active' { param($e) $e.cold.party.endedPair[3]=$false }
Refuse $readCold $turns 'finalized pair' 'partner context left' { param($e) $e.cold.party.endedPair[4]=$false }
Refuse $readCold $turns 'not set and restored' 'a preference that was not returned' { param($e) $e.cold.party.mode[2] = $false }
foreach ($slot in 0..3) {
    Refuse $readCold $turns 'not set and restored' "an empty preference array in slot $slot" { param($e) $e.cold.party.mode[$slot] = @() }
    Refuse $readCold $turns 'not set and restored' "a string preference in slot $slot" { param($e) $e.cold.party.mode[$slot] = 'true' }
}
foreach ($seat in 'order-0','order-r0') {
    $stopped = ConvertFrom-Json -InputObject (New-KmcOwnColdSample $kmc 'cav08-own-cold-03' ("stop-" + $seat))
    Check ($stopped.cold.party.rounds[-1].turn.unit -ceq $ids.rider.id) "the truncated fixture ends on the rider ($seat)"
    Refuse $readCold $stopped 'outside the mounted pair' "a terminal rider turn ($seat)" { param($e) }
}
# The last round in which an effect of one unit is still there, as the index of the first row without it.
function First-Without($Rows, [string]$Name, [string]$Like) { for ($i = 1; $i -lt $Rows.Count; $i++) { if ($null -eq (Effect $Rows[$i].state $Name $Like)) { return $i } }; return $Rows.Count }
Check ($turns.cold.party.rounds[0].state.roster.Count -eq 8 -and
    @($turns.cold.party.rounds.turn.unit | Sort-Object -Unique).Count -eq 7) 'eight native combatants share seven turns'
Refuse $readCold $turns 'another combat roster' 'a missing partner in one raw roster' {
    param($e) $state = $e.cold.party.rounds[0].state
    $state.roster = @($state.roster | Where-Object { $_ -cne $ids.riderMount.id })
}
Refuse $readCold $turns 'another combat roster' 'a missing partner in the final roster' {
    param($e) $state = $e.cold.party.final
    $state.roster = @($state.roster | Where-Object { $_ -cne $ids.riderMount.id })
}
Refuse $readCold $turns 'independent turn' 'a separate mount turn in the initial partial round' {
    param($e) $e.cold.party.rounds[0].turn.unit = $ids.riderMount.id
}
# Choose a real ordering from the synthetic runs above. A turn snapshot may precede the tick.
# Keep the ward past both that turn and the next snapshot to test the late boundary independently.
$testedWard = $false
foreach ($case in $wardCases) {
    $rows = $case.cold.party.rounds
    $start = First-Without $rows 'riderMount' 'PawWard'
    if ($start -ge $rows.Count -or $rows[$start].turn.unit -cne $ids.rider.id) { continue }
    $stop = $start + 1
    while ($stop -lt $rows.Count -and $rows[$stop].turn.unit -cne $ids.second.id) { $stop++ }
    if ($stop -lt $start + 2 -or $stop -ge $rows.Count) { continue }
    Refuse $readCold $case 'outlived the turn' 'the mounted ward left until the later caster turn' {
        param($e)
        $earlier = $e.cold.party.rounds[$start - 1].state
        for ($i = $start; $i -lt $stop; $i++) {
            $horse = Row $e.cold.party.rounds[$i].state 'riderMount'
            $horse.buffs = @($horse.buffs) + ,(Effect $earlier 'riderMount' 'PawWard')
            $horse.toggles = @( (Row $earlier 'riderMount').toggles )
        }
    }
    $testedWard = $true
    break
}
Check $testedWard 'a partner ward comes due on its rider before the next eligible caster turn'
Refuse $readCold $turns 'not a record of turn-based combat' 'a turn outside turn-based combat' { param($e) $e.cold.party.rounds[3].state.turnBased = $false }
Refuse $readCold $turns 'not a record of turn-based combat' 'a final record in real time' { param($e) $e.cold.party.final.turnBased = $false; $e.cold.party.final.inCombat = $false }
Refuse $readCold $turns 'two recorded turns' 'a unit with two turns in a round' { param($e) $e.cold.party.rounds[1].turn.unit = $e.cold.party.rounds[0].turn.unit }
Refuse $readCold $turns 'leaves out' 'a round that is missing around an end' { param($e) $p = $e.cold.party; $rows = @($p.rounds); $r = $rows[(First-Without $rows 'main' 'PawWard')].turn.round; $p.rounds = @($rows | Where-Object { $_.turn.round -ne $r }) }
Refuse $readCold $turns 'leaves out' 'one turn that is missing around an end' { param($e) $p = $e.cold.party; $rows = @($p.rounds); $at = First-Without $rows 'main' 'PawWard'; $p.rounds = @(for ($i = 0; $i -lt $rows.Count; $i++) { if ($i -ne $at) { $rows[$i] } }) }
# A unit that is left out of every round: the order of the others still looks whole. His Call is due in his own turn; here it stays until the Lion's next one.
$quiet = { param($e) $p = $e.cold.party; $rows = @($p.rounds); $at = First-Without $rows 'main' 'LionCall'; $call = Effect $p.later 'main' 'LionCall'; for ($i = $at; $i -lt $rows.Count -and $rows[$i].turn.unit -cne $ids.rider.id; $i++) { $u = Row $rows[$i].state 'main'; $u.buffs = @($u.buffs) + ,$call }; $p.rounds = @($rows | Where-Object { $_.turn.unit -cne $ids.main.id }) }
Refuse $readCold $turns 'has no turn of' 'the main character without a turn in any round, and his Call gone a turn late' $quiet
Refuse $readCold $turns 'another combat roster' 'the same with him left out of the game''s own list too' { param($e) & $quiet $e; foreach ($row in $e.cold.party.rounds) { $row.state.roster = @($row.state.roster | Where-Object { $_ -cne $ids.main.id }) } }
Refuse $readCold $turns 'another combat roster' 'a duplicate ridden horse in the combat roster' { param($e) foreach ($row in $e.cold.party.rounds) { $row.state.roster = @($row.state.roster) + $ids.riderMount.id } }
Refuse $readCold $turns 'outlived the turn' 'a call that first goes a round late' { param($e) $rows = @($e.cold.party.rounds); $at = First-Without $rows 'main' 'ShakeItOff'; $round = $rows[$at].turn.round; $from = $rows[$at - 1].state; foreach ($row in $rows) { if ($row.turn.round -in @($round, ($round + 1)) -and $null -eq (Effect $row.state 'main' 'ShakeItOff')) { $u = Row $row.state 'main'; $u.buffs = @($u.buffs) + ,(Effect $from 'main' 'ShakeItOff'); $u.loans = @((Row $from 'main').loans) } } }
Refuse $readCold $turns 'stops before' 'a run that stops early' {
    param($e)
    $p = $e.cold.party; $p.rounds = @($p.rounds | Select-Object -First 21); $last = $p.rounds[20].state
    $p.final = Copy-Evidence $p.later
    foreach ($f in 'inCombat','turnBased','peaceful','roster','turnStart','gameSeconds','frame') { $p.final.$f = $last.$f }
    $p.final | Add-Member -NotePropertyName turn -NotePropertyValue (Copy-Evidence $p.rounds[20].turn)
}
Refuse $readCold $turns 'predates the last quiet' 'combat before the final quiet frame' { param($e) $p=$e.cold.party; $p.rounds[0].state.frame = $p.later.frame - 1 }
Refuse $readCold $turns 'predates the last quiet' 'combat before the final quiet time' { param($e) $p=$e.cold.party; $p.rounds[0].state.gameSeconds = $p.later.gameSeconds - 0.001 }
Refuse $readCold $turns 'Missing final turn' 'no final actor sample' { param($e) $e.cold.party.final.PSObject.Properties.Remove('turn') }
Refuse $readCold $turns 'last observed turn' 'final actor swapped at the same instant' { param($e) $e.cold.party.final.turn.unit = $ids.rider.id }
Refuse $readCold $turns 'last observed turn' 'final round changed' { param($e) $e.cold.party.final.turn.round++ }
Refuse $readCold $turns 'last observed turn' 'final controller replaced' { param($e) $e.cold.party.final.turn.token++ }
Refuse $readCold $turns 'last observed turn' 'string controller token' { param($e) $e.cold.party.final.turn.token = [string]$e.cold.party.final.turn.token }
Refuse $readCold $turns 'last observed turn' 'wrapped terminal turn' { param($e) $e.cold.party.final.turn = @($e.cold.party.final.turn) }
Refuse $readCold $turns 'last observed turn' 'different final turn start' { param($e) $e.cold.party.final.turnStart -= 0.0001 }
Refuse $readCold $turns 'last observed turn' 'final frame before last observation' { param($e) $e.cold.party.final.frame = $e.cold.party.rounds[-1].state.frame - 1 }
Refuse $readCold $turns 'comes back on turn' 'an expired Call reappears' {
    param($e)
    $p = $e.cold.party; $at = First-Without $p.rounds 'main' 'LionCall'
    $u = Row $p.rounds[$at + 1].state 'main'; $u.buffs = @($u.buffs) + ,(Effect $p.later 'main' 'LionCall')
}
# The lent feat of the rider's own mount ends in the rider's turn; here it is already gone two turns before, on a stranger's.
Refuse $readCold $turns 'not in one of its holder or caster' 'an effect gone on a stranger''s turn' { param($e) $rows = @($e.cold.party.rounds); $at = First-Without $rows 'riderMount' 'ShakeItOff'
    # It stays through the rider's turn and the next one, and is first gone in the turn after that, whose unit is neither of the two.
    $share = Effect $e.cold.party.later 'riderMount' 'ShakeItOff'; $loans = @((Row $e.cold.party.later 'riderMount').loans)
    for ($i = $at; $i -lt $at + 2; $i++) { $u = Row $rows[$i].state 'riderMount'; $u.buffs = @($u.buffs) + ,$share; $u.loans = $loans } }
Refuse $readCold $turns 'lacks' 'a call that ends a round early' { param($e) $rows = @($e.cold.party.rounds); Without $rows[(First-Without $rows 'main' 'LionCall') - 8].state 'main' 'LionCall' }
Refuse $readCold $turns 'another pair: its mount' 'another mount under the rider during a turn' { param($e) $e.cold.party.rounds[9].state.pairs[0].mount = $ids.secondMount.id }
Refuse $readCold $turns 'another pair: its id' 'a new pair of the same two during a turn' { param($e) $e.cold.party.rounds[9].state.pairs[0].id = '8' * 32 }

Refuse $readCold $turns 'opening round' 'an entire missing opening round' {
    param($e)
    $p = $e.cold.party
    $p.rounds = @($p.rounds | Where-Object { $_.turn.round -gt 1 })
}

# ---- 4. the launcher's two admission blocks on a sandbox lab
$lab = Join-Path ([IO.Path]::GetTempPath()) ('kmc-own-lab-' + [guid]::NewGuid().ToString('N')); $realSha = ${function:Get-KmcSha256}; $pinned = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'
# The foundation Manual's bytes do not belong here: one marker file answers with its pinned hash, every other hash is real.
function Get-KmcSha256([string]$Path) { if ([IO.File]::Exists($Path) -and (Get-Item -LiteralPath $Path).Length -eq 10 -and [IO.File]::ReadAllText($Path) -ceq 'FOUNDATION') { $pinned } else { & $realSha -Path $Path } }
function Get-KmcWorkflowBudgetId([string]$Value) { 'sandbox' }
function Read-KmcWorkflowBudget($Root, $Id) { [pscustomobject]@{ Record = (Read-KmcJson (Join-Path $lab 'budget.json')) } }
$launcherFile = Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'; $ast = [Management.Automation.Language.Parser]::ParseFile($launcherFile, [ref]$null, [ref]$null)
function Block([string]$Assignment) {
    $found = @($ast.FindAll({ param($node) $node -is [Management.Automation.Language.IfStatementAst] -and @($node.Clauses[0].Item2.Statements | Where-Object { $_.Extent.Text.StartsWith($Assignment, [StringComparison]::Ordinal) }).Count -eq 1 }, $true)); if ($found.Count -ne 1) { throw "The launcher's '$Assignment' block is not found once." }
    $lines = foreach ($statement in $found[0].Clauses[0].Item2.Statements) { if ($statement.Extent.Text.Contains("'runtime staging root'")) { break }; $statement.Extent.Text }
    [scriptblock]::Create('param($labRoot,$Scenario,$RunId,$PersistenceSourceRunId,$ExpectedPersistenceSourceSha256,$PackagePath,$f1Budget,$manifest,$cavalierColdSource,$repoRoot) ' + (@($lines) -join "`n") + "`n" + $Assignment.TrimEnd('='))
}
$admit = Block '$cavalierColdSource='; $recheck = Block '$currentColdSource='
function Write-Lab([string]$Path, $Value) { $full = Join-Path $lab $Path; [void][IO.Directory]::CreateDirectory((Split-Path -Parent $full)); [IO.File]::WriteAllText($full, $(if ($Value -is [string]) { $Value } else { ConvertTo-Json -InputObject $Value -Depth 40 })) }
function New-Lab([string]$Run, [scriptblock]$Mutate = $null) {
    if (Test-Path -LiteralPath $lab) { Remove-Item -LiteralPath $lab -Recurse -Force }
    $case = ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $saved -Depth 40 -Compress); $token = 'c' * 64; $mvid = '292c1e9e-3a36-4204-8808-2de48794d299'; $root = Join-Path $lab "runtime-staging\persistence-$Run"
    Write-Lab "runtime-staging/persistence-$Run/Saved Games/Manual_1_KMC_CAV.zks" 'FOUNDATION'; Write-Lab "runtime-staging/persistence-$Run/Saved Games/$script:KmcOwnLeaf" "own manual $Run"; Write-Lab "runtime-staging/$Run/package.zip" 'package bytes'; Write-Lab 'package.zip' 'package bytes'
    $cold = $case.game.cavalierIsolatedCold; $cp = $cold.combatFixture.checkpoint.manual; $file = Join-Path $root "Saved Games\$script:KmcOwnLeaf"; $cp.sha256 = Get-KmcSha256 $file; $cp.length = (Get-Item -LiteralPath $file).Length; $cold.combatFixture.runId = $Run
    $source = $case.request.cavalierCold; $source.manual | Add-Member -NotePropertyMembers @{ fileName = 'Manual_1_KMC_CAV.zks'; length = 10 }; $package = Get-KmcSha256 (Join-Path $lab 'package.zip')
    $ident = @{ runId = $Run; scenario = 'cavalier-plan'; transactionToken = $token; commit = ('a' * 40); dllSha256 = ('b' * 64); dllMvid = $mvid }
    $m = @{ manifest = @{ packageSha256 = $package; commit = ('a' * 40); dllSha256 = ('b' * 64); dllMvid = $mvid }; request = $ident + @{ evidenceRoot = (Join-Path $lab "runtime-evidence\$Run"); cavalierCold = $source; cavalierPlan = (Get-KmcCavalierPlanSelection $Run) }
        game = $ident + @{ status = 'PASS'; saveRequestCount = 1; loadRequestCount = 1; cavalierIsolatedCold = $cold }; final = $ident + @{ status = 'PASS'; errors = @(); modsRestored = $true; saveProtectionPassed = $true }
        mods = @{ stagingMode='live-clone-plus-kmc-overlay'; beforeDigest='4'*64; restoredDigest='4'*64; runId = $Run; token = $token; phase = 'restored'; frozenPackage = (Join-Path $lab "runtime-staging/$Run/package.zip"); packageSha256 = $package }
        combined = @{ mode='no-save-v1'; baselineImmutable=$true; workingRestored=$true; saveWriteAllowlistPassed=$true; startupSmokeScenario='cavalier-plan'; runId = $Run; token = $token; phase = 'restored'; modsRestored = $true; saveProtectionPassed = $true; restoredModsDigest = ('4' * 64); modsDigestBefore = ('4' * 64); restoredSaveInventoryDigest = ('3' * 64); saveInventoryDigestBefore = ('3' * 64); restorationErrors = @() }
        settled = @{ runId = $Run; profileRestoredAndVerified = $true }; budget = @{ entries = @(@{ kind = 'native'; launch = $true; batchKey = 'cavalier-plan/own-save'; selection = "cavalier-plan/own-save/launch/$Run"; status = 'completed' }) }
        inventory = @{ runId = $Run; root = $root; unexpectedLeaves = @(); savedGames = @(@{ name = 'Manual_1_KMC_CAV.zks'; directory = $false; length = 10; sha256 = $pinned }, @{ name = $script:KmcOwnLeaf; directory = $false; length = $cp.length; sha256 = $cp.sha256 }) }; pin = $cp.sha256 }
    if ($Mutate) { & $Mutate $m }
    Write-Lab 'package.zip.manifest.json' $m.manifest; Write-Lab 'budget.json' $m.budget; Write-Lab "runtime-evidence/$Run/runtime-request.json" $m.request; Write-Lab "runtime-evidence/$Run/runtime-game-result.json" $m.game
    $m.final.gameResultSha256 = Get-KmcSha256 (Join-Path $lab "runtime-evidence/$Run/runtime-game-result.json"); Write-Lab "runtime-evidence/$Run/runtime-result.json" $m.final; Write-Lab "runtime-evidence/$Run/cavalier-profile-settled.json" $m.settled; Write-Lab "runtime-evidence/$Run/isolated-campaign-root.json" $m.inventory
    Write-Lab "runtime-state/transactions/$Run.json" $m.mods; Write-Lab "runtime-state/run-transactions/$Run.json" $m.combined; $m.pin
}
function Admit($Block, [string]$Consumer, [string]$Producer, [string]$Pin, $First = $null) { $package = Join-Path $lab 'package.zip'; & $Block $lab 'cavalier-own-cold' $Consumer $Producer $Pin $package ([pscustomobject]@{ Record = (Read-KmcJson (Join-Path $lab 'budget.json')) }) (Read-KmcJson ($package + '.manifest.json')) $First 'unused' }
try {
    foreach ($pair in @(@('cav08-own-cold-01','cav08-plan-own-save-01'),@('cav08-own-cold-02','cav08-plan-own-save-02'),@('cav08-own-cold-03','cav08-plan-own-save-01'),@('cav08-own-cold-04','cav08-plan-own-save-02'))) {
        $pin = New-Lab $pair[1]; $script:admitted = $null; $got = Reason { $script:admitted = Admit $admit $pair[0] $pair[1] $pin; $null = Admit $recheck $pair[0] $pair[1] $pin $script:admitted }
        Check ($got -ceq '' -and $script:admitted.request.manual.sha256 -ceq $pin -and $script:admitted.request.manual.fileName -ceq $script:KmcOwnLeaf -and $script:admitted.request.chargeTargetId -ceq $ids.'t-kept'.id) "$($pair[0]) admits its settled producer $($pair[1]), before staging and under the lock$(if ($got) { ' -- ' + $got })"
    }
    foreach ($case in @(@('another package', { param($m) $m.manifest.packageSha256 = 'd' * 64 }), @('another commit', { param($m) $m.manifest.commit = 'e' * 40 }), @('another DLL', { param($m) $m.manifest.dllSha256 = 'e' * 64 }), @('another transaction', { param($m) $m.game.transactionToken = 'd' * 64 }),
        @('an unsettled Mods transaction', { param($m) $m.mods.phase = 'active' }), @('an unsettled run transaction', { param($m) $m.combined.phase = 'prepared' }), @('an unverified settlement', { param($m) $m.settled.profileRestoredAndVerified = $false }), @('a failed producer', { param($m) $m.final.status = 'FAIL' }),
        @('a launch that did not complete', { param($m) $m.budget.entries[0].status = 'failed' }), @('two launches', { param($m) $m.budget.entries = @($m.budget.entries) + @($m.budget.entries) }), @('a producer of another scenario', { param($m) foreach ($r in $m.request,$m.game,$m.final) { $r.scenario = 'cavalier-party-save' } }),
        @('wrong staging mode', { param($m) $m.mods.stagingMode = 'base-game-only-kmc' }),
        @('independent Mods mismatch', { param($m) $m.mods.restoredDigest = '3'*64 }),
        @('contradictory working restoration', { param($m) $m.combined.workingRestored = $false }),
        @('missing baseline check', { param($m) $m.combined.Remove('baselineImmutable') }),
        @('untyped allowlist check', { param($m) $m.combined.saveWriteAllowlistPassed = 1 }),
        @('another transaction scenario', { param($m) $m.combined.startupSmokeScenario = 'cavalier-public-base' }),
        @('an unnamed plan launch', { param($m) $m.budget.entries[0].selection = "cavalier-plan/-/launch/$writer" }),
        @('a different plan key', { param($m) $m.budget.entries[0].batchKey = 'cavalier-plan/paw-base' }),
        @('a non-launch entry', { param($m) $m.budget.entries[0].launch = $false }),
        @('an extra launch under another plan', { param($m) $m.budget.entries += @{ kind = 'native'; launch = $true; batchKey = 'cavalier-plan/paw-base'; selection = "cavalier-plan/paw-base/launch/$writer"; status = 'completed' } }),
        @('another recorded Manual', { param($m) $m.inventory.savedGames[1].sha256 = 'd' * 64 }), @('two native writes', { param($m) $m.game.saveRequestCount = 2 }), @('evidence its reader refuses', { param($m) $m.game.cavalierIsolatedCold.combatFixture.checkpoint.writes = 2 }))) {
        $pin = New-Lab $writer $case[1]; $got = Reason { Admit $admit 'cav08-own-cold-01' $writer $pin }; $pin = New-Lab $writer; $first = Admit $admit 'cav08-own-cold-01' $writer $pin; $null = New-Lab $writer $case[1]; $late = Reason { Admit $recheck 'cav08-own-cold-01' $writer $pin $first }
        Check ($got -cne '' -and $late -cne '') "the launcher refuses $($case[0]), before staging and under the lock ($($got.Substring(0, [Math]::Min(120, $got.Length))))"
    }
    $pin = New-Lab $writer; Write-Lab "runtime-staging/persistence-$writer/Saved Games/$script:KmcOwnLeaf" 'other bytes'; Check ((Reason { Admit $admit 'cav08-own-cold-01' $writer $pin }) -cne '') 'changed bytes of the Manual are refused'
    $pin = New-Lab $writer; Check ((Reason { Admit $admit 'cav08-own-cold-02' $writer $pin }).Contains('does not belong') -and (Reason { Admit $admit 'cav08-own-cold-01' $writer ('d' * 64) }) -cne '' -and (Reason { Assert-KmcStrikeProducerPackage $lab 'cav08-own-cold-02' $writer (Join-Path $lab 'package.zip') (Read-KmcJson (Join-Path $lab 'package.zip.manifest.json')) }).Contains('does not belong')) 'a producer outside the pairing and another pinned Manual are refused'
} finally { ${function:Get-KmcSha256} = $realSha; if (Test-Path -LiteralPath $lab) { Remove-Item -LiteralPath $lab -Recurse -Force } }

# ---- registration: every list that names the party's cold run names this one beside it, and the save step's leaf and operation stand once each
foreach ($rel in 'Invoke-KingmakerRuntimeScenario.ps1','RuntimeHarness.Common.ps1','CavalierDisplay.ps1','PersistenceProfileProtection.ps1','Recover-KmcPersistenceProfile.ps1','Test-RuntimeGameResult.ps1','Test-RuntimeRequest.ps1','Test-RuntimeResult.ps1') {
    $source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "runtime/$rel")); $lists = [regex]::Matches($source, "'cavalier-strike-cold','cavalier-party-cold'(,'cavalier-own-cold')?"); Check ($lists.Count -gt 0 -and @($lists | Where-Object { -not $_.Groups[1].Success }).Count -eq 0) "$rel names the own cold run in each of its $($lists.Count) cold list(s)"
}
$launcher = [IO.File]::ReadAllText($launcherFile); $result = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeResult.ps1')); $game = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeGameResult.ps1')); $request = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeRequest.ps1'))
Check ([regex]::Matches($launcher, 'own-manual-save').Count -eq 1 -and $launcher.Contains("if (`$Scenario -ceq 'cavalier-plan' -and (Test-KmcOwnWriter `$actualRunId)) { `$coldOperations += 'own-manual-save' }") -and [regex]::Matches($launcher, [regex]::Escape('-OwnCheckpoint:($Scenario -ceq ''cavalier-own-cold'')')).Count -eq 2 -and [regex]::Matches($launcher, [regex]::Escape('elseif ($Scenario -ceq ''cavalier-own-cold'') { $script:KmcOwnLeaf }')).Count -eq 2) 'the launcher declares the one operation for the writer alone and the cold run''s leaf in both places'
Check ($result.Contains('Assert-KmcCavalierOwnCold $request $coldGame.cavalierIsolatedCold $producerGame.cavalierIsolatedCold.combatFixture') -and $result.Contains("if (`$request.scenario -ceq 'cavalier-own-cold') { Assert-KmcCavalierOwnColdEvidence") -and $game.Contains("if (`$request.scenario -ceq 'cavalier-own-cold') { Assert-KmcCavalierOwnColdEvidence") -and $request.Contains("throw 'Wrong own producer.'")) 'the request, game-result and final readers hold the own readers'
# The readers' own dispatch, executed from their source: the two plain ones, and the final reader's comparison with its binding to the package.
$resultAst = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'runtime/Test-RuntimeResult.ps1'), [ref]$null, [ref]$null); $gameAst = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'runtime/Test-RuntimeGameResult.ps1'), [ref]$null, [ref]$null)
$bodies = @(foreach ($tree in $gameAst, $resultAst) { @($tree.FindAll({ param($n) $n -is [Management.Automation.Language.IfStatementAst] -and $n.Clauses[0].Item1.Extent.Text -ceq "`$request.scenario -ceq 'cavalier-own-cold'" -and $n.Clauses[0].Item2.Extent.Text.Contains('Assert-KmcCavalierOwnCold') }, $true)) })
$final = @($resultAst.FindAll({ param($n) $n -is [Management.Automation.Language.IfStatementAst] -and @($n.Clauses | Where-Object { $_.Item1.Extent.Text -ceq '$ownReload' -and $_.Item2.Extent.Text.Contains('Assert-KmcCavalierOwnCold') }).Count -eq 1 }, $true)); Check ($bodies.Count -eq 2 -and $final.Count -eq 1) 'each reader holds one dispatch of the own cold run'
$final = [scriptblock]::Create('param($request,$coldGame,$producerGame,$PackagePath) ' + @($final[0].Clauses | Where-Object { $_.Item1.Extent.Text -ceq '$ownReload' })[0].Item2.Extent.Text.Trim('{','}'))
$plainly = @(foreach ($body in $bodies) { [scriptblock]::Create('param($request,$co,$coldGame) ' + $body.Extent.Text) })
foreach ($case in @($real, $turns)) {
    $good = Copy-Evidence $case; $bad = Copy-Evidence $case; $bad.cold.party.later.pairs[0].seated = $false
    $took = @(foreach ($one in $plainly) { (Reason { & $one $good.request $good.cold ([pscustomobject]@{ cavalierIsolatedCold = $good.cold }) }) -ceq '' }); $refused = @(foreach ($one in $plainly) { (Reason { & $one $bad.request $bad.cold ([pscustomobject]@{ cavalierIsolatedCold = $bad.cold }) }).Contains('off his saddle') })
    Check ($took -cnotcontains $false -and $refused -cnotcontains $false -and $took.Count -eq 2) "both readers accept and refuse $($case.request.runId) by its own reader"
}
$bound = @{ calls = 0 }; function Assert-KmcStrikeProducerPackage { $bound.calls++ }
$package = [pscustomobject]@{ dllMvid = 'm'; dllSha256 = 'd'; commit = 'c' }
function Read-KmcJson([string]$Path) {
    if ($Path -ceq 'package.zip.manifest.json') { return $package }
    if ($Path -ceq (Join-Path $producerDir 'runtime-loader-inventory.json')) { return $e.writerProof }
    if ($Path -ceq (Join-Path (Split-Path -Parent $coldGameResult) 'runtime-loader-inventory.json')) { return $e.readerProof }
    throw "Unexpected fixture read $Path"
}
function New-OwnProof([string]$Id,[string]$Scenario,[int]$ProcessId) {
    [pscustomobject]@{ runId=$Id; scenario=$Scenario; commit='c'; dllMvid='m'; dllSha256='d'; branch='offline'
        evidenceKind='runtime-loader-inventory'; status='PASS'
        observations=[pscustomobject]@{ capturedInNativeProcess=$true; processId=$ProcessId
            modEntries=@([pscustomobject]@{ id='KingmakerMountedCombat' }); loadedAssemblies=@() } }
}
function Finally-Read([scriptblock]$Edit) {
    # The synthetic world adds no foreign grants. Exercise the actual minimal
    # branch with separate writer and reader witnesses in the extracted dispatch.
    $e = Copy-Evidence $real
    $e.request | Add-Member -NotePropertyMembers @{ dllMvid='m'; dllSha256='d'; commit='c'; branch='offline' }
    $e.request.runId = 'cav08-own-cold-09'
    $e.producer.runId = $e.request.cavalierCold.producerRunId = 'cav08-plan-own-save-05'
    $producerDir = Join-Path $PSScriptRoot 'synthetic-writer'
    $coldGameResult = Join-Path $PSScriptRoot 'synthetic-reader/runtime-game-result.json'
    $e | Add-Member -NotePropertyMembers @{ writerProof=(New-OwnProof $e.producer.runId 'cavalier-plan' 11); readerProof=(New-OwnProof $e.request.runId 'cavalier-own-cold' 12) }
    $party = $e.cold.party
    foreach ($state in $e.producer.plan.steps[0].result.atSave,$e.producer.plan.steps[0].result.committed,$party.first,$party.settled,$party.later,$party.final) {
        foreach ($unit in $state.units) {
            if ($unit.id -ceq $party.hostile) { $unit.blueprint = 'AnimalCompanionUnitMammoth:e7aa96d15a45238438ae4cfb476f6bb9' }
        }
        if (!$state.PSObject.Properties['grants']) { $state | Add-Member -NotePropertyName grants -NotePropertyValue @() }
    }
    & $Edit $e
    return Reason { & $final $e.request ([pscustomobject]@{ processId=12; cavalierIsolatedCold = $e.cold }) ([pscustomobject]@{ processId=11; cavalierIsolatedCold = [pscustomobject]@{ combatFixture = $e.producer } }) 'package.zip' }
}
Check ((Finally-Read { }) -ceq '' -and $bound.calls -eq 1 -and (Finally-Read { param($e) $e.request.commit = 'x' }).Contains('Cold candidate changed') -and (Finally-Read { param($e) (Row $e.cold.party.first 'second').level = 3 }).Contains('changes')) 'the final reader binds the own cold run to its package and producer and compares the two'
Check ((Finally-Read { param($e) $e.writerProof.observations.processId=12 }).Contains('Wrong OWN loader run or process')) 'the writer process must own its inventory'
Check ((Finally-Read { param($e) $e.readerProof.observations.processId=11 }).Contains('Wrong OWN loader run or process')) 'the reader process must own its inventory'
Write-Host "Cavalier own state over a save: PASS=$script:pass FAIL=$script:fail (offline and synthetic; not native evidence)"
if ($script:fail) { exit 1 }
