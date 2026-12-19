# Sprint 08C: the rules of the Cavalier qualification ledger (docs/missions/cavalier/SPRINT-08C-LEDGER.json). Dot-sourced by
# scripts/Test-CavalierVerdict.ps1. It reads the ledger, the lab's evidence and git; it writes nothing and starts nothing but git.
#
# A ledger claims, the evidence decides. A claim the evidence does not carry is a refusal and makes the ledger invalid. An honest lack is a gap
# and means HOLD. "CONSIDER FOR RELEASE" needs no refusal and no gap. Human acceptance and publication are the owner's, whatever comes out here.

# ---- What must have been seen, from the charter's matrix Q01 to Q12 and its rule that all twelve pairs of path and order are played (C12).
# id | path | order | mode (RT, TB or -) | P a positive point, C a negative control | the selections that can show it | what is seen
# A selection is plan/<name> for a native plan, manual/<step> for a step of the play sheet, else the scenario's name. Several mean any of them.
# No selection means that nothing written so far can show the point: the ledger then names the gap under "uncovered". Whoever writes a new
# plan or scenario adds its name here, in a reviewed change.
$KmcVerdictTable = @'
Q01.sword|base|Sword|-|P|cavalier-public-create|a human Sword with a Horse, from the public class list
Q01.paw|Gendarme|Paw|-|P|cavalier-public-create|a halfling Gendarme of the Paw with one Riding Dog
Q01.switch|Gendarme|Paw|-|P|cavalier-public-create|the order changed and changed back in the preview, then committed
Q01.hire|-|-|-|P|cavalier-public-create|the native level-up window of a hire lists the class once
Q01.race|base|Paw|-|C|cavalier-public-create|a human is refused the Paw with its reason
Q01.pet|-|-|-|C|cavalier-isolated-paladin|an occupied or unsuitable companion is refused with its reason
Q01.screen|-|-|-|P|manual/M1|the creation screens, the pet's level-up screen and hiring, looked at by a person
Q02.continue|base|-|-|P|cavalier-isolated-paladin|an existing supported companion goes on and advances once
Q02.cold|-|-|-|P|cavalier-public-cold|owners, pets, ranks and action bar after a cold load, then one more level
Q02.after|-|-|-|P||a companion class taken after Cavalier
Q02.twenty|-|-|-|P||a level 20 pair after a cold load
Q02.travel|-|-|-|P|manual/M2|from the world map into an encounter with the pair
Q02.bond|-|-|-|C|cavalier-isolated-paladin|the Paladin's bond and an unsuitable pet give no second companion
Q03.two|-|-|RT|P|plan/marks-l12|two riders mark one foe, each with his own mark and daily use
Q03.threat|-|-|RT|P|plan/marks-l12|the level 12 armor class penalty follows threat near a third attacker
Q03.drop|-|-|RT|P|plan/marks-l12|one caster drops, the fight ends, a rest returns the uses
Q03.turns|-|-|TB|P|plan/marks-l12|the same marks in turn-based combat
Q03.bystander|-|-|RT|C|plan/marks-l12|nothing for the pet or a bystander, and no penalty left behind
Q03.foot|-|-|RT|C|plan/marks-l12|an unmounted Cavalier
Q04.low|base|Sword|RT|P|cavalier-strike-low|the charge at level 3, and nothing of it at level 2
Q04.mighty|base|Sword|RT|P|plan/mighty-l11|Mighty Charge at 11 with its threat range and maneuvers
Q04.pounce|-|-|RT|P|cavalier-strike-pounce|a Pounce after the charge strike
Q04.rider|-|-|TB|P|plan/charge-tb|the rider first in initiative
Q04.mount|-|-|TB|P|plan/charge-tb|the mount first in initiative
Q04.aoo|-|-|TB|P|plan/charge-tb|an opportunity attack on the charge
Q04.miss|base|Sword|RT|C|plan/mighty-l11|a miss gives no maneuver
Q04.later|base|Sword|RT|C|plan/mighty-l11|a later hit has no wider threat range, trip or bull rush
Q04.cancel|-|-|RT|C|cavalier-strike-stop|a stopped charge
Q04.ordinary|-|-|RT|C|cavalier-strike-ranger|an ordinary rider
Q05.base|base|Sword|RT|P|plan/supreme-l20|Supreme Charge: hit, critical, failed threat, precision, energy, longspear
Q05.sword|base|Sword|RT|P|plan/sword-l20|the Sword's own part once, with Supreme Charge
Q05.gendarme|Gendarme|Sword|RT|P||Transfixing Charge with the Sword's own part
Q05.turns|-|-|TB|P|plan/charge-tb|a capstone charge in turn-based combat
Q05.other|Gendarme|Lion|RT|C|plan/gendarme-l20|Transfixing Charge of a rider without the Sword
Q05.stun|Gendarme|Lion|RT|C|plan/gendarme-l20|a Gendarme neither stuns nor staggers
Q06.call|base|Lion|RT|P|plan/lion-call|Lion's Call, two calls at once, and their end
Q06.calltb|base|Lion|TB|P|plan/lion-call|Lion's Call and For the King in turn-based combat
Q06.shield|base|Lion|RT|P|plan/lion-shield|Shield of the Liege beside and away, For the King
Q06.share|base|-|RT|P|cavalier-tactician-life|a shared feat, its end, and a retraining during it
Q06.gendarme|Gendarme|Lion|RT|P||the Lion's abilities of a Gendarme
Q06.edge|base|Lion|RT|C||Lion's Call just inside and just outside 60 feet
Q06.noshare|Gendarme|Lion|-|C|plan/gendarme-l20|a Gendarme has no share command
Q06.save|base|Lion|RT|C|plan/lion-call|a fear save that cannot frighten rolls one die
Q07.alone|base|Cockatrice|RT|P|plan/cockatrice-l8|the bonus of the only threat, with the own mount beside the foe
Q07.display|base|Cockatrice|RT|P|plan/cockatrice-l8|the free display and the bonus against the demoralized foe
Q07.glory|base|Cockatrice|RT|P|plan/cockatrice-l8|one answer to an ally's critical hit
Q07.glorytb|base|Cockatrice|TB|P|plan/cockatrice-l15|the same in an ally's turn
Q07.triumph|base|Cockatrice|RT|P|plan/cockatrice-l15|Moment of Triumph, once
Q07.triumphtb|base|Cockatrice|TB|P|plan/cockatrice-l15|Moment of Triumph in turn-based combat
Q07.gendarme|Gendarme|Cockatrice|RT|P||the Cockatrice's abilities of a Gendarme
Q07.third|base|Cockatrice|RT|C|plan/cockatrice-l8|a third party or an unridden mount that threatens ends the bonus
Q07.spent|base|Cockatrice|RT|C|plan/cockatrice-l8|no answer without an opportunity left
Q07.native|base|Cockatrice|RT|C||one answer beside Outflank or Seize the Moment
Q08.base|base|Shroud|RT|P|plan/shroud-l15|attack, deflection, damage reduction and the answer against the marked undead
Q08.gendarme|Gendarme|Shroud|RT|P|plan/shroud-l15|the same numbers of a Gendarme
Q08.ally|base|Shroud|RT|P|plan/shroud-l15|an answer for an ally beside him
Q08.turns|base|Shroud|TB|P||the order in turn-based combat
Q08.living|base|Shroud|RT|C|plan/shroud-l15|a marked living foe gets none of it
Q08.spent|base|Shroud|RT|C|plan/shroud-l15|no second deflection, and no answer without an opportunity
Q09.gendarme|Gendarme|Paw|RT|P|plan/paw-l15|the dog's dodge, the three wards, the size rule, the dog's trip
Q09.base|base|Paw|RT|P|plan/paw-base|the base Cavalier of the Paw after a native retraining
Q09.turns|base|Paw|TB|P|plan/paw-turns|the three wards and the swift action owed
Q09.trip|Gendarme|Paw|RT|C|plan/paw-l15|the rider's own maneuver has nothing of the dog's bonus
Q09.owed|base|Paw|TB|C|plan/paw-turns|a second failed save while the action is owed is not answered
Q09.old|base|Paw|RT|C|plan/paw-base|a ward of the earlier training answers no more
Q10.chain|base|Flame|RT|P|plan/flame-l5|one paid Challenge and three continuations with their numbers
Q10.rush|base|Flame|RT|P|plan/flame-l15|Foolhardy Rush on a natural 11, Daunting Success
Q10.blaze|base|Flame|RT|P|plan/flame-blaze|Blaze of Glory, and the charge through difficult terrain
Q10.turns|base|Flame|TB|P|plan/flame-turns|offer, continuation and Daunting Success in turn-based combat
Q10.gendarme|Gendarme|Flame|RT|P||the Flame's abilities of a Gendarme
Q10.ten|base|Flame|RT|C|plan/flame-l15|a natural 10 with a higher total gives nothing
Q10.others|base|Flame|RT|C|plan/flame-l5|a kill by an ally, the mount or of another foe offers nothing
Q10.expire|base|Flame|RT|C|plan/flame-l5|an unused offer ends
Q10.wall|base|Flame|RT|C||an obstructed charge stays refused under Blaze of Glory
Q11.older|-|-|-|P|cavalier-public-pre|a save of an earlier build loads unchanged with the class offered
Q11.pair|-|-|-|P|manual/M3|a save of 0.2.22 with a mounted pair
Q11.own|-|-|-|P||a save with a ward, spent uses, a share and a toggle of the orders
Q11.coldrt|-|-|RT|P||that save after a cold load in real time
Q11.coldtb|-|-|TB|P||that save after a cold load in turn-based combat
Q11.remove|-|-|-|P|cavalier-removal|both retrained, the preparation accepted and its one save clean
Q11.absent|-|-|-|P|cavalier-removal-absent|the cleanup save opened without the mod
Q11.refuse|-|-|-|C|cavalier-removal|the preparation refused while a Cavalier remains, and nothing written
Q12.alone|-|-|-|P|cavalier-public-base|the mod alone with its loader
Q12.cotw|-|-|-|P||with Call of the Wild alone
Q12.flank|-|-|-|P||with Proper Flanking 2 alone
Q12.gun|-|-|-|P||with Gunslinger alone
Q12.order|-|-|-|P||the applicable load orders
Q12.control|-|-|-|C||ordinary mounted and unmounted controls on the same candidate
C12.base.Sword|base|Sword|-|P|plan/supreme-l20,plan/sword-l20,plan/mighty-l11|played once
C12.base.Lion|base|Lion|-|P|plan/lion-call,plan/lion-shield|played once
C12.base.Cockatrice|base|Cockatrice|-|P|plan/cockatrice-l8,plan/cockatrice-l15|played once
C12.base.Shroud|base|Shroud|-|P|plan/shroud-l15|played once
C12.base.Paw|base|Paw|-|P|plan/paw-turns,plan/paw-base|played once
C12.base.Flame|base|Flame|-|P|plan/flame-l5,plan/flame-l15,plan/flame-turns,plan/flame-blaze|played once
C12.Gendarme.Sword|Gendarme|Sword|-|P||played once
C12.Gendarme.Lion|Gendarme|Lion|-|P|plan/gendarme-l20|played once
C12.Gendarme.Cockatrice|Gendarme|Cockatrice|-|P||played once
C12.Gendarme.Shroud|Gendarme|Shroud|-|P|plan/shroud-l15|played once
C12.Gendarme.Paw|Gendarme|Paw|-|P|plan/paw-l15|played once
C12.Gendarme.Flame|Gendarme|Flame|-|P||played once
'@
$KmcVerdictChildren = @('01A','01B','02A','02B','03A','03B','04A','04B','04C','05A','05B','05C','06A','06B','07A','07B','08A','08B')
# The Candidate gate must have run these on the candidate. Test-CavalierCatalog checks all 240 records of class path, order and level.
$KmcVerdictGates = @('Test-CavalierCatalog.ps1','Test-CavalierChassis.ps1','Test-CavalierBond.ps1','Test-CavalierChallenge.ps1','Test-CavalierStrike.ps1','Test-CavalierTactician.ps1',
    'Test-CavalierBanner.ps1','Test-CavalierMighty.ps1','Test-CavalierSupreme.ps1','Test-CavalierGendarme.ps1','Test-CavalierSword.ps1','Test-CavalierLion.ps1','Test-CavalierCockatrice.ps1',
    'Test-CavalierShroud.ps1','Test-CavalierPaw.ps1','Test-CavalierFlame.ps1','Test-CavalierBlaze.ps1','Test-CavalierPlan.ps1','Test-CavalierPublic.ps1','Test-CavalierVerdict.ps1','Test-PersistenceContracts.ps1')
