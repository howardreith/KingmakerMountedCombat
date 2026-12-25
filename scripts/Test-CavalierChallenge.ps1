[CmdletBinding()]
param()
# Cavalier Sprint 02A (charter C02A-1 to C02A-3): the focused gate. Offline: the real pure rules file
# (src/KingmakerMountedCombat/Domain/CavalierChallengeRules.cs) and the service core (CavalierChallengeLedger.cs), compiled together
# from the exact files, driven through every table row, refusal and ledger case.
# The native ability, swift action, resource, mark lifetime and attack/AC events are added by later slices with their own checks.
# Not native evidence.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = Split-Path -Parent $PSScriptRoot
$rulesPath = Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierChallengeRules.cs'
$ledgerPath = Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierChallengeLedger.cs'
$publicize = { param($text) $text.Replace('internal static class', 'public static class').Replace('internal sealed class', 'public sealed class').Replace('internal ', 'public ') }
$typeName = 'KingmakerMountedCombat.Domain.CavalierChallengeLedger'
$ledgerText = & $publicize ([IO.File]::ReadAllText($ledgerPath))
$usings = @([regex]::Matches($ledgerText, '(?m)^using [^\r\n]+;') | ForEach-Object { $_.Value })
$ledgerBody = [regex]::Replace($ledgerText, '(?m)^using [^\r\n]+;\r?\n', '')
if (-not ($typeName -as [type])) { Add-Type -TypeDefinition (($usings -join [Environment]::NewLine) + [Environment]::NewLine + (& $publicize ([IO.File]::ReadAllText($rulesPath))) + [Environment]::NewLine + $ledgerBody) -Language CSharp }
$rules = [KingmakerMountedCombat.Domain.CavalierChallengeRules]
$refusal = [KingmakerMountedCombat.Domain.CavalierChallengeRules+ChallengeRefusal]

# C02A-1: the daily uses table, every level 1-20, and the boundaries.
$expected = @{ 1 = 1; 2 = 1; 3 = 1; 4 = 2; 5 = 2; 6 = 2; 7 = 3; 8 = 3; 9 = 3; 10 = 4; 11 = 4; 12 = 4; 13 = 5; 14 = 5; 15 = 5; 16 = 6; 17 = 6; 18 = 6; 19 = 7; 20 = 7 }
foreach ($level in 1..20) { Check ($rules::DailyUses($level) -eq $expected[$level]) ("C02A-1 level $level has " + $expected[$level] + ' daily uses') }
Check ($rules::DailyUses(0) -eq 0 -and $rules::DailyUses(-3) -eq 0 -and $rules::DailyUses(25) -eq 7) 'C02A-1 no uses below level 1; the cap holds above level 20'

# C02A-1: one valid use; every refusal names its reason (and so costs nothing).
Check ($rules::Evaluate(1, $true, $false, $true, $true, $true, $false) -eq $refusal::None) 'C02A-1 the rules accept a conscious, visible hostile target with a swift action and a use left (no budget observed here)'
$cases = [ordered]@{
    'no use left' = @(@(0, $true, $false, $true, $true, $true, $false), 'NoUsesLeft')
    'no swift action' = @(@(1, $false, $false, $true, $true, $true, $false), 'NoSwiftAction')
    'the caster itself' = @(@(1, $true, $true, $true, $true, $true, $false), 'TargetIsCaster')
    'a friendly target' = @(@(1, $true, $false, $false, $true, $true, $false), 'TargetNotHostile')
    'a hidden target' = @(@(1, $true, $false, $true, $false, $true, $false), 'TargetNotVisible')
    'an unconscious target' = @(@(1, $true, $false, $true, $true, $false, $false), 'TargetNotConscious')
    'a second target while a mark is active' = @(@(1, $true, $false, $true, $true, $true, $true), 'MarkAlreadyActive')
}
foreach ($name in $cases.Keys) {
    $a = $cases[$name][0]
    Check ([string]$rules::Evaluate($a[0], $a[1], $a[2], $a[3], $a[4], $a[5], $a[6]) -ceq $cases[$name][1]) ("C02A-1 selects the refusal " + $cases[$name][1] + ' for ' + $name + ' (refusal selection only; no budget observed here)')
}

# C02A-2: +L damage only for the caster's own melee (incl. an eligible melee AoO) against its own mark; the caster's -2 AC except vs its mark.
Check ($rules::DamageBonusFor(5, $true, $true, $true, $false, $false) -eq 5) 'C02A-2 an L5 rider melee on its mark adds +5 damage'
Check ($rules::DamageBonusFor(5, $true, $false, $true, $false, $false) -eq 0) 'C02A-2 no bonus against a different enemy'
Check ($rules::DamageBonusFor(5, $false, $true, $true, $false, $false) -eq 0) 'C02A-2 no bonus for another rider on the same target'
Check ($rules::DamageBonusFor(5, $true, $true, $false, $false, $false) -eq 0) 'C02A-2 no bonus for a ranged attack'
Check ($rules::DamageBonusFor(5, $true, $true, $true, $true, $false) -eq 0) 'C02A-2 no bonus for an area effect'
Check ($rules::DamageBonusFor(5, $true, $true, $true, $false, $true) -eq 0) 'C02A-2 no bonus for a pet or mount attack'
Check ($rules::CasterArmorPenaltyAgainst($true, $false) -eq 2 -and $rules::CasterArmorPenaltyAgainst($true, $true) -eq 0 -and $rules::CasterArmorPenaltyAgainst($false, $false) -eq 0) 'C02A-2 the rider has -2 AC against everyone but its mark, only while the mark is active'

# C02A-3: Demanding Challenge at 12, never 11; other attackers only; exempt only from one's own effect; capped at -2.
Check (-not $rules::HasDemandingChallenge(11) -and $rules::HasDemandingChallenge(12) -and $rules::HasDemandingChallenge(20)) 'C02A-3 Demanding Challenge from level 12, never 11'
Check ($rules::DemandingPenaltyFor(1) -eq 2 -and $rules::DemandingPenaltyFor(0) -eq 0) 'C02A-3 the penalty calculation: one other qualifying source gives -2, none gives 0 (actual threat and source identity not observed here)'
Check ($rules::DemandingPenaltyFor(2) -eq 2) 'C02A-3 the penalty calculation: two other qualifying sources still give -2 (no stacking; source identity not observed here)'