$KmcVerdictStates = @('PASS','FAIL','BLOCKED','NOT RUN')
$KmcVerdictCauses = @('permission','fixture','time','technical')
$KmcVerdictSwitchFile = 'src/KingmakerMountedCombat/Integration/CavalierClassService.cs'
$KmcVerdictCoreFiles = @('runtime-request.json','runtime-result.json','runtime-game-result.json','orchestration.json','isolated-campaign-root.json','cavalier-profile-settled.json')

function Get-KmcVerdictContract {
    foreach ($line in ($KmcVerdictTable -split "`r?`n")) {
        if ($line -eq '') { continue }
        $cell = $line -split '\|'
        if ($cell.Count -ne 7) { throw ('The contract line has not seven cells: ' + $line) }
        [pscustomobject]@{ id = $cell[0]; row = ($cell[0] -split '\.')[0]; path = $cell[1]; order = $cell[2]; mode = $cell[3]; control = $cell[4] -ceq 'C'
            selections = @($cell[5] -split ',' | Where-Object { $_ }); text = $cell[6] }
    }
}
function Get-KmcVerdictSelections($Contract) { return @($Contract | ForEach-Object { $_.selections } | Sort-Object -Unique) }

# ---- Small readers. A missing property reads as nothing; every rule then says what it needs.
function Read-KmcVerdict($Value, [string]$Path) {
    foreach ($name in ($Path -split '\.')) {
        if ($null -eq $Value -or $Value -isnot [psobject]) { return $null }
        $member = $Value.PSObject.Properties[$name]
        if ($null -eq $member) { return $null }
        $Value = $member.Value
    }
    return $Value
}
function Read-KmcVerdictList($Value, [string]$Path) { @(Read-KmcVerdict $Value $Path) | Where-Object { $null -ne $_ } }
function Test-KmcVerdictBlank($Value) { return [string]::IsNullOrWhiteSpace([string]$Value) }
function Read-KmcVerdictJson([string]$Path) { return ([IO.File]::ReadAllText($Path) | ConvertFrom-Json) }
function Get-KmcVerdictSha256([string]$Path) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash([IO.File]::ReadAllBytes($Path))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
}
# A path in the ledger is relative to the lab and stays inside it.
function Resolve-KmcVerdictPath([string]$LabRoot, [string]$Relative) {
    if ([string]::IsNullOrWhiteSpace($Relative) -or [IO.Path]::IsPathRooted($Relative) -or $Relative -match '(^|[\\/])\.\.([\\/]|$)') { return $null }
    return [IO.Path]::GetFullPath((Join-Path $LabRoot $Relative))
}
function Test-KmcVerdictFile([string]$Path, $Sha256) { return (-not [string]::IsNullOrEmpty($Path) -and (Test-Path -LiteralPath $Path -PathType Leaf) -and (Get-KmcVerdictSha256 $Path) -ceq [string]$Sha256) }
function Invoke-KmcVerdictGit([string]$RepoRoot, [string[]]$Arguments) {
    $ErrorActionPreference = 'Continue'
    $lines = @(& git -C $RepoRoot @Arguments 2>$null | ForEach-Object { [string]$_ })
    return [pscustomobject]@{ code = $LASTEXITCODE; lines = $lines }
}
function ConvertTo-KmcVerdictTime($Value) {
    $time = [DateTimeOffset]::MinValue
    if ([DateTimeOffset]::TryParse([string]$Value, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeUniversal, [ref]$time)) { return $time }
    return $null
}
# The worst state first: a failure is never hidden by a pass beside it.
function Select-KmcVerdictState([string[]]$Found, [string[]]$Order) { foreach ($name in $Order) { if ($name -cin $Found) { return $name } }; return 'NOT RUN' }