# The Challenge service core (CavalierChallengeLedger): caster-keyed marks, independent sources, close reasons, and the damage, AC and
# Demanding derivations over a supplied source set. Identities, levels and threat are inputs here; the game adapters resolve them.
$closeReason = [KingmakerMountedCombat.Domain.CavalierChallengeLedger+CloseReason]
$ledger = New-Object KingmakerMountedCombat.Domain.CavalierChallengeLedger
$closed = New-Object System.Collections.Generic.List[string]
$ledger.add_Closed([Action[string,string,KingmakerMountedCombat.Domain.CavalierChallengeLedger+CloseReason]]{ param($c, $t, $r) $closed.Add("${c}>${t}:${r}") })
Check ([string]$ledger.Evaluate('A', 'T', 2, $true, $true, $true, $true) -ceq 'None' -and $ledger.Count -eq 0) 'ledger: Evaluate accepts a legal target and records nothing (the pre-cast check)'
Check ([string]$ledger.Evaluate('', 'T', 2, $true, $true, $true, $true) -ceq 'InvalidIdentity' -and [string]$ledger.Evaluate('A', $null, 2, $true, $true, $true, $true) -ceq 'InvalidIdentity') 'ledger: an empty or null identity is refused as InvalidIdentity'
Check ([string]$ledger.Commit('A', 'A') -ceq 'TargetIsCaster' -and [string]$ledger.Commit($null, 'T') -ceq 'InvalidIdentity' -and $ledger.Count -eq 0) 'ledger: Commit refuses the caster itself and a missing identity'
Check ([string]$ledger.Commit('A', 'T') -ceq 'None' -and $ledger.MarkOf('A') -ceq 'T') 'ledger: Commit after the engine''s spend records A''s mark on T (no use or swift input: those were already spent)'
Check ([string]$ledger.Evaluate('A', 'U', 1, $true, $true, $true, $true) -ceq 'MarkAlreadyActive' -and [string]$ledger.Commit('A', 'U') -ceq 'MarkAlreadyActive' -and $ledger.MarkOf('A') -ceq 'T') 'ledger: a replacement is refused before and after the cast and the original mark stays'
Check ([string]$ledger.Commit('A', 'T') -ceq 'MarkAlreadyActive' -and $ledger.Count -eq 1) 'ledger: a duplicate is refused and nothing is added'
Check ([string]$ledger.Commit('B', 'T') -ceq 'None' -and (@($ledger.SourcesOn('T')) -join ',') -ceq 'A,B') 'ledger: a second caster marks the same target independently'
Check ($ledger.DamageBonus('A', 'T', 5, $true, $false, $false) -eq 5 -and $ledger.DamageBonus('A', 'U', 5, $true, $false, $false) -eq 0) 'ledger: the caster''s melee on its own mark gets +5 at L5; on a bystander nothing'
Check ($ledger.DamageBonus('C', 'T', 5, $true, $false, $false) -eq 0 -and $ledger.DamageBonus('A', 'T', 5, $false, $false, $false) -eq 0 -and $ledger.DamageBonus('A', 'T', 5, $true, $false, $true) -eq 0) 'ledger: no bonus for an unmarked rider, a ranged attack or a pet attack on the mark'
Check ($ledger.CasterArmorPenalty('A', 'U') -eq 2 -and $ledger.CasterArmorPenalty('A', 'T') -eq 0 -and $ledger.CasterArmorPenalty('C', 'U') -eq 0) 'ledger: the caster has -2 AC against a bystander, none against its mark; an unmarked rider has none'
Check ($ledger.Close('A', $closeReason::Invalidated) -and $ledger.MarkOf('A') -eq $null -and $ledger.MarkOf('B') -ceq 'T' -and $ledger.CasterArmorPenalty('A', 'U') -eq 0 -and ($closed -join ';') -ceq 'A>T:Invalidated') 'ledger: Close(A) removes only A''s state and reports it once; B''s mark stays'
[void]$ledger.Commit('A', 'T'); [void]$ledger.Commit('C', 'U'); $closed.Clear()
Check ($ledger.CloseTarget('T', $closeReason::TargetDead) -eq 2 -and $ledger.MarkOf('C') -ceq 'U' -and ($closed -join ';') -ceq 'A>T:TargetDead;B>T:TargetDead') 'ledger: CloseTarget(T, TargetDead) closes each caster''s mark on T separately and keeps the mark on U'
$closed.Clear()
Check ($ledger.CloseAll($closeReason::CombatEnded) -eq 1 -and $ledger.Count -eq 0 -and ($closed -join ';') -ceq 'C>U:CombatEnded') 'ledger: CloseAll(CombatEnded) closes every mark and reports each with its reason'
# Re-entrant and throwing handlers: all matching marks are removed before any handler runs; a throwing handler aborts nothing.
$reentrant = New-Object KingmakerMountedCombat.Domain.CavalierChallengeLedger
$events = New-Object System.Collections.Generic.List[string]
$reentrant.add_Closed([Action[string,string,KingmakerMountedCombat.Domain.CavalierChallengeLedger+CloseReason]]{ param($c, $t, $r) $events.Add("${c}>${t}"); if ($c -ceq 'A') { [void]$reentrant.Commit('B', 'U') }; throw 'handler fault' })
[void]$reentrant.Commit('A', 'T'); [void]$reentrant.Commit('B', 'T')
Check ($reentrant.CloseTarget('T', $closeReason::TargetDead) -eq 2 -and ($events -join ';') -ceq 'A>T;B>T' -and $reentrant.MarkOf('B') -ceq 'U' -and $reentrant.MarkOf('A') -eq $null) 'ledger: a re-entrant, throwing handler neither aborts the closures nor closes the handler''s new mark under the old reason'
# Same caster and target, two actual callback identities. Deferred deactivation must close only its own instance.
$deferred = New-Object KingmakerMountedCombat.Domain.CavalierChallengeLedger
$oldBuff = New-Object object
$newBuff = New-Object object
[void]$deferred.Commit('A', 'T', $oldBuff)
Check ($deferred.CloseOwned('A', $oldBuff, $closeReason::CombatEnded)) 'mark End releases the first buff before native deferred deactivation'
[void]$deferred.Commit('A', 'T', $newBuff)
Check (-not $deferred.CloseOwned('A', $oldBuff, $closeReason::Invalidated) -and [Object]::ReferenceEquals($deferred.SourceOf('A'),$newBuff) -and
    $deferred.IsMarkOf('A','T')) 'late deactivation from the prior buff preserves a new mark on the same pair'
Check ($deferred.CloseOwned('A', $newBuff, $closeReason::TargetUnconscious) -and $deferred.Count -eq 0) 'the successor closes on its own callback'
# Rehydration from the persistent native mark: no spend implied, no conflict overwritten.
$restored = New-Object KingmakerMountedCombat.Domain.CavalierChallengeLedger
Check (-not $restored.Restore('A', 'T', $null) -and $restored.Count -eq 0) 'ledger rejects a missing source before it can block another Challenge'
Check ($restored.Restore('A', 'T', $oldBuff) -and $restored.Restore('A', 'T', $oldBuff) -and -not $restored.Restore('A', 'U', $oldBuff) -and $restored.MarkOf('A') -ceq 'T' -and -not $restored.Restore('B', 'B', $newBuff)) 'ledger restores the identical mark only once without a cost'
Check (-not $restored.Restore('A','T',$newBuff) -and -not $restored.Restore('B','T',$oldBuff) -and [object]::ReferenceEquals($restored.SourceOf('A'),$oldBuff)) 'ledger refuses source substitution and transfer to a different caster'
# Kill attribution is read before the marks close.
$deaths = New-Object System.Collections.Generic.List[string]
$killingAttack = New-Object object
$restored.add_MarkedTargetKilled([Action[string,string,bool,object]]{ param($t, $k, $a, $attack) $deaths.Add(("${t}:${k}:${a}:" + [Object]::ReferenceEquals($attack,$killingAttack))) })
Check ($restored.Restore('B','T',$newBuff) -and $restored.SourcesOn('T').Count -eq 2) 'two restored casters hold distinct native marks on one foe'
Check ($restored.ReportDeath('T', 'A', $killingAttack) -eq 2 -and ($deaths -join ';') -ceq 'T:A:True:True' -and $restored.Count -eq 0) 'ledger: ReportDeath attributes the kill to a marking killer before closing every mark on the target'
$silent = New-Object KingmakerMountedCombat.Domain.CavalierChallengeLedger
$silentEvents = New-Object System.Collections.Generic.List[string]
$silent.add_Closed([Action[string,string,KingmakerMountedCombat.Domain.CavalierChallengeLedger+CloseReason]]{ param($c, $t, $r) $silentEvents.Add($c) })
[void]$silent.Commit('A', 'T'); $silent.Reset()
Check ($silent.Count -eq 0 -and $silentEvents.Count -eq 0 -and [string]$silent.Commit('A', 'U') -ceq 'None') 'ledger: Reset (a new game session) empties the mirror without raising a close, and a new mark may start'
$ledger = New-Object KingmakerMountedCombat.Domain.CavalierChallengeLedger
# C02A-3 over a supplied source set: A and B mark T; levels and current threat are inputs.
$levels = @{ 'A' = 12; 'B' = 12; 'L11' = 11 }
$threat = @{}
$levelOf = [Func[string,int]]{ param($id) if ($levels.ContainsKey($id)) { $levels[$id] } else { 1 } }
$threatens = [Func[string,string,bool]]{ param($source, $target) $threat.ContainsKey($source) -and $threat[$source] }
[void]$ledger.Commit('A', 'T'); [void]$ledger.Commit('B', 'T')
$threat['A'] = $true; $threat['B'] = $false
Check ($ledger.DemandingPenalty('T', 'A', $levelOf, $threatens) -eq 0 -and $ledger.DemandingPenalty('T', 'B', $levelOf, $threatens) -eq 2 -and
    $ledger.DemandingPenalty('T', 'A-pet', $levelOf, $threatens) -eq 2 -and $ledger.DemandingPenalty('T', 'X', $levelOf, $threatens) -eq 2) 'ledger C02A-3: A threatens, B not: A is exempt from its own effect; B, A''s pet and a third attacker meet A''s penalty'