# What the ledger says about one run, read from the lab: for filling the ledger in (Test-CavalierVerdict.ps1 -DescribeRun).
function Get-KmcVerdictAttempt([string]$LabRoot, [string]$RunId) {
    $folder = Join-Path (Join-Path $LabRoot 'runtime-evidence') $RunId
    $files = [ordered]@{}
    foreach ($file in @(Get-ChildItem -LiteralPath $folder -Recurse -File -Force | Sort-Object FullName)) { $files[$file.FullName.Substring($folder.Length + 1).Replace('\','/')] = Get-KmcVerdictSha256 $file.FullName }
    $result = Join-Path $folder 'runtime-result.json'; $transaction = Join-Path $LabRoot ('runtime-state\run-transactions\' + $RunId + '.json')
    return [pscustomobject][ordered]@{ runId = $RunId
        result = $(if ((Test-Path -LiteralPath $result) -and (Read-KmcVerdict (Read-KmcVerdictJson $result) 'status') -ceq 'PASS') { 'PASS' } else { 'FAIL' }); cause = $null
        files = [pscustomobject]$files; transactionSha256 = $(if (Test-Path -LiteralPath $transaction) { Get-KmcVerdictSha256 $transaction } else { $null }) }
}

# ---- One native run against the candidate. Returns what is wrong with the claim, and what its restoration still owes.
function Test-KmcVerdictRun($Attempt, [string]$Selection, $Candidate, [string]$LabRoot, [bool]$ValidatorTest) {
    $wrong = New-Object Collections.Generic.List[string]; $pending = New-Object Collections.Generic.List[string]
    $outcome = [pscustomobject]@{ wrong = $wrong; pending = $pending; started = $null }
    $run = [string](Read-KmcVerdict $Attempt 'runId'); $claimed = [string](Read-KmcVerdict $Attempt 'result')
    if ($run -cnotmatch '^[A-Za-z0-9][A-Za-z0-9._-]{2,100}$') { $wrong.Add('it names no run'); return $outcome }
    if ($claimed -cnotin @('PASS','FAIL')) { $wrong.Add('its result is neither PASS nor FAIL') }
    if ($claimed -ceq 'FAIL' -and (Test-KmcVerdictBlank (Read-KmcVerdict $Attempt 'cause'))) { $wrong.Add('a failed attempt needs its cause') }
    $folder = Join-Path (Join-Path $LabRoot 'runtime-evidence') $run
    if (-not (Test-Path -LiteralPath $folder -PathType Container)) { $wrong.Add('its evidence folder is missing'); return $outcome }
    # The whole folder is bound: every file, its bytes, and nothing beside them.
    $actual = Get-KmcVerdictAttempt $LabRoot $run; $listed = Read-KmcVerdict $Attempt 'files'
    $listedNames = @(if ($null -ne $listed) { $listed.PSObject.Properties | ForEach-Object { $_.Name } }); $names = @($actual.files.PSObject.Properties | ForEach-Object { $_.Name })
    foreach ($name in $names) { if ($name -cnotin $listedNames) { $wrong.Add('the ledger does not list its file ' + $name) } elseif ([string]$listed.$name -cne [string]$actual.files.$name) { $wrong.Add('its file ' + $name + ' is not the one the ledger hashed') } }
    foreach ($name in $listedNames) { if ($name -cnotin $names) { $wrong.Add('its file ' + $name + ' is gone') } }
    $doc = @{}
    foreach ($name in $KmcVerdictCoreFiles) {
        if ($name -cin $names) { $doc[$name] = Read-KmcVerdictJson (Join-Path $folder $name) } elseif ($claimed -ceq 'PASS') { $wrong.Add('a pass needs its ' + $name) }
    }
    $request = $doc['runtime-request.json']; $result = $doc['runtime-result.json']; $game = $doc['runtime-game-result.json']
    if ($null -eq $request) { $wrong.Add('it has no request to show what ran'); return $outcome }
    $synthetic = $run -clike 'synthetic-*' -or @($doc.Values | Where-Object { $null -ne $_.PSObject.Properties['synthetic'] }).Count -ne 0
    if ($synthetic -ne $ValidatorTest) { $wrong.Add($(if ($synthetic) { 'it is a synthetic sample, not a run of the game' } else { 'a validator test takes no real run' })) }
    # Who ran: one run, commit and DLL in every record, and they are the candidate's.
    foreach ($name in @('runtime-request.json','runtime-result.json','runtime-game-result.json')) {
        $record = $doc[$name]; if ($null -eq $record) { continue }
        if ((Read-KmcVerdict $record 'runId') -cne $run) { $wrong.Add($name + ' belongs to another run') }
        if ((Read-KmcVerdict $record 'commit') -cne $Candidate.commit -or (Read-KmcVerdict $record 'dllSha256') -cne $Candidate.dllSha256 -or (Read-KmcVerdict $record 'dllMvid') -cne $Candidate.dllMvid) { $wrong.Add($name + ' is of another build than the candidate') }
        if ((Read-KmcVerdict $record 'scenario') -cne (Read-KmcVerdict $request 'scenario') -or (Read-KmcVerdict $record 'transactionToken') -cne (Read-KmcVerdict $request 'transactionToken')) { $wrong.Add($name + ' is not of the request beside it') }
    }
    $outcome.started = ConvertTo-KmcVerdictTime (Read-KmcVerdict $doc['orchestration.json'] 'startedAtUtc')
    if ($null -eq $outcome.started) { if ($claimed -ceq 'PASS') { $wrong.Add('it does not say when it started') } } elseif ($outcome.started -lt $Candidate.packagedAt) { $wrong.Add('it started before the package was built') }
    # What ran: the declared scenario, or the plan text that the candidate's own source lists for this run.
    if ($Selection -clike 'plan/*') {
        $plan = $Selection.Substring(5); $row = @($Candidate.plans | Where-Object { [string](Read-KmcVerdict $_ 'name') -ceq $plan })
        if ((Read-KmcVerdict $request 'scenario') -cne 'cavalier-plan' -or (Read-KmcVerdict $request 'cavalierPlan.name') -cne $plan) { $wrong.Add('it did not play ' + $Selection) }
        elseif ($row.Count -ne 1) { $wrong.Add('the candidate has no plan ' + $plan) }
        elseif ([string](Read-KmcVerdict $row[0] 'sha256') -cne [string](Read-KmcVerdict $request 'cavalierPlan.sha256')) { $wrong.Add('its plan text is not the candidate''s') }
        elseif ($run -cnotin @(Read-KmcVerdictList $row[0] 'runs')) { $wrong.Add('the candidate''s plan list does not declare this run') }
    } elseif ((Read-KmcVerdict $request 'scenario') -cne $Selection) { $wrong.Add('it did not run ' + $Selection) }
    # What came out: the launcher's last word over the game's preserved record.
    if ($null -ne $result) {
        if ((Read-KmcVerdict $result 'status') -cne $claimed) { $wrong.Add('the launcher recorded ' + [string](Read-KmcVerdict $result 'status') + ', not ' + $claimed) }
        if ($null -ne $game -and (Read-KmcVerdict $result 'gameResultSha256') -cne [string]$actual.files.'runtime-game-result.json') { $wrong.Add('the launcher judged another game record') }
    }
    if ($claimed -ceq 'PASS' -and ((Read-KmcVerdict $game 'status') -cne 'PASS' -or @(Read-KmcVerdictList $game 'errors').Count -ne 0 -or @(Read-KmcVerdictList $result 'errors').Count -ne 0)) { $wrong.Add('its records hold a failure') }
    # What was put back. Without this nothing the run showed counts.
    $transaction = Join-Path $LabRoot ('runtime-state\run-transactions\' + $run + '.json')
    if (-not (Test-Path -LiteralPath $transaction -PathType Leaf)) { $pending.Add('it has no restoration receipt') }
    else {
        if (-not (Test-KmcVerdictFile $transaction (Read-KmcVerdict $Attempt 'transactionSha256'))) { $wrong.Add('its restoration receipt is not the one the ledger hashed') }
        $receipt = Read-KmcVerdictJson $transaction; $mods = [string](Read-KmcVerdict $receipt 'modsDigestBefore'); $saves = [string](Read-KmcVerdict $receipt 'saveInventoryDigestBefore')
        if ((Read-KmcVerdict $receipt 'runId') -cne $run -or (Read-KmcVerdict $receipt 'token') -cne (Read-KmcVerdict $request 'transactionToken')) { $wrong.Add('its restoration receipt belongs to another run') }
        $open = @('modsRestored','saveProtectionPassed','baselineImmutable','workingRestored','saveWriteAllowlistPassed' | Where-Object { $flag = Read-KmcVerdict $receipt $_; $flag -isnot [bool] -or -not $flag })
        if ((Read-KmcVerdict $receipt 'phase') -cne 'restored' -or $open.Count -ne 0 -or @(Read-KmcVerdictList $receipt 'restorationErrors').Count -ne 0) { $pending.Add('its restoration is not complete') }
        elseif ($mods -ceq '' -or [string](Read-KmcVerdict $receipt 'restoredModsDigest') -cne $mods -or $saves -ceq '' -or [string](Read-KmcVerdict $receipt 'restoredSaveInventoryDigest') -cne $saves) { $pending.Add('the restored mods or saves differ from those before the run') }
    }
    if ($claimed -ceq 'PASS') {
        $settled = $doc['cavalier-profile-settled.json']; $root = $doc['isolated-campaign-root.json']
        if ((Read-KmcVerdict $result 'modsRestored') -ne $true -or (Read-KmcVerdict $result 'saveProtectionPassed') -ne $true -or (Read-KmcVerdict $doc['orchestration.json'] 'stage') -cne 'restored' -or
            (Read-KmcVerdict $settled 'runId') -cne $run -or (Read-KmcVerdict $settled 'profileRestoredAndVerified') -ne $true -or (Read-KmcVerdict $root 'runId') -cne $run -or @(Read-KmcVerdictList $root 'unexpectedLeaves').Count -ne 0) {
            $pending.Add('its profile, saves or mods are not recorded as put back')
        }
    }
    return $outcome
}

# ---- One step of the play sheet: the record a person filled in (SPRINT-08C-PLAY-SHEET.md, "The record").
function Test-KmcVerdictPlay($Attempt, [string]$Selection, $Candidate, [string]$LabRoot, [bool]$ValidatorTest) {
    $wrong = New-Object Collections.Generic.List[string]; $pending = New-Object Collections.Generic.List[string]
    $outcome = [pscustomobject]@{ wrong = $wrong; pending = $pending; started = $null }
    $claimed = [string](Read-KmcVerdict $Attempt 'result'); $path = Resolve-KmcVerdictPath $LabRoot ([string](Read-KmcVerdict $Attempt 'record'))
    if ($claimed -cnotin @('PASS','FAIL')) { $wrong.Add('its result is neither PASS nor FAIL') }
    if ($claimed -ceq 'FAIL' -and (Test-KmcVerdictBlank (Read-KmcVerdict $Attempt 'cause'))) { $wrong.Add('a failed attempt needs its cause') }
    if ([string]::IsNullOrEmpty($path) -or -not (Test-Path -LiteralPath $path -PathType Leaf)) { $wrong.Add('its play record is missing'); return $outcome }
    if (-not (Test-KmcVerdictFile $path (Read-KmcVerdict $Attempt 'recordSha256'))) { $wrong.Add('its play record is not the one the ledger hashed') }
    $record = Read-KmcVerdictJson $path; $outcome.started = ConvertTo-KmcVerdictTime (Read-KmcVerdict $record 'startedAtUtc')
    if (($null -ne $record.PSObject.Properties['synthetic']) -ne $ValidatorTest) { $wrong.Add('a synthetic play record and a real one were exchanged') }
    if ((Read-KmcVerdict $record 'schema') -cne 'kmc-cavalier-play-1' -or ('manual/' + [string](Read-KmcVerdict $record 'step')) -cne $Selection) { $wrong.Add('its play record is of another step') }
    if ((Read-KmcVerdict $record 'dllSha256') -cne $Candidate.dllSha256 -or (Read-KmcVerdict $record 'packageSha256') -cne $Candidate.packageSha256) { $wrong.Add('it was played on another build than the candidate') }
    if ((Read-KmcVerdict $record 'result') -cne $claimed) { $wrong.Add('the player recorded ' + [string](Read-KmcVerdict $record 'result')) }
    foreach ($name in @('player','mode','save','expected','seen')) { if (Test-KmcVerdictBlank (Read-KmcVerdict $record $name)) { $wrong.Add('its play record leaves out "' + $name + '"') } }
    if (@(Read-KmcVerdictList $record 'mods').Count -eq 0 -or $null -eq $outcome.started) { $wrong.Add('its play record names no mods or no time') }
    elseif ($outcome.started -lt $Candidate.packagedAt) { $wrong.Add('it was played before the package was built') }
    $saves = [string](Read-KmcVerdict $record 'savesBefore')
    if ((Read-KmcVerdict $record 'restored') -ne $true -or $saves -cnotmatch '^[0-9a-f]{64}$' -or [string](Read-KmcVerdict $record 'savesAfter') -cne $saves) { $pending.Add('the saves and mods are not recorded as put back') }
    return $outcome
}

# ---- The candidate: one commit whose only change is the public switch, on the reviewed source, and the package built from it.
function Read-KmcVerdictCandidate($Ledger, [string]$LabRoot, [string]$RepoRoot, $Refusals, $Gaps) {
    $given = Read-KmcVerdict $Ledger 'candidate'; $state = [string](Read-KmcVerdict $given 'state')
    if ($state -ceq 'not frozen') { $Gaps.Add('The candidate is not frozen. Next: name its commit, tree, DLL and package.'); return $null }
    if ($state -cne 'frozen') { $Refusals.Add('The candidate is neither frozen nor declared as not frozen.'); return $null }
    $before = $Refusals.Count
    foreach ($name in @('commit','tree','reviewedCommit')) { if ([string](Read-KmcVerdict $given $name) -cnotmatch '^[0-9a-f]{40}$') { $Refusals.Add('The candidate has no ' + $name + '.') } }
    foreach ($name in @('dllSha256','packageSha256','packageManifestSha256')) { if ([string](Read-KmcVerdict $given $name) -cnotmatch '^[0-9a-f]{64}$') { $Refusals.Add('The candidate has no ' + $name + '.') } }
    if ($Refusals.Count -ne $before) { return $null }
    $commit = [string]$given.commit; $reviewed = [string]$given.reviewedCommit
    $tree = Invoke-KmcVerdictGit $RepoRoot @('rev-parse','--verify','--quiet',($commit + '^{tree}'))
    if ($tree.code -ne 0 -or $tree.lines[0] -cne [string]$given.tree) { $Refusals.Add('The candidate''s source tree is not the one of its commit.') }
    $parents = Invoke-KmcVerdictGit $RepoRoot @('rev-list','--parents','-n','1',$commit)
    $changed = Invoke-KmcVerdictGit $RepoRoot @('diff','--no-renames','--name-only',$reviewed,$commit)
    if ($parents.code -ne 0 -or $parents.lines[0] -cne ($commit + ' ' + $reviewed) -or $changed.lines.Count -ne 1 -or $changed.lines[0] -cne $KmcVerdictSwitchFile) { $Refusals.Add('The candidate is not the reviewed source with the public switch and nothing else.') }
    $manifestPath = Resolve-KmcVerdictPath $LabRoot ([string](Read-KmcVerdict $given 'packageManifest')); $packagedAt = $null
    if (-not (Test-KmcVerdictFile $manifestPath $given.packageManifestSha256)) { $Refusals.Add('The package manifest is missing or is not the one the ledger hashed.') }
    else {
        $manifest = Read-KmcVerdictJson $manifestPath; $packagedAt = ConvertTo-KmcVerdictTime (Read-KmcVerdict $manifest 'generatedAtUtc')
        $other = @(@('commit','dllSha256','dllMvid','packageSha256') | Where-Object { [string](Read-KmcVerdict $manifest $_) -cne [string](Read-KmcVerdict $given $_) })
        if ($other.Count -ne 0 -or (Read-KmcVerdict $manifest 'worktreeClean') -ne $true -or (Read-KmcVerdict $manifest 'qualificationEligible') -ne $true -or $null -eq $packagedAt) { $Refusals.Add('The package was not built clean from the candidate.') }
        $package = Join-Path (Split-Path -Parent $manifestPath) ([string](Read-KmcVerdict $manifest 'packagePath') -split '[\\/]')[-1]
        if (-not (Test-KmcVerdictFile $package $given.packageSha256)) { $Refusals.Add('The package itself is missing or has other bytes.') }
    }
    if ($Refusals.Count -ne $before) { return $null }
    $plans = Invoke-KmcVerdictGit $RepoRoot @('show',($commit + ':scripts/runtime/cavalier-plans/manifest.json'))
    return [pscustomobject]@{ commit = $commit; reviewed = $reviewed; dllSha256 = [string]$given.dllSha256; dllMvid = [string]$given.dllMvid; packageSha256 = [string]$given.packageSha256; packagedAt = $packagedAt
        plans = @(if ($plans.code -eq 0) { Read-KmcVerdictList ($plans.lines -join "`n" | ConvertFrom-Json) 'plans' }) }
}

# ---- The whole ledger.
function Get-KmcVerdict($Ledger, [string]$LabRoot, [string]$RepoRoot, [switch]$ValidatorTest, $Contract = $null) {
    $refusals = New-Object Collections.Generic.List[string]; $gaps = New-Object Collections.Generic.List[string]
    if ($null -eq $Contract) { $Contract = @(Get-KmcVerdictContract) } elseif (-not $ValidatorTest) { throw 'Only a validator test may bring its own contract.' }
    if ((Read-KmcVerdict $Ledger 'schema') -cne 'kmc-cavalier-verdict-1') { $refusals.Add('This is not a Cavalier qualification ledger of schema 1.') }
    if ((Read-KmcVerdict $Ledger 'purpose') -cne $(if ($ValidatorTest) { 'validator-test' } else { 'qualification' })) { $refusals.Add('A validator test and a qualification ledger are never exchanged.') }
    $candidate = Read-KmcVerdictCandidate $Ledger $LabRoot $RepoRoot $refusals $gaps

    # Cases: one for each selection of the contract, with every attempt on this candidate.
    $cases = @(Read-KmcVerdictList $Ledger 'cases'); $selections = @(Get-KmcVerdictSelections $Contract); $state = @{}; $next = @{}; $why = @{}
    $attempted = New-Object Collections.Generic.List[string]; $listedRuns = New-Object Collections.Generic.List[string]
    if ($cases.Count -eq 0) { $refusals.Add('The ledger holds no cases.') }
    foreach ($selection in $selections) { if (@($cases | Where-Object { [string](Read-KmcVerdict $_ 'selection') -ceq $selection }).Count -ne 1) { $refusals.Add('The ledger does not have exactly one case ' + $selection + '.') } }
    foreach ($case in $cases) {
        $selection = [string](Read-KmcVerdict $case 'selection'); $declared = [string](Read-KmcVerdict $case 'status'); $step = [string](Read-KmcVerdict $case 'next')
        if ($selection -cnotin $selections) { $refusals.Add('The contract knows no selection "' + $selection + '".'); continue }
        $attempts = @()
        foreach ($attempt in @(Read-KmcVerdictList $case 'attempts')) {
            $run = [string](Read-KmcVerdict $attempt 'runId'); $name = $selection + ', ' + $run + ': '; $claimed = [string](Read-KmcVerdict $attempt 'result'); $sound = $true
            if ($run -cin $listedRuns) { $refusals.Add($name + 'one run is listed twice.'); $sound = $false }
            $listedRuns.Add($run); $attempted.Add($run)
            if ($null -eq $candidate) { $refusals.Add($name + 'an attempt without a sound candidate proves nothing.'); continue }
            $check = $(if ($selection -clike 'manual/*') { Test-KmcVerdictPlay $attempt $selection $candidate $LabRoot $ValidatorTest } else { Test-KmcVerdictRun $attempt $selection $candidate $LabRoot $ValidatorTest })
            foreach ($text in $check.wrong) { $refusals.Add($name + $text + '.'); $sound = $false }
            foreach ($text in $check.pending) { $gaps.Add('Restoration of ' + $run + ': ' + $text + '. Next: finish or repair the restoration before any other run.'); $sound = $false }
            $attempts += [pscustomobject]@{ result = $(if ($claimed -ceq 'PASS' -and -not $sound) { 'NOT RUN' } else { $claimed }); started = $(if ($null -eq $check.started) { [DateTimeOffset]::MinValue } else { $check.started }) }
        }
        # The last attempt on the candidate decides. Without one the case is blocked, with its cause, or was not run.
        $blocked = Read-KmcVerdict $case 'blocked'; $computed = 'NOT RUN'
        if ($attempts.Count -ne 0) { $computed = @($attempts | Sort-Object started)[-1].result }
        elseif ($null -ne $blocked) {
            $computed = 'BLOCKED'
            if ([string](Read-KmcVerdict $blocked 'cause') -cnotin $KmcVerdictCauses -or (Test-KmcVerdictBlank (Read-KmcVerdict $blocked 'reason'))) { $refusals.Add($selection + ': a blocked case needs its cause and reason.') }
        }
        if ($declared -cnotin $KmcVerdictStates) { $refusals.Add($selection + ': "' + $declared + '" is no status.') }
        elseif ($declared -cne $computed) { $refusals.Add($selection + ': declared ' + $declared + ', but the evidence gives ' + $computed + '.') }
        if ($computed -cne 'PASS' -and (Test-KmcVerdictBlank $step)) { $refusals.Add($selection + ': without a pass it needs its next step.') }
        $state[$selection] = $computed; $next[$selection] = $step; $why[$selection] = $(if ($computed -ceq 'BLOCKED') { [string](Read-KmcVerdict $blocked 'reason') } else { '' })
    }

    # Points and rows.
    $uncovered = @{}; foreach ($entry in @(Read-KmcVerdictList $Ledger 'uncovered')) { $uncovered[[string](Read-KmcVerdict $entry 'point')] = $entry }
    foreach ($name in $uncovered.Keys) { if (@($Contract | Where-Object { $_.id -ceq $name -and $_.selections.Count -eq 0 }).Count -ne 1) { $refusals.Add('"' + $name + '" is no uncovered point of the contract.') } }
    $points = @(foreach ($point in $Contract) {
        $status = 'NOT RUN'; $step = ''; $reason = ''
        if ($point.selections.Count -eq 0) {
            $entry = $uncovered[$point.id]
            if ([string](Read-KmcVerdict $entry 'cause') -cnotin $KmcVerdictCauses -or (Test-KmcVerdictBlank (Read-KmcVerdict $entry 'reason')) -or (Test-KmcVerdictBlank (Read-KmcVerdict $entry 'next'))) { $refusals.Add($point.id + ': nothing can show it yet, and the ledger does not say why and what comes next.') }
            else { $status = 'BLOCKED'; $step = [string]$entry.next; $reason = [string]$entry.reason }
        } else {
            $status = Select-KmcVerdictState @($point.selections | ForEach-Object { [string]$state[$_] }) @('FAIL','PASS','BLOCKED')
            $open = $point.selections | Where-Object { [string]$state[$_] -ceq $status } | Select-Object -First 1
            if ($status -cne 'PASS' -and $null -ne $open) { $step = [string]$next[$open]; $reason = [string]$why[$open] }
        }
        if ($status -cne 'PASS') {
            $where = @($(if ($point.control) { 'negative control' }), ((@($point.path, $point.order) | Where-Object { $_ -cne '-' }) -join ' '), @{ RT = 'real time'; TB = 'turn-based'; '-' = '' }[$point.mode], $point.text) | Where-Object { $_ }
            $gaps.Add($point.id + ' (' + ($where -join ', ') + '): ' + $status + '. ' + $(if ($reason) { $reason + ' ' }) + 'Next: ' + $step)
        }
        [pscustomobject]@{ id = $point.id; row = $point.row; control = $point.control; status = $status }
    })
    $rows = @(foreach ($group in ($points | Group-Object row)) {
        $found = @($group.Group | ForEach-Object { $_.status }); $missing = @($found | Where-Object { $_ -cne 'PASS' })
        [pscustomobject]@{ row = $group.Name; status = $(if ($missing.Count -eq 0) { 'PASS' } else { Select-KmcVerdictState $missing @('FAIL','BLOCKED') }); passed = $found.Count - $missing.Count; of = $found.Count }
    })

    # Runs of earlier builds are history: listed, checked, never counted. Runs of the candidate that nobody listed are gaps, whatever they showed.
    foreach ($entry in @(Read-KmcVerdictList $Ledger 'earlier')) {
        $run = [string](Read-KmcVerdict $entry 'runId'); $path = Join-Path $LabRoot ('runtime-evidence\' + $run + '\runtime-result.json')
        if ($run -cin $listedRuns) { $refusals.Add($run + ': one run is listed twice.') }
        $listedRuns.Add($run)
        if ($null -ne $candidate -and [string](Read-KmcVerdict $entry 'dllSha256') -ceq $candidate.dllSha256) { $refusals.Add($run + ': a run of the candidate belongs to its case, not to history.') }
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { $gaps.Add('Earlier run ' + $run + ' cannot be checked: its evidence is not here.'); continue }
        $record = Read-KmcVerdictJson $path
        foreach ($pair in @(@('result','status'),@('commit','commit'),@('dllSha256','dllSha256'),@('gameResultSha256','gameResultSha256'))) {
            if ([string](Read-KmcVerdict $entry $pair[0]) -cne [string](Read-KmcVerdict $record $pair[1])) { $refusals.Add($run + ': the ledger''s ' + $pair[0] + ' is not the recorded one.') }
        }
    }
    $evidence = Join-Path $LabRoot 'runtime-evidence'
    foreach ($folder in @(if ($null -ne $candidate -and (Test-Path -LiteralPath $evidence)) { Get-ChildItem -LiteralPath $evidence -Directory -Force })) {
        $path = Join-Path $folder.FullName 'runtime-request.json'
        if ($folder.Name -cnotin $listedRuns -and (Test-Path -LiteralPath $path) -and (Read-KmcVerdict (Read-KmcVerdictJson $path) 'dllSha256') -ceq $candidate.dllSha256) { $gaps.Add('Run ' + $folder.Name + ' used the candidate and is not listed. Next: add it to its case with its result.') }
    }
    $budgets = @(Read-KmcVerdictList $Ledger 'budgets')
    if ($null -ne $candidate -and $budgets.Count -eq 0) { $gaps.Add('The ledger names no workflow budget, so a launch without evidence would stay unseen. Next: name the budgets used.') }
    foreach ($budget in $budgets) {
        $path = Resolve-KmcVerdictPath $LabRoot ('runtime-state/workflow-budgets/' + [string]$budget + '.json')
        if ([string]::IsNullOrEmpty($path) -or -not (Test-Path -LiteralPath $path -PathType Leaf)) { $gaps.Add('Workflow budget ' + [string]$budget + ' is not here.'); continue }
        foreach ($entry in @(Read-KmcVerdictList (Read-KmcVerdictJson $path) 'entries')) {
            $run = ([string](Read-KmcVerdict $entry 'selection') -split '/')[-1]
            if ((Read-KmcVerdict $entry 'launch') -eq $true -and $run -cnotin $listedRuns) { $gaps.Add('Launch ' + $run + ' of budget ' + [string]$budget + ' (' + [string](Read-KmcVerdict $entry 'status') + ') is not listed. Next: add it to its case, or to "earlier" if it ran on another build.') }
        }
    }

    # The offline gate on the candidate, the reviews, the known faults, and the lab itself.
    $log = Read-KmcVerdict $Ledger 'regression.log'
    if ($null -eq $log) { $gaps.Add('The Candidate gate on the candidate is not recorded. Next: run it on the frozen commit and name its log.') }
    elseif (-not (Test-KmcVerdictFile (Resolve-KmcVerdictPath $LabRoot ([string]$log)) (Read-KmcVerdict $Ledger 'regression.logSha256'))) { $refusals.Add('The gate log is missing or is not the one the ledger hashed.') }
    elseif ($null -ne $candidate) {
        $text = [IO.File]::ReadAllText((Resolve-KmcVerdictPath $LabRoot ([string]$log)))
        if ($text -cnotmatch '(?m)^TIER CANDIDATE PASS=[1-9][0-9]* FAIL=0 ' -or $text -cnotmatch ('(?m)^GATE-EXIT=0 .*HEAD=' + $candidate.commit + '\r?$') -or $text -cnotmatch ('(?m)^DLL=' + $candidate.dllSha256.ToUpperInvariant() + ' ')) { $refusals.Add('The gate log is not a passed Candidate gate of this commit and DLL.') }
        foreach ($gate in $KmcVerdictGates) { if ($text -cnotmatch ('(?m)^PASS FOCUSED ' + [regex]::Escape($gate) + ' ')) { $gaps.Add('The Candidate gate did not include ' + $gate + '. Next: run it on the candidate.') } }
    }
    $reviews = @(Read-KmcVerdictList $Ledger 'reviews'); $inside = @{}
    foreach ($child in $KmcVerdictChildren) {
        $review = @($reviews | Where-Object { [string](Read-KmcVerdict $_ 'child') -ceq $child })
        if ($review.Count -ne 1) { $refusals.Add('The ledger does not have exactly one review entry for ' + $child + '.'); continue }
        $commit = [string](Read-KmcVerdict $review[0] 'commit')
        if ((Read-KmcVerdict $review[0] 'verdict') -cne 'accepted') { $gaps.Add('Child ' + $child + ' is not accepted by its reviewer. Next: ' + [string](Read-KmcVerdict $review[0] 'next')) }
        elseif ($commit -cnotmatch '^[0-9a-f]{40}$' -or (Test-KmcVerdictBlank (Read-KmcVerdict $review[0] 'rounds'))) { $refusals.Add('Child ' + $child + ': an accepted review needs its commit and its rounds.') }
        elseif ($null -ne $candidate) {
            if (-not $inside.ContainsKey($commit)) { $inside[$commit] = (Invoke-KmcVerdictGit $RepoRoot @('merge-base','--is-ancestor',$commit,$candidate.reviewed)).code -eq 0 }
            if (-not $inside[$commit]) { $refusals.Add('Child ' + $child + ': its reviewed commit is not in the candidate.') }
        }
    }
    foreach ($issue in @(Read-KmcVerdictList $Ledger 'issues')) {
        $id = [string](Read-KmcVerdict $issue 'id'); $level = [string](Read-KmcVerdict $issue 'level'); $open = [string](Read-KmcVerdict $issue 'status')
        if ($level -cnotin @('blocking','known') -or $open -cnotin @('open','closed') -or (Test-KmcVerdictBlank (Read-KmcVerdict $issue 'text'))) { $refusals.Add('Issue "' + $id + '" is not described.') }
        elseif ($level -ceq 'blocking' -and $open -ceq 'open') { $gaps.Add('Open blocking issue ' + $id + ': ' + [string]$issue.text) }
    }
    if (Test-Path -LiteralPath (Join-Path $LabRoot 'runtime-state\active-transaction.lock')) { $gaps.Add('The lab holds a live transaction. Next: let it end or recover it.') }
    $transactions = Join-Path $LabRoot 'runtime-state\run-transactions'
    foreach ($file in @(if (Test-Path -LiteralPath $transactions) { Get-ChildItem -LiteralPath $transactions -Filter '*.json' -File })) {
        if ($file.BaseName -cin $attempted) { continue }
        # Two settled startup checks of December 2026 stayed at "restoration-attempted" with every digest back at its value before the run.
        $receipt = Read-KmcVerdictJson $file.FullName; $back = @(@('modsDigestBefore','restoredModsDigest'),@('saveInventoryDigestBefore','restoredSaveInventoryDigest') | Where-Object { $before = [string](Read-KmcVerdict $receipt $_[0]); $before -cne '' -and [string](Read-KmcVerdict $receipt $_[1]) -ceq $before })
        if ((Read-KmcVerdict $receipt 'phase') -cne 'restored' -and $back.Count -ne 2) { $gaps.Add('Restoration of ' + $file.BaseName + ' is pending. Next: recover it first.') }
    }

    $recommendation = $(if ($refusals.Count -eq 0 -and $gaps.Count -eq 0) { 'CONSIDER FOR RELEASE' } else { 'HOLD' }); $declared = [string](Read-KmcVerdict $Ledger 'recommendation')
    if ($declared -cne $recommendation) { $refusals.Add('The ledger recommends "' + $declared + '", but its evidence gives "' + $recommendation + '".'); $recommendation = 'HOLD' }
    return [pscustomobject]@{ recommendation = $recommendation; label = $(if ($ValidatorTest) { 'VALIDATOR TEST ONLY: ' } else { '' }) + $recommendation; refusals = $refusals; gaps = $gaps; cases = $state; points = $points; rows = $rows }
}