$threat['B'] = $true
Check ($ledger.DemandingPenalty('T', 'A', $levelOf, $threatens) -eq 2 -and $ledger.DemandingPenalty('T', 'B', $levelOf, $threatens) -eq 2 -and $ledger.DemandingPenalty('T', 'X', $levelOf, $threatens) -eq 2) 'ledger C02A-3: both threaten: A meets B''s penalty and B meets A''s; a third attacker still -2 (no stacking)'
$threat['A'] = $false
Check ($ledger.DemandingPenalty('T', 'X', $levelOf, $threatens) -eq 2 -and $ledger.DemandingPenalty('T', 'B', $levelOf, $threatens) -eq 0) 'ledger C02A-3: A leaves threat: its contribution ends at once while B''s stays'
$threat['B'] = $false
Check ($ledger.DemandingPenalty('T', 'X', $levelOf, $threatens) -eq 0) 'ledger C02A-3: no source threatens: no penalty'
[void]$ledger.CloseAll($closeReason::CombatEnded); [void]$ledger.Commit('L11', 'T'); $threat['L11'] = $true
Check ($ledger.DemandingPenalty('T', 'X', $levelOf, $threatens) -eq 0) 'ledger C02A-3: a threatening level-11 source contributes no Demanding penalty'
$levels['L11'] = 12
Check ($ledger.DemandingPenalty('T', 'X', $levelOf, $threatens) -eq 2) 'ledger C02A-3: the same source at level 12 does'
# The resource formula the blueprint uses (a transcription of the native IncreasedByLevelStartPlusDivStep branch over these
# constants; the chassis probe reads the same values back from the built resource).
$formulaRows = @(1..20 | Where-Object { [KingmakerMountedCombat.Domain.CavalierChallengeRules]::NativeResourceAmount($_) -ne [KingmakerMountedCombat.Domain.CavalierChallengeRules]::DailyUses($_) })
Check ($formulaRows.Count -eq 0) ('resource: the native step formula equals the daily uses at every level 1-20' + $(if ($formulaRows.Count) { ' (differs at ' + ($formulaRows -join ',') + ')' } else { '' }))
Check ([KingmakerMountedCombat.Domain.CavalierChallengeRules]::NativeResourceAmount(3) -eq 1 -and [KingmakerMountedCombat.Domain.CavalierChallengeRules]::NativeResourceAmount(4) -eq 2 -and [KingmakerMountedCombat.Domain.CavalierChallengeRules]::NativeResourceAmount(19) -eq 7) 'resource: 1 at L3, 2 at L4, 7 at L19'
Write-Output ('CAVALIER CHALLENGE PASS=' + $script:pass + ' FAIL=' + $script:fail + '; the pure rules and the service core with supplied inputs, not a native run')
if ($script:fail -ne 0) { exit 1 }
& (Join-Path $PSScriptRoot 'Test-CavalierChassis.ps1') -ChallengeOnly
exit $LASTEXITCODE
