. (Join-Path $PSScriptRoot 'CavalierControlEvidence.ps1')

# Cavalier Sprint 03A Tactician reader (cavalier-tactician-share, cavalier-tactician-swift; the life run, cavalier-tactician-life, has its own
# reader below). The runs read the same
# foundation Manual as every combat fixture, branch at fixture step 1 and finish through step 13: no foe, combat,
# Challenge cast, debit or mark. Every assertion reads the recorded evidence (combatFixture.tactician). Each check
# runs on its own and every failure is reported together, so a failed action never hides an effect or a cleanup.
# Recipients are re-derived here from the recorded native facts of each range row, independently of the product's refusal.
# Review R4 strengthened the paid casts, the variant binding, the actor and pool continuity, the named recipient through each
# expiry and the expiry clock. A check that needs a field only record version 2 writes fails on an earlier receipt with the
# distinct message 'not recorded by this driver version'; it never passes.

$script:KmcTacticianStandardParent = 'f7b00160924a01a3b4abe63e91a3b2d4'
$script:KmcTacticianSwiftParent = '69cd01dcac2541e62de735eb8ae366b0'

# Review R4. The product's Tactician identities (CavalierBlueprintIds.cs: Tactician.<Key>.Standard, .Swift and .Buff; the
# reserved Volley Fire is excluded), so every visible variant and every share buff names its feat key and form. The self-test
# compares this table with the source.
$script:KmcTacticianIdentities = @(
    'Outflank|6d371f856985ec3212b6381f86128f4d|9232c700560df7468c9d6578676bb8c1|d43627e1ca57cb5b9cd47bd854b277e2'
    'TandemTrip|79c04afbdb3e34079666087082c4721d|815aa2a7834186dbacc8a68c88482f61|dcfb8dcde6d6a4e72e6216b4be920ebd'
    'CoordinatedDefense|77bb483b8a035460eea2df1f55b65f3a|86f47a7d1ff686f2802c2fefb48e8812|49fa1aaa57e7c0b1364b8950c7e9d09e'
    'ShieldedCaster|eef07597fc7900343dd8d386d71f1616|c7379a0217346eedbf6d74c99119b622|ecdbbee148c77d7e0e647f5d6078851a'
    'CoordinatedManeuvers|ab64b00d8f53cd91d59f354fad1cfa66|b4a78944510f1774b2809af4b7df48bc|177454335270efb2af1bd5008aa9d0e7'
    'ShakeItOff|0cf3203cafa7ddf3508d3142c745e265|27c39c34084ff94c462cee0fa057445f|2b725dc651ddffaf8a57668d3cfdc435'
    'SiezeTheMoment|44d23585326fb9fa2656ad294ff4f897|1348236d7e70e3e0d24a6d2e1a9917ad|4e905840356d6bd2dcebd1b860f9dd24'
    'PreciseStrike|67d9ab4e3157180aebe4e3377a58cd78|e0772ac821d515b2af9c5f624e19ceac|6adb20e161903f14eae0075faf0d4715'
    'ShieldWall|980645efe3eedc66dbb4bc97992e385e|ad30da49e96fa55e990f6288ad073853|5c59b6528e9bf130b956d3676b93d39c'
    'BackToBack|e3c9f22bce7b63d63e1342d0e4b149cb|0d6f7f870111f1195637f7e372f30af9|716a064c8f0b02d4eead4cd6524eb107'
    'AlliedSpellcaster|94e7584da78c520b5f7908bb3436bdc7|cb567cefbd20bfdbef41419ce5e731f0|b34c680e00fca056a4b8907c91784681'
)
# Review R4: the eleven native teamwork feats, pinned independently of the product graph from the extracted 2.1.7b blueprints
# (KingmakerBuffPlannerLab native-blueprints-2.1.7b, Kingmaker.Blueprints.Classes.BlueprintFeature/<Name>.<guid>.json, m_AssetGuid);
# the native blueprint name equals the product key.
$script:KmcTacticianNativeFeats = New-Object 'System.Collections.Generic.Dictionary[string,string]'
foreach ($pair in @('AlliedSpellcaster=9093ceeefe9b84746a5993d619d7c86f','BackToBack=c920f2cd2244d284aa69a146aeefcb2c','CoordinatedDefense=992fd59da1783de49b135ad89142c6d7',
        'CoordinatedManeuvers=b186cea78dce3a04aacff0a81786008c','Outflank=422dab7309e1ad343935f33a4d6e9f11','PreciseStrike=5662d1b793db90c4b9ba68037fd2a768',
        'ShakeItOff=6337b37f2a7c11b4ab0831d6780bce2a','ShieldedCaster=0b707584fc2ea724aa72c396c2230dc7','ShieldWall=8976de442862f82488a4b138a0a89907',
        'SiezeTheMoment=1191ef3065e6f8e4f9fbe1b7e3c0f760','TandemTrip=d26eb8ab2aabd0e45a4d7eec0340bbce')) {
    $script:KmcTacticianNativeFeats[$pair.Split('=')[0]] = $pair.Split('=')[1]
}
# The product key of a native teamwork feat guid; a guid outside the eleven fails.
function Get-KmcTacticianNativeKey([string]$Guid) {
    foreach ($entry in $script:KmcTacticianNativeFeats.GetEnumerator()) { if ($entry.Value -ceq $Guid) { return $entry.Key } }
    throw "Feat $Guid is not one of the eleven native teamwork feats."
}
$script:KmcTacticianVariantKey = New-Object 'System.Collections.Generic.Dictionary[string,string]'
$script:KmcTacticianVariantForm = New-Object 'System.Collections.Generic.Dictionary[string,string]'
$script:KmcTacticianBuffKey = New-Object 'System.Collections.Generic.Dictionary[string,string]'
foreach ($line in $script:KmcTacticianIdentities) {
    $parts = $line.Split('|')
    $script:KmcTacticianVariantKey[$parts[1]] = $parts[0]; $script:KmcTacticianVariantForm[$parts[1]] = 'Standard'
    $script:KmcTacticianVariantKey[$parts[2]] = $parts[0]; $script:KmcTacticianVariantForm[$parts[2]] = 'Swift'
    $script:KmcTacticianBuffKey[$parts[3]] = $parts[0]
}

# Review R4 expiry clock. Native 2.1.7b: Runner.Update calls Game.Tick once per frame; TimeController.Tick advances
# Player.GameTime by DeltaTime = Min(PlayerTimeScale * DebugTimeScale / 12, Time.deltaTime) through TimeSpan.FromSeconds
# (millisecond rounding); UnitBuffsController runs BuffCollection.Tick, which removes a buff in the first tick whose
# GameTime >= Buff.EndTime. GameModesFactory registers the TimeController third and UnitBuffsController much later; only that
# order matters (the clock advances before the buffs tick in the same Game.Tick). A share therefore ends no earlier than its
# record time plus its recorded remaining time and at most one tick later: 1/12 s at time scale 1, plus 1 ms rounding. Every
# other clock (a Cutscene, turn-based combat, a time scale above 1, AdvanceGameTime) only lengthens the step, so this bound can
# falsely fail and never falsely pass. Record version 2 also writes each expiry's previous unchanged sample (previous < end).
$script:KmcTacticianTickSeconds = 1.0 / 12.0
$script:KmcTacticianClockSlack = 0.001
$script:KmcTacticianNotRecorded = 'not recorded by this driver version'
# The fields record version 2 adds (the self-test checks that the driver writes each one).
$script:KmcTacticianV2Fields = @('recordVersion','teamwork','featFacts','variantFeats','variant','variantFeat','variantAction','commandSpell','commandExecutor','runFault','interruptedUnfinished','id','poolMax','previousGameSeconds','previousFrame')

function Test-KmcTacticianHas($Object, [string]$Name) { return $null -ne $Object -and $null -ne $Object.PSObject.Properties[$Name] }

# Record version 2 (review R4) is marked by tactician.recordVersion; receipts from the earlier driver have none.
function Test-KmcTacticianV2($T) { return (Test-KmcTacticianHas $T 'recordVersion') -and (Test-KmcManifestJsonInteger $T.recordVersion) -and [long]$T.recordVersion -ge 2 }

# A field the earlier driver never wrote: its value when present; on an earlier receipt an explicit not-recorded failure (never a
# pass); on a version 2 receipt an ordinary missing-field failure.
function Get-KmcTacticianRecorded($T, $Object, [string]$Name, [string]$Label) {
    if (Test-KmcTacticianHas $Object $Name) { return ,($Object.$Name) }
    if (!(Test-KmcTacticianV2 $T)) { throw "$Label $($script:KmcTacticianNotRecorded) (pre-R4 receipt, no recordVersion)." }
    throw "$Label is missing from a recordVersion $($T.recordVersion) record."
}

function Get-KmcTacticianVariantKey([string]$Guid, [string]$Form) {
    if (!$script:KmcTacticianVariantForm.ContainsKey($Guid)) { throw "Variant $Guid is not a Tactician variant." }
    if ($script:KmcTacticianVariantForm[$Guid] -cne $Form) { throw "Variant $Guid is the $($script:KmcTacticianVariantForm[$Guid]) form, not $Form." }
    return $script:KmcTacticianVariantKey[$Guid]
}

# The feat keys of a record's visible variants, each of the given form and each once.
function Get-KmcTacticianVariantKeys($Record, [string]$Form) {
    $keys = @(foreach ($v in (Get-KmcTacticianVariants $Record)) { Get-KmcTacticianVariantKey (([string]$v).Split(':')[0]) $Form })
    if (@($keys | Select-Object -Unique).Count -ne $keys.Count) { throw 'A feat has two visible variants.' }
    return ,([string[]]$keys)
}

# The feat key of the one share buff that a caster's shares in a snapshot use; every such share names the given feat.
function Get-KmcTacticianShareBuffKey($Every, [string]$Caster, [string]$Feat) {
    $shares = @(@($Every) | ForEach-Object { @($_.shares) } | Where-Object { [string]$_.caster -ceq $Caster })
    if ($shares.Count -eq 0) { throw "No share from $Caster to bind." }
    $buffs = @($shares | ForEach-Object { [string]$_.buff } | Select-Object -Unique)
    if ($buffs.Count -ne 1 -or !$script:KmcTacticianBuffKey.ContainsKey($buffs[0])) { throw "The shares from $Caster are not one Tactician share buff." }
    if (@($shares | Where-Object { [string]$_.feat -cne $Feat }).Count -ne 0) { throw "A share from $Caster names another feat than $Feat." }
    return $script:KmcTacticianBuffKey[$buffs[0]]
}

# The paid cast (review R4): the same caster before and after, the visible and available variant, the expected native command
# that acted and finished Success without a run fault or forced interruption, and exactly one use spent. The earlier driver
# wrote runFault and interruptedUnfinished only when they happened (so their absence there means neither did); version 2 always
# writes both.
function Assert-KmcTacticianPaid($T, $C, [string]$Caster, [string]$Action, [long]$PoolBefore) {
    if ([string]::IsNullOrEmpty($Caster)) { throw 'The expected caster is unreadable.' }
    if ([string]$C.before.id -cne $Caster) { throw 'The record before the cast is not the expected caster.' }
    if ([string]$C.after.id -cne $Caster) { throw 'The record after the cast is not the caster before it.' }
    if ($C.available -isnot [bool] -or !$C.available) { throw 'The variant was not available.' }
    if ($C.visible -isnot [bool] -or !$C.visible) { throw 'The variant was not visible.' }
    if ([string]$C.commandAction -cne $Action) { throw "The command was $($C.commandAction), not $Action." }
    if ($C.acted -isnot [bool] -or !$C.acted) { throw 'The command never acted.' }
    if ($C.finished -isnot [bool] -or !$C.finished) { throw 'The command never finished.' }
    if ([string]$C.result -cne 'Success') { throw "The command finished $($C.result), not Success." }
    foreach ($name in @('runFault','interruptedUnfinished')) {
        if (!(Test-KmcTacticianHas $C $name) -and (Test-KmcTacticianV2 $T)) { throw "$name is missing from a recordVersion $($T.recordVersion) cast." }
    }
    if ((Test-KmcTacticianHas $C 'runFault') -and $null -ne $C.runFault) { throw "The command run faulted: $($C.runFault)." }
    if ((Test-KmcTacticianHas $C 'interruptedUnfinished') -and ($C.interruptedUnfinished -isnot [bool] -or $C.interruptedUnfinished)) { throw 'The command was interrupted unfinished.' }
    $before = Get-KmcTacticianInt $C.before.pool 'pool before'
    $after = Get-KmcTacticianInt $C.after.pool 'pool after'
    if ($before -ne $PoolBefore) { throw "The pool before the cast was $before, not $PoolBefore." }
    if ($after -ne $before - 1) { throw "The cast spent $($before - $after) uses, not exactly one." }
    if ((Get-KmcTacticianInt $C.after.poolMax 'pool maximum after') -ne (Get-KmcTacticianInt $C.before.poolMax 'pool maximum before')) { throw 'The pool maximum changed across the cast.' }
}

# Record version 2: the command ran the variant of the expected form for the expected earned feat, executed by the caster.
function Assert-KmcTacticianCommand($T, $C, [string]$Caster, [string]$Action, [string]$Feat) {
    $variant = [string](Get-KmcTacticianRecorded $T $C 'variant' 'The cast variant')
    $variantFeat = [string](Get-KmcTacticianRecorded $T $C 'variantFeat' "The cast variant's feat")
    $variantAction = [string](Get-KmcTacticianRecorded $T $C 'variantAction' "The cast variant's action")
    $spell = [string](Get-KmcTacticianRecorded $T $C 'commandSpell' "The command's ability")
    $executor = [string](Get-KmcTacticianRecorded $T $C 'commandExecutor' "The command's executor")
    $null = Get-KmcTacticianVariantKey $variant $Action
    if ($variantAction -cne $Action) { throw "The cast variant's native action is $variantAction, not $Action." }
    if ([string]::IsNullOrEmpty($Feat) -or $variantFeat -cne $Feat) { throw "The cast variant names $variantFeat, not the earned $Feat." }
    if ($spell -cne $variant) { throw "The command ran $spell, not the variant $variant." }
    if ($executor -cne $Caster) { throw "The command's executor $executor is not the caster." }
    if (@($C.before.visible | Where-Object { [string]$_ -ceq "${variant}:castable" }).Count -ne 1) { throw 'The cast variant was not castable on the caster before the cast.' }
}

# Record version 2: each visible variant names the feat its earned-visibility component checks, its parent and native action;
# each is of the shown form and names an earned pick, and the variants name every pick exactly once.
function Assert-KmcTacticianVariantFeats($T, $Record, [string]$Form, [string]$Parent) {
    $entries = Get-KmcTacticianRecorded $T $Record 'variantFeats' "Variant feats of $($Record.id)"
    if ($entries -isnot [array]) { throw "Variant feats of $($Record.id) are not an array." }
    $variants = Get-KmcTacticianVariants $Record
    if ($entries.Count -ne $variants.Count) { throw 'variantFeats does not list every visible variant once.' }
    $picks = @($Record.picks | ForEach-Object { ([string]$_).Split(':')[1] })
    foreach ($v in $variants) {
        $guid = ([string]$v).Split(':')[0]; $state = ([string]$v).Split(':')[1]
        $e = @($entries | Where-Object { [string]$_.variant -ceq $guid })
        if ($e.Count -ne 1) { throw "Visible variant $guid has $($e.Count) feat records." }
        $null = Get-KmcTacticianVariantKey $guid $Form
        if ([string]$e[0].state -cne $state -or [string]$e[0].action -cne $Form -or [string]$e[0].parent -cne $Parent) { throw "Variant $guid is not recorded as the shown $Form form." }
        if ([string]$e[0].feat -cnotin $picks) { throw "Variant $guid names $($e[0].feat), not an earned pick." }
    }
    $feats = @($entries | ForEach-Object { [string]$_.feat })
    if (@($feats | Select-Object -Unique).Count -ne $feats.Count -or $feats.Count -ne $picks.Count) { throw 'The variants do not name each earned pick exactly once.' }
    return ,$entries
}

function Get-KmcTacticianFactHash($Unit, [string]$Guid) { return (Get-KmcTacticianFeatEntry $Unit $Guid).Split('/')[1] }

# Record version 2: the recorded fact instances of one feat on one unit (feats is one lookup per blueprint and cannot show two).
# Each entry is guid/hash/rank; a native duplicate grant raises the rank of the held instance (FeatureCollection.AddFact calls
# Feature.AddRank), so every instance must be rank 1. Returned as guid/hash, comparable with a feats entry.
function Get-KmcTacticianInstances($T, $Unit, [string]$Guid) {
    $facts = Get-KmcTacticianRecorded $T $Unit 'featFacts' "Fact instances of $($Unit.id)"
    if ($facts -isnot [array]) { throw "Fact instances of $($Unit.id) are not an array." }
    $found = foreach ($fact in @($facts | Where-Object { (Get-KmcTacticianFeatGuid ([string]$_)) -ceq $Guid })) {
        $parts = ([string]$fact).Split('/')
        if ($parts.Count -ne 3 -or $parts[2] -cne '1') { throw "Fact $fact of $($Unit.id) is not one instance of rank 1." }
        $parts[0] + '/' + $parts[1]
    }
    return ,([string[]]@($found))
}

# Record version 2: the derived teamwork map, product key -> native feat guid, for exactly the eleven product keys.
function Get-KmcTacticianTeamwork($T) {
    $entries = Get-KmcTacticianRecorded $T $T 'teamwork' 'The teamwork map'
    $map = New-Object 'System.Collections.Generic.Dictionary[string,string]'
    foreach ($entry in @($entries)) {
        $key = ([string]$entry).Split('=')[0]; $value = (([string]$entry) + '=').Split('=')[1]; $feat = $value.Split('/')[0]
        if ($map.ContainsKey($key) -or $feat -cnotmatch '^[0-9a-f]{32}$') { throw "Teamwork entry $entry is repeated or names no native feat." }
        # Pinned: the recorded map must name, for each key, the native 2.1.7b feat of that name.
        if (!$script:KmcTacticianNativeFeats.ContainsKey($key) -or $value -cne ($script:KmcTacticianNativeFeats[$key] + '/' + $key)) { throw "Teamwork entry $entry is not the native $key feat." }
        $map[$key] = $feat
    }
    $expected = @($script:KmcTacticianIdentities | ForEach-Object { $_.Split('|')[0] } | Sort-Object)
    if ((@($map.Keys | Sort-Object) -join ',') -cne ($expected -join ',') -or @($map.Values | Select-Object -Unique).Count -ne $map.Count) { throw 'The teamwork map does not name eleven distinct feats for the eleven keys.' }
    return ,$map
}

# The key of a variant or share buff names its native feat: a variant or buff of key X wired to feat Y fails.
function Assert-KmcTacticianKeyFeat($Map, [string]$Key, [string]$Feat, [string]$Label) {
    if (!$Map.ContainsKey($Key) -or $Map[$Key] -cne $Feat) { throw "$Label is the $Key identity but names feat $Feat." }
}

# Record version 2: the previous unchanged sample precedes the recorded end, which precedes or equals the observation.
function Assert-KmcTacticianBracket($T, $Record, [double]$End, [string]$Label) {
    $previous = Get-KmcTacticianRecorded $T $Record 'previousGameSeconds' "$Label's previous sample"
    if (!(Test-KmcTacticianNumber $previous) -or !(Test-KmcTacticianNumber $Record.gameSeconds)) { throw "$Label has no sample times." }
    if ([double]$previous -ge $End) { throw ("$Label's previous unchanged sample ({0:0.000}) is not before the recorded end ({1:0.000})." -f [double]$previous, $End) }
    if ($End -gt [double]$Record.gameSeconds + 0.000001) { throw "$Label was observed before the recorded end." }
    # The previous sample is the frame just before the observation and at most one native tick earlier, so the removal lies in
    # (previous, observed] within one tick of the end; a skipped host frame cannot hide an early removal.
    $previousFrame = Get-KmcTacticianRecorded $T $Record 'previousFrame' "$Label's previous frame"
    if (!(Test-KmcManifestJsonInteger $previousFrame) -or !(Test-KmcManifestJsonInteger $Record.frame) -or [long]$Record.frame - [long]$previousFrame -ne 1) { throw "$Label's previous sample is not the frame just before the observation." }
    if ([double]$Record.gameSeconds - [double]$previous -gt $script:KmcTacticianTickSeconds + $script:KmcTacticianClockSlack) { throw ("$Label's previous sample is {0:0.000} s before the observation, more than one native tick." -f ([double]$Record.gameSeconds - [double]$previous)) }
}

# Each unit of a snapshot holds the feat as at most one fact instance: the given owners exactly one (the same instance as their
# feats entry); any other unit exactly as many as it has carrying shares of the feat (0 or 1), that instance being the carried one.
function Assert-KmcTacticianInstances($T, $World, [string]$Guid, [string[]]$Owners, [string]$Label) {
    foreach ($unit in @($World)) {
        $instances = Get-KmcTacticianInstances $T $unit $Guid
        if ($Owners -ccontains [string]$unit.id) {
            if ($instances.Count -ne 1 -or $instances[0] -cne (Get-KmcTacticianFeatEntry $unit $Guid)) { throw "$Label : owner $($unit.id) does not hold its own feat as exactly one instance." }
            continue
        }
        $carriers = @($unit.shares | Where-Object { [string]$_.feat -ceq $Guid -and $_.carries -is [bool] -and $_.carries })
        if ($instances.Count -ne $carriers.Count -or $instances.Count -gt 1) { throw "$Label : $($unit.id) holds $($instances.Count) instances with $($carriers.Count) carriers." }
        if ($instances.Count -eq 1 -and $instances[0].Split('/')[1] -cne [string]$carriers[0].carried) { throw "$Label : $($unit.id) holds another instance than the carried one." }
    }
}

# An observed end against the native clock: no earlier than the recorded end and at most one native tick later.
function Assert-KmcTacticianLag($Observed, [double]$End, [string]$Label) {
    if (!(Test-KmcTacticianNumber $Observed)) { throw "$Label has no game time." }
    $lag = [double]$Observed - $End
    if ($lag -lt -0.000001) { throw ("$Label was recorded {0:0.000} s before the recorded end." -f (-$lag)) }
    if ($lag -gt $script:KmcTacticianTickSeconds + $script:KmcTacticianClockSlack) { throw ("$Label was recorded {0:0.000} s after the recorded end (late; one native tick is at most {1:0.000} s)." -f $lag, ($script:KmcTacticianTickSeconds + $script:KmcTacticianClockSlack)) }
}

# The remaining time of the one share from a caster on a unit in a snapshot.
function Get-KmcTacticianRemaining($World, [string]$Id, [string]$Caster) {
    $shares = @((Get-KmcTacticianUnit $World $Id).shares | Where-Object { [string]$_.caster -ceq $Caster })
    if ($shares.Count -ne 1 -or !(Test-KmcTacticianNumber $shares[0].remaining)) { throw "$Id does not hold exactly one timed share from $Caster." }
    return [double]$shares[0].remaining
}

function Test-KmcTacticianNumber($Value) {
    return (Test-KmcManifestJsonInteger $Value) -or $Value -is [double] -or $Value -is [decimal] -or $Value -is [single]
}

function Get-KmcTacticianInt($Value, [string]$Label) {
    if (!(Test-KmcManifestJsonInteger $Value)) { throw "$Label is not an integer." }
    return [long]$Value
}

function Get-KmcTacticianFeatGuid([string]$Entry) { return $Entry.Split('/')[0] }

# The ids of the units in a snapshot (a world or an every-unit share list) holding a share whose caster is $Caster.
function Get-KmcTacticianShareSet($World, [string]$Caster) {
    if ($World -isnot [array]) { throw 'Snapshot is not an array.' }
    $ids = foreach ($unit in $World) {
        if ($unit.shares -isnot [array]) { throw 'Unit shares are not an array.' }
        if (@($unit.shares | Where-Object { [string]$_.caster -ceq $Caster }).Count -gt 0) { [string]$unit.id }
    }
    return ,([string[]]@($ids | Sort-Object -Unique))
}

# Per unit, the sorted casters of its shares (the share count and sources, independent of the remaining time).
function Get-KmcTacticianSources($Every) {
    if ($Every -isnot [array]) { throw 'Every-unit share list is not an array.' }
    return ((@($Every | Sort-Object { [string]$_.id } | ForEach-Object { [string]$_.id + '=' + (@($_.shares | ForEach-Object { [string]$_.caster } | Sort-Object) -join ',') })) -join '|')
}

# Admitted iff not the caster, an ally, conscious, not blind, the caster not hidden from it, in native range and in line of sight.
function Get-KmcTacticianDerived($Range) {
    if ($Range -isnot [array] -or $Range.Count -eq 0) { throw 'Range is not a non-empty array.' }
    $ids = foreach ($row in $Range) {
        foreach ($field in @('isCaster','ally','conscious','blind','casterHidden','inRange','los')) {
            if ($row.$field -isnot [bool]) { throw "Range row $($row.id) lacks $field." }
        }
        if (!$row.isCaster -and $row.ally -and $row.conscious -and !$row.blind -and !$row.casterHidden -and $row.inRange -and $row.los) { [string]$row.id }
    }
    return ,([string[]]@($ids | Sort-Object -Unique))
}

# The product's refusal is "None" exactly for the derived set, and the range names the caster once.
function Assert-KmcTacticianRefusals($Range, [string]$Caster) {
    $derived = Get-KmcTacticianDerived $Range
    $casterRows = @($Range | Where-Object { $_.isCaster })
    if ($casterRows.Count -ne 1 -or [string]$casterRows[0].id -cne $Caster) { throw 'Range does not name the caster exactly once.' }
    $wrong = @($Range | Where-Object { ([string]$_.refusal -ceq 'None') -ne ($derived -ccontains [string]$_.id) } | ForEach-Object { "$($_.id)=$($_.refusal)" })
    if ($wrong.Count -ne 0) { throw ('Product refusal differs from the derived admission: ' + ($wrong -join ', ')) }
}

function Assert-KmcTacticianDurations($Every, [string]$Caster, [double]$Low, [double]$High, [string]$Feat) {
    foreach ($unit in @($Every)) {
        foreach ($s in @($unit.shares | Where-Object { [string]$_.caster -ceq $Caster })) {
            if (!(Test-KmcTacticianNumber $s.remaining) -or [double]$s.remaining -lt $Low -or [double]$s.remaining -gt $High -or
                ($Feat -and [string]$s.feat -cne $Feat)) { throw "Share from $Caster on $($unit.id) is not $Low-$High s of the pick." }
        }
    }
}

function Get-KmcTacticianUnit($World, [string]$Id) {
    $match = @($World | Where-Object { [string]$_.id -ceq $Id })
    if ($match.Count -ne 1) { throw "World snapshot does not hold exactly one $Id." }
    return $match[0]
}

function Test-KmcTacticianHasFeat($Unit, [string]$Guid) {
    if ($Unit.feats -isnot [array]) { throw 'Unit feats are not an array.' }
    return @($Unit.feats | Where-Object { (Get-KmcTacticianFeatGuid ([string]$_)) -ceq $Guid }).Count -gt 0
}

function Get-KmcTacticianFeatEntry($Unit, [string]$Guid) {
    $match = @($Unit.feats | Where-Object { (Get-KmcTacticianFeatGuid ([string]$_)) -ceq $Guid })
    if ($match.Count -ne 1) { throw "Unit $($Unit.id) does not list the feat exactly once." }
    return [string]$match[0]
}

function Get-KmcTacticianCarriers($Unit) { return @($Unit.shares | Where-Object { $_.carries -is [bool] -and $_.carries }).Count }

function Test-KmcTacticianSameSet([string[]]$A, [string[]]$B) {
    return ($A -join '|') -ceq ($B -join '|')
}

# Variant entries are every visible entry other than the two parents.
function Get-KmcTacticianVariants($Record) {
    if ($Record.visible -isnot [array]) { throw 'Visible abilities are not an array.' }
    return ,@($Record.visible | Where-Object { ([string]$_).Split(':')[0] -cnotin @($script:KmcTacticianStandardParent,$script:KmcTacticianSwiftParent) })
}

# The mounted-control owners at the finish: the foundation owner and every Tactician hire (each a Cavalier with its own KMC Horse).
# Life: the second hire is retrained into Fighter at the end (its native rebuild releases the Horse), so once the recorded respec has
# started it owns no Horse and is not a mounted-control owner; the life reader checks the retrained state and the Horse's fate.
function Get-KmcTacticianControlOwners($Request, $Holder) {
    $t = $Holder.combatFixture.tactician
    $hires = if ($Request.scenario -cin @('cavalier-tactician-share','cavalier-tactician-combat')) { @($t.hire0[0].id,$t.hire1[0].id) }
        elseif ($Request.scenario -ceq 'cavalier-tactician-life') {
            $respec = $t.PSObject.Properties['respec']
            $retrained = $null -ne $respec -and $null -ne $respec.Value -and $null -ne $respec.Value.PSObject.Properties['started'] -and $respec.Value.started -is [bool] -and $respec.Value.started
            if ($retrained) { @($t.hire0[0].id) } else { @($t.hire0[0].id,$t.hire1[0].id) } }
        elseif ($Request.scenario -ceq 'cavalier-tactician-swift') { @($t.hire0[0].id) } else { throw 'Not a Tactician scenario.' }
    $ids = @([string]$Holder.owner.id) + @($hires | ForEach-Object { [string]$_ })
    if ($Holder.owner.id -cne $Holder.combatFixture.rider -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -ne 0 -or
        @($ids | Select-Object -Unique).Count -ne $ids.Count) { throw 'Tactician control owners are not distinct native identities.' }
    $ids
}

function Assert-KmcCavalierTacticianEvidence($Request, $Cold, [switch]$PassThru) {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) {
        try { $null = & $Body; $passed.Add($Name) }
        catch { $failures.Add($Name + ': ' + $_.Exception.Message) }
    }
    $share = $Request.scenario -ceq 'cavalier-tactician-share'
    $swift = $Request.scenario -ceq 'cavalier-tactician-swift'
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    $t = $f.tactician

    Step 'identity' {
        $allowed = if ($share) { @('cav03-tactician-share-01','cav03-tactician-share-02','cav03-tactician-share-03','cav03-tactician-share-04') } elseif ($swift) { @('cav03-tactician-swift-01','cav03-tactician-swift-02') } else { @() }
        if ($Request.runId -cnotin $allowed -or $f.runId -cne $Request.runId -or $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or
            $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
            $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
            $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Tactician source, candidate or actor differs.' }
        $ids = @($f.rider,$f.horse,$f.control)
        if (@($ids | Select-Object -Unique).Count -ne 3 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Three distinct native identities required.' }
    }
    Step 'no combat' {
        foreach ($prop in @('foe','beforeCombat','afterCombat','beforeCommand','afterCommand','debits','events','command','markAfterRemoval','checkpoint')) {
            if ($null -ne $f.PSObject.Properties[$prop]) { throw "Tactician run recorded Challenge combat evidence ($prop)." }
        }
        if (@($f.levels).Count -ne 0) { throw 'The foundation owner was levelled.' }
        if ((Get-KmcTacticianInt $f.initialChallenge.marks 'initial marks') -ne 0 -or (Get-KmcTacticianInt $f.stage 'stage') -ne 13) { throw 'Tactician run did not finish through its own step without a mark.' }
    }
    Step 'control identity' {
        if ($f.controlBefore.feature -isnot [bool] -or $f.controlBefore.feature) { throw 'The control holds Challenge.' }
        foreach ($control in @($f.controlIdentityBefore,$f.controlIdentityAfter)) {
            if ($control.id -cne $f.control -or $control.featureIdentities -isnot [array] -or $control.features -isnot [array] -or
                $control.featureCount -ne $control.featureIdentities.Count -or $control.featureCount -ne $control.features.Count -or
                $control.hasPet -isnot [bool] -or $control.hasPet -or (Get-KmcTacticianInt $control.cavalierLevel 'control Cavalier level') -ne 0) { throw 'Ordinary control identity is incomplete.' }
        }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'Full ordinary control identity changed.' }
    }
    Step 'cleanup' {
        if ($f.cleanup.errors -isnot [array] -or $f.cleanup.errors.Count -ne 0 -or $f.cleanup.pauseRestored -isnot [bool] -or !$f.cleanup.pauseRestored) { throw 'Fixture cleanup faulted or left the pause changed.' }
    }
    Step 'restored' {
        if ($t.aiRestored -isnot [bool] -or !$t.aiRestored -or $t.autoLevelRestored -isnot [bool] -or !$t.autoLevelRestored) { throw 'AI or auto-level was not restored.' }
    }
    Step 'withdrawn exact' {
        if ($t.withdrawnExact -isnot [bool] -or !$t.withdrawnExact) { throw 'The private publication was not withdrawn exactly.' }
    }
    Step 'older checkpoint' {
        $o = $t.olderCheckpoint
        if ($o.id -cne $f.rider -or (Get-KmcTacticianInt $o.cavalier 'older Cavalier level') -ne 1 -or $o.tactician -isnot [bool] -or $o.tactician -or
            $o.picks -isnot [array] -or $o.picks.Count -ne 0) { throw 'The pre-Sprint-03 owner received a retroactive Tactician.' }
    }

    if ($share) {
        $a = $null; $b = $null; $guid = $null; $castSet = $null; $setB = $null
        try { $a = [string]$t.hire0[0].id; $b = [string]$t.hire1[0].id; $guid = Get-KmcTacticianFeatGuid ([string]$t.feat) } catch { }
        try { $castSet = Get-KmcTacticianDerived $t.range } catch { }
        try { $setB = Get-KmcTacticianDerived $t.second.range } catch { }
        # The derived recipient sets, guarded: an unreadable range or identity fails each check that needs it.
        function Get-CastSet { if ($null -eq $castSet -or [string]::IsNullOrEmpty($a) -or [string]::IsNullOrEmpty($guid)) { throw 'The range, hire or feat is unreadable.' }; return ,$castSet }
        function Get-SetB { if ($null -eq $setB -or [string]::IsNullOrEmpty($b) -or [string]::IsNullOrEmpty($guid)) { throw 'The second range, hire or feat is unreadable.' }; return ,$setB }
        Step 'share hires' {
            foreach ($levels in @($t.hire0,$t.hire1)) {
                if ($levels -isnot [array] -or $levels.Count -ne 1) { throw 'Each hire has exactly one level record.' }
                $r = $levels[0]
                if ((Get-KmcTacticianInt $r.cavalier 'hire Cavalier level') -ne 1 -or $r.tactician -isnot [bool] -or !$r.tactician -or $r.greater -isnot [bool] -or $r.greater -or
                    $r.picks -isnot [array] -or $r.picks.Count -ne 1 -or [string]$r.picks[0] -cnotmatch '^1:[0-9a-f]{32}$' -or
                    (Get-KmcTacticianInt $r.poolMax 'pool maximum') -ne 1 -or (Get-KmcTacticianInt $r.pool 'pool') -ne 1) { throw 'A hire is not an L1 Tactician with one pick and one use.' }
                if (@($r.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -ne 1) { throw 'The standard parent is not shown.' }
                $variants = Get-KmcTacticianVariants $r
                if ($variants.Count -ne 1 -or ([string]$variants[0]) -cnotlike '*:castable') { throw 'A hire does not show exactly one castable variant.' }
            }
        }
        Step 'share pick' {
            $pickA = ([string]$t.hire0[0].picks[0]).Split(':')[1]
            $pickB = ([string]$t.hire1[0].picks[0]).Split(':')[1]
            if ($pickA -cne $pickB -or !([string]$t.feat).StartsWith($pickA + '/', [StringComparison]::Ordinal)) { throw 'The hires do not share the recorded pick.' }
            $ids = @($f.rider,$f.horse,$f.control,[string]$t.hire0[0].id,[string]$t.hire1[0].id)
            if (@($ids | Select-Object -Unique).Count -ne 5 -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Hire identities are not distinct.' }
        }
        Step 'share cast action' { Assert-KmcTacticianPaid $t $t.cast $a 'Standard' 1 }
        Step 'share cast command' { Assert-KmcTacticianCommand $t $t.cast $a 'Standard' $guid }
        # Each hire's one visible variant is the standard form of the key whose share buff its own cast delivered, naming its pick.
        # Review R4: against the pinned native feats (readable from earlier receipts too): the recorded feat is the native feat of
        # its name, and both hires' visible variant and delivered share buff carry that feat's key.
        Step 'share native feat' {
            if ([string]::IsNullOrEmpty($guid)) { throw 'The feat is unreadable.' }
            $key = Get-KmcTacticianNativeKey $guid
            if (([string]$t.feat) -cne ($guid + '/' + $key)) { throw "The recorded feat $($t.feat) is not the native $key feat." }
            foreach ($side in @(@{ record = 'hire0'; every = $t.cast.everyAfter; caster = $a }, @{ record = 'hire1'; every = $t.second.everyAfter; caster = $b })) {
                $keys = Get-KmcTacticianVariantKeys (@($t.($side.record))[0]) 'Standard'
                if ($keys.Count -ne 1 -or $keys[0] -cne $key) { throw "$($side.record)'s visible variant is not the $key variant." }
                if ((Get-KmcTacticianShareBuffKey $side.every $side.caster $guid) -cne $key) { throw "$($side.record)'s share buff is not the $key buff." }
            }
        }
        Step 'share variant binding' {
            foreach ($side in @(@{ record = 'hire0'; every = $t.cast.everyAfter; caster = $a }, @{ record = 'hire1'; every = $t.second.everyAfter; caster = $b })) {
                $r = @($t.($side.record))[0]
                $variants = Get-KmcTacticianVariants $r
                if ($variants.Count -ne 1) { throw "$($side.record) does not show exactly one variant." }
                $key = Get-KmcTacticianVariantKey (([string]$variants[0]).Split(':')[0]) 'Standard'
                if ([string]::IsNullOrEmpty($guid) -or ([string]$r.picks[0]).Split(':')[1] -cne $guid) { throw "$($side.record) did not pick the shared feat." }
                $shared = Get-KmcTacticianShareBuffKey $side.every $side.caster $guid
                if ($shared -cne $key) { throw "$($side.record) shows the $key variant but its cast delivered the $shared share." }
            }
        }
        # Record version 2 (required, never skipped): each hire's visible variant names its earned pick in the standard form.
        Step 'share variant feats' {
            foreach ($name in @('hire0','hire1')) { $null = Assert-KmcTacticianVariantFeats $t (@($t.$name)[0]) 'Standard' $script:KmcTacticianStandardParent }
        }
        # Record version 2: every variant's and share buff's product key names the native feat the derived teamwork map gives it.
        Step 'share feat keys' {
            $map = Get-KmcTacticianTeamwork $t
            if (([string]$t.feat).Split('/')[0] -cne $guid -or @($map.Values) -cnotcontains $guid) { throw 'The shared feat is not in the teamwork map.' }
            foreach ($name in @('hire0','hire1')) {
                foreach ($e in @((Get-KmcTacticianRecorded $t (@($t.$name)[0]) 'variantFeats' "Variant feats of $name"))) {
                    Assert-KmcTacticianKeyFeat $map $script:KmcTacticianVariantKey[[string]$e.variant] ([string]$e.feat) "Variant $($e.variant)"
                }
            }
            foreach ($c in @($t.cast, $t.second)) {
                $variant = [string](Get-KmcTacticianRecorded $t $c 'variant' 'The cast variant')
                if (!$script:KmcTacticianVariantKey.ContainsKey($variant)) { throw "Cast variant $variant is not a Tactician variant." }
                Assert-KmcTacticianKeyFeat $map $script:KmcTacticianVariantKey[$variant] ([string](Get-KmcTacticianRecorded $t $c 'variantFeat' "The cast variant's feat")) "Cast variant $variant"
            }
            foreach ($every in @($t.cast.everyAfter, $t.second.everyAfter)) {
                foreach ($s in @(@($every) | ForEach-Object { @($_.shares) })) {
                    if (!$script:KmcTacticianBuffKey.ContainsKey([string]$s.buff)) { throw "Share buff $($s.buff) is not a Tactician buff." }
                    Assert-KmcTacticianKeyFeat $map $script:KmcTacticianBuffKey[[string]$s.buff] ([string]$s.feat) "Share buff $($s.buff)"
                }
            }
        }
        # One continuous caster and pool from each hire's level record through its casts to the final snapshot.
        Step 'share continuity' {
            $h0 = @($t.hire0)[0]; $h1 = @($t.hire1)[0]
            foreach ($pair in @(@($h0,$a),@($h1,$b))) {
                $r = $pair[0]; $id = [string]$pair[1]
                if ([string]::IsNullOrEmpty($id) -or [string]::IsNullOrEmpty($guid)) { throw 'The hire or feat is unreadable.' }
                $entry = Get-KmcTacticianFeatEntry $r $guid
                foreach ($snapshot in @($t.beforeShare, $t.final)) {
                    if ((Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $snapshot $id) $guid) -cne $entry) { throw "Hire $id does not keep one fact of its pick from its level record on." }
                }
            }
            $poolA = Get-KmcTacticianInt $h0.pool 'hire A pool'
            foreach ($value in @((Get-KmcTacticianUnit $t.beforeShare $a).pool, $t.cast.before.pool)) {
                if ((Get-KmcTacticianInt $value 'A pool before the cast') -ne $poolA) { throw 'Hire A pool changed between its level record and its cast.' }
            }
            $spentA = Get-KmcTacticianInt $t.cast.after.pool 'A pool after the cast'
            foreach ($value in @((Get-KmcTacticianUnit $t.cast.world $a).pool, (Get-KmcTacticianUnit $t.afterMovement $a).pool, $t.refused.before.pool, $t.refused.after.pool,
                    (Get-KmcTacticianUnit $t.second.world $a).pool, (Get-KmcTacticianUnit $t.final $a).pool)) {
                if ((Get-KmcTacticianInt $value 'A pool after the cast') -ne $spentA) { throw 'Hire A pool changed after its cast (refill, refund or second spend).' }
            }
            $poolB = Get-KmcTacticianInt $h1.pool 'hire B pool'
            foreach ($value in @((Get-KmcTacticianUnit $t.beforeShare $b).pool, (Get-KmcTacticianUnit $t.refused.world $b).pool, $t.second.before.pool)) {
                if ((Get-KmcTacticianInt $value 'B pool before its cast') -ne $poolB) { throw 'Hire B pool changed before its cast.' }
            }
            $spentB = Get-KmcTacticianInt $t.second.after.pool 'B pool after its cast'
            foreach ($value in @((Get-KmcTacticianUnit $t.second.world $b).pool, (Get-KmcTacticianUnit $t.final $b).pool)) {
                if ((Get-KmcTacticianInt $value 'B pool after its cast') -ne $spentB) { throw 'Hire B pool changed after its cast.' }
            }
        }
        Step 'share product refusal' {
            Assert-KmcTacticianRefusals $t.range $a
            $world = @($t.cast.world | ForEach-Object { [string]$_.id } | Sort-Object)
            $ranged = @($t.range | ForEach-Object { [string]$_.id } | Sort-Object)
            if (!(Test-KmcTacticianSameSet $world $ranged)) { throw 'Range does not cover every observed unit.' }
        }
        Step 'share recipients' {
            if ((Get-CastSet).Count -eq 0) { throw 'No unit is admitted.' }
            if (@($t.cast.everyBefore | Where-Object { @($_.shares | Where-Object { [string]$_.caster -ceq $a }).Count -gt 0 }).Count -ne 0) { throw 'A share from the caster existed before the cast.' }
            $actual = Get-KmcTacticianShareSet $t.cast.everyAfter $a
            if (!(Test-KmcTacticianSameSet $actual (Get-CastSet))) { throw ('Recipients in the area (' + ($actual -join ',') + ') differ from the derived set (' + ((Get-CastSet) -join ',') + ').') }
        }
        Step 'share duration' {
            $null = Get-CastSet
            Assert-KmcTacticianDurations $t.cast.everyAfter $a 15 18.5 $guid
        }
        Step 'share new holders' {
            foreach ($id in (Get-CastSet)) {
                $prior = Get-KmcTacticianUnit $t.beforeShare $id
                if (Test-KmcTacticianHasFeat $prior $guid) { continue }
                $now = Get-KmcTacticianUnit $t.cast.world $id
                if (!(Test-KmcTacticianHasFeat $now $guid) -or (Get-KmcTacticianCarriers $now) -ne 1) { throw "Recipient $id does not carry the feat once." }
            }
        }
        Step 'share permanent owner' {
            if (!(Test-KmcTacticianHasFeat (Get-KmcTacticianUnit $t.beforeShare $b) $guid)) { throw 'The second hire is not pre-trained.' }
            foreach ($id in (Get-CastSet)) {
                $prior = Get-KmcTacticianUnit $t.beforeShare $id
                if (!(Test-KmcTacticianHasFeat $prior $guid)) { continue }
                $now = Get-KmcTacticianUnit $t.cast.world $id
                if (@($now.shares | Where-Object { [string]$_.caster -ceq $a -and ($_.carries -isnot [bool] -or $_.carries) }).Count -ne 0 -or
                    (Get-KmcTacticianFeatEntry $now $guid) -cne (Get-KmcTacticianFeatEntry $prior $guid)) { throw "Permanent owner $id carries or replaced its feat." }
            }
        }
        Step 'share movement' {
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $t.everyAfterMovement $a) (Get-CastSet)) -or
                !(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $t.afterMovement $a) (Get-KmcTacticianShareSet $t.cast.world $a))) { throw 'Movement changed the recipients.' }
            $left = 0; $entered = 0
            foreach ($row in @($t.range)) {
                $next = @($t.rangeAfterMovement | Where-Object { [string]$_.id -ceq [string]$row.id })
                if ($next.Count -ne 1 -or $row.inRange -isnot [bool] -or $next[0].inRange -isnot [bool]) { throw "Range after movement lacks $($row.id)." }
                if ($row.inRange -and !$next[0].inRange) { $left++ }
                if (!$row.inRange -and $next[0].inRange) { $entered++ }
            }
            if ($left -lt 1 -or $entered -lt 1) { throw 'No leaver and entrant crossed the boundary.' }
        }
        Step 'share pause' {
            $p = $t.pause
            if ($p.held -isnot [bool] -or !$p.held -or !(Test-KmcTacticianNumber $p.gameSecondsBefore) -or !(Test-KmcTacticianNumber $p.gameSecondsAfter) -or
                [double]$p.gameSecondsAfter -ne [double]$p.gameSecondsBefore) { throw 'Game time passed or the pause was not held.' }
            $before = @($p.before); $after = @($p.after)
            if ($before.Count -eq 0 -or $before.Count -ne $after.Count) { throw 'Pause snapshots differ in size.' }
            foreach ($unit in $before) {
                $other = Get-KmcTacticianUnit $after ([string]$unit.id)
                $x = (@($unit.shares | ForEach-Object { [string]$_.caster + '=' + [double]$_.remaining }) -join '|')
                $y = (@($other.shares | ForEach-Object { [string]$_.caster + '=' + [double]$_.remaining }) -join '|')
                if ($x -cne $y) { throw "Time passed on $($unit.id) while paused." }
            }
        }
        Step 'share refused' {
            $r = $t.refused
            if ($r.available -isnot [bool] -or $r.available -or $r.before.id -cne $a -or $r.after.id -cne $a -or $r.finished -isnot [bool]) { throw 'The cast without a use was available or not the first caster.' }
            # Native: UnitUseAbility.OnAction returns Fail for an unavailable spell and the command finishes. A command that had to be
            # interrupted shows nothing was spent, not that the game refused it, so it is inconclusive (a failure here).
            if (!$r.finished) { throw 'The refused cast never finished (interrupted: inconclusive).' }
            if ([string]$r.result -cne 'Fail') { throw "The refused cast finished with $($r.result), not the native Fail." }
            $before = Get-KmcTacticianInt $r.before.pool 'refused pool before'
            if ($before -ne 0 -or (Get-KmcTacticianInt $r.after.pool 'refused pool after') -ne $before) { throw 'The refused cast changed the pool.' }
            if ((Get-KmcTacticianSources $r.everyAfter) -cne (Get-KmcTacticianSources $r.everyBefore)) { throw 'The refused cast changed a share somewhere.' }
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $r.everyAfter $a) (Get-CastSet))) { throw 'The earlier share did not stay.' }
        }
        Step 'share second action' { Assert-KmcTacticianPaid $t $t.second $b 'Standard' 1 }
        Step 'share second command' { Assert-KmcTacticianCommand $t $t.second $b 'Standard' $guid }
        Step 'share second refusal' { Assert-KmcTacticianRefusals $t.second.range $b }
        Step 'share second recipients' {
            if ((Get-SetB).Count -eq 0) { throw 'No unit is admitted to the second source.' }
            $actual = Get-KmcTacticianShareSet $t.second.everyAfter $b
            if (!(Test-KmcTacticianSameSet $actual (Get-SetB))) { throw ('Second recipients (' + ($actual -join ',') + ') differ from the derived set (' + ((Get-SetB) -join ',') + ').') }
            Assert-KmcTacticianDurations $t.second.everyAfter $b 15 18.5 $guid
        }
        Step 'share second keeps first' {
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $t.second.everyAfter $a) (Get-CastSet))) { throw "The second cast changed the first source's recipients." }
        }
        Step 'share second world' {
            # feats is one lookup per blueprint and cannot show a duplicate fact; duplicates are read from featFacts in 'share fact instances'.
            foreach ($unit in @($t.second.world)) {
                $fromA = @($unit.shares | Where-Object { [string]$_.caster -ceq $a }).Count
                $fromB = @($unit.shares | Where-Object { [string]$_.caster -ceq $b }).Count
                if ($fromA -gt 0 -and $fromB -gt 0 -and (Get-KmcTacticianCarriers $unit) -ne 1) { throw "$($unit.id) has two sources but not exactly one carrier." }
            }
        }
        Step 'share expiries' {
            if ($t.expiries -isnot [array] -or $t.expiries.Count -lt 2) { throw 'Fewer than two expiry states were observed.' }
            $previous = $null
            foreach ($e in $t.expiries) {
                if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -le $previous)) { throw 'Expiries are not strictly ordered by game time.' }
                $previous = [double]$e.gameSeconds
            }
            $firstGone = @($t.expiries | Where-Object { (Get-KmcTacticianShareSet $_.world $a).Count -eq 0 } | Select-Object -First 1)
            if ($firstGone.Count -ne 1) { throw "The first source's share never expired." }
            $world = $firstGone[0].world
            # Review R4: every second-source recipient must be present (exactly once) at the first expiry; none is skipped.
            foreach ($id in (Get-SetB)) {
                $unit = Get-KmcTacticianUnit $world $id
                if (@($unit.shares | Where-Object { [string]$_.caster -ceq $b }).Count -eq 0) { throw "The second source's share on $id ended with the first." }
                if (Test-KmcTacticianHasFeat (Get-KmcTacticianUnit $t.beforeShare $id) $guid) { continue }
                if (!(Test-KmcTacticianHasFeat $unit $guid) -or (Get-KmcTacticianCarriers $unit) -ne 1) { throw "The carried fact on $id was lost at the first expiry." }
            }
        }
        # Review R4: the named untrained recipient (the foundation owner) admitted by both casters and holding both shares with one
        # carried fact, the same instance from the first cast on.
        $recipient = [string]$f.rider
        Step 'share shared recipient' {
            if ([string]::IsNullOrEmpty($recipient) -or [string]::IsNullOrEmpty($guid)) { throw 'The recipient or feat is unreadable.' }
            if ([string]$t.olderCheckpoint.id -cne $recipient -or @($t.olderCheckpoint.picks).Count -ne 0 -or (Test-KmcTacticianHasFeat $t.olderCheckpoint $guid)) { throw 'The named recipient is not the untrained foundation owner.' }
            $prior = Get-KmcTacticianUnit $t.beforeShare $recipient
            if ((Test-KmcTacticianHasFeat $prior $guid) -or @($prior.shares).Count -ne 0) { throw 'The named recipient held the feat or a share before the first cast.' }
            if ((Get-CastSet) -cnotcontains $recipient -or (Get-SetB) -cnotcontains $recipient) { throw 'The named recipient is not admitted by both casters.' }
            $cast = Get-KmcTacticianUnit $t.cast.world $recipient
            $fromA = @($cast.shares | Where-Object { [string]$_.caster -ceq $a })
            if (@($cast.shares).Count -ne 1 -or $fromA.Count -ne 1 -or $fromA[0].carries -isnot [bool] -or !$fromA[0].carries -or [string]$fromA[0].feat -cne $guid) { throw 'After the first cast the recipient does not carry the feat from the first caster alone.' }
            $hash = Get-KmcTacticianFactHash $cast $guid
            if ([string]$fromA[0].carried -cne $hash) { throw 'The first share does not carry the fact the recipient holds.' }
            foreach ($snapshot in @($t.second.world, $t.second.everyAfter)) {
                $unit = Get-KmcTacticianUnit $snapshot $recipient
                if (@($unit.shares | Where-Object { [string]$_.caster -ceq $a }).Count -ne 1 -or @($unit.shares | Where-Object { [string]$_.caster -ceq $b }).Count -ne 1 -or @($unit.shares).Count -ne 2) { throw 'After the second cast the recipient does not hold exactly one share from each caster.' }
                $carriers = @($unit.shares | Where-Object { $_.carries -is [bool] -and $_.carries })
                if ($carriers.Count -ne 1 -or [string]$carriers[0].carried -cne $hash) { throw 'After the second cast the recipient does not have exactly one carrier of the first fact.' }
            }
            if ((Get-KmcTacticianFactHash (Get-KmcTacticianUnit $t.second.world $recipient) $guid) -cne $hash) { throw 'The second cast replaced the recipient fact.' }
        }
        # Review R4: the recipient through each expiry. Exactly two expiry records (one per source; a missing one is absent, an extra
        # one a duplicate), the recipient exactly once in each; at the first the surviving fact is the same instance, carried by the
        # second share alone; at the second the share and the fact are gone (final removal).
        Step 'share recipient expiries' {
            if ([string]::IsNullOrEmpty($recipient) -or [string]::IsNullOrEmpty($guid)) { throw 'The recipient or feat is unreadable.' }
            $records = @($t.expiries)
            if ($records.Count -lt 2) { throw "Only $($records.Count) expiry record(s): an expiry is absent." }
            if ($records.Count -gt 2) { throw "$($records.Count) expiry records: a duplicate or extra record." }
            $hash = Get-KmcTacticianFactHash (Get-KmcTacticianUnit $t.cast.world $recipient) $guid
            $first = Get-KmcTacticianUnit $records[0].world $recipient
            if (@($records[0].world | Where-Object { @($_.shares | Where-Object { [string]$_.caster -ceq $a }).Count -gt 0 }).Count -ne 0) { throw "The first expiry record still holds the first source's share." }
            $fromB = @($first.shares | Where-Object { [string]$_.caster -ceq $b })
            if (@($first.shares).Count -ne 1 -or $fromB.Count -ne 1 -or $fromB[0].carries -isnot [bool] -or !$fromB[0].carries) { throw 'At the first expiry the second share does not carry the recipient fact alone.' }
            if ((Get-KmcTacticianFactHash $first $guid) -cne $hash -or [string]$fromB[0].carried -cne $hash) { throw 'At the first expiry the surviving fact is not the instance the first cast created.' }
            $last = Get-KmcTacticianUnit $records[1].world $recipient
            if (@($last.shares).Count -ne 0 -or (Test-KmcTacticianHasFeat $last $guid)) { throw 'At the second expiry the recipient still holds a share or the fact.' }
            if (@($records[1].world | Where-Object { @($_.shares).Count -gt 0 }).Count -ne 0) { throw 'The second expiry record still holds a share.' }
            $final = Get-KmcTacticianUnit $t.final $recipient
            if (@($final.shares).Count -ne 0 -or (Test-KmcTacticianHasFeat $final $guid)) { throw 'The final snapshot recipient still holds a share or the fact.' }
        }
        # Review R4: each expiry record against the native clock (see KmcTacticianTickSeconds): the recorded game time minus (the
        # cast's record time plus the recipient's recorded remaining time) lies in [0, one tick].
        Step 'share expiry timing' {
            $records = @($t.expiries)
            if ($records.Count -ne 2) { throw 'Not exactly two expiry records to time.' }
            if (!(Test-KmcTacticianNumber $t.cast.gameSecondsAfter) -or !(Test-KmcTacticianNumber $t.second.gameSecondsAfter)) { throw 'A cast has no recorded game time.' }
            $endA = [double]$t.cast.gameSecondsAfter + (Get-KmcTacticianRemaining $t.cast.everyAfter $recipient $a)
            $endB = [double]$t.second.gameSecondsAfter + (Get-KmcTacticianRemaining $t.second.everyAfter $recipient $b)
            Assert-KmcTacticianLag $records[0].gameSeconds $endA 'The first expiry'
            Assert-KmcTacticianLag $records[1].gameSeconds $endB 'The second expiry'
        }
        # Record version 2: each expiry's previous unchanged sample lies before its recorded end (previous < end <= observed).
        Step 'share expiry bracket' {
            $records = @($t.expiries)
            if ($records.Count -ne 2) { throw 'Not exactly two expiry records to bracket.' }
            Assert-KmcTacticianBracket $t $records[0] ([double]$t.cast.gameSecondsAfter + (Get-KmcTacticianRemaining $t.cast.everyAfter $recipient $a)) 'The first expiry'
            Assert-KmcTacticianBracket $t $records[1] ([double]$t.second.gameSecondsAfter + (Get-KmcTacticianRemaining $t.second.everyAfter $recipient $b)) 'The second expiry'
        }
        # Record version 2: actual fact instances in every snapshot. The hires hold their own pick as one instance; any other unit
        # holds the feat exactly as often as it has a carrying share (never two facts from two sources).
        Step 'share fact instances' {
            if ([string]::IsNullOrEmpty($guid)) { throw 'The feat is unreadable.' }
            $named = @(@{ n = 'beforeShare'; w = $t.beforeShare }, @{ n = 'cast'; w = $t.cast.world }, @{ n = 'afterMovement'; w = $t.afterMovement },
                @{ n = 'pause'; w = $t.pause.after }, @{ n = 'refused'; w = $t.refused.world }, @{ n = 'second'; w = $t.second.world }, @{ n = 'final'; w = $t.final })
            $i = 0; foreach ($e in @($t.expiries)) { $named += @{ n = "expiry $i"; w = $e.world }; $i++ }
            foreach ($s in $named) { Assert-KmcTacticianInstances $t $s.w $guid @($a,$b) $s.n }
        }
        Step 'share final' {
            if ($t.everyFinal -isnot [array] -or $t.everyFinal.Count -ne 0) { throw 'A share remains somewhere in the area.' }
            foreach ($unit in @($t.final)) {
                if ($unit.shares -isnot [array] -or $unit.shares.Count -ne 0) { throw "$($unit.id) still holds a share." }
                $prior = Get-KmcTacticianUnit $t.beforeShare ([string]$unit.id)
                if (!(Test-KmcTacticianHasFeat $prior $guid) -and (Test-KmcTacticianHasFeat $unit $guid)) { throw "$($unit.id) kept the temporary feat." }
            }
            if (@($t.final).Count -ne @($t.beforeShare).Count) { throw 'Final snapshot lost a unit.' }
            foreach ($id in @($a,$b)) {
                if ((Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $t.final $id) $guid) -cne (Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $t.beforeShare $id) $guid)) { throw "Hire $id lost or replaced its own feat." }
            }
        }
    }

    if ($swift) {
        $records = $t.hire0
        Step 'swift records' {
            if ($records -isnot [array] -or $records.Count -ne 20) { throw 'The hire does not have twenty level records.' }
        }
        $ok = $records -is [array] -and $records.Count -eq 20
        if ($ok) {
            for ($i = 0; $i -lt 20; $i++) {
                $r = $records[$i]; $L = $i + 1; $prev = if ($i -gt 0) { $records[$i - 1] } else { $null }
                Step "swift level $L" {
                    if ((Get-KmcTacticianInt $r.character 'character level') -ne $L -or (Get-KmcTacticianInt $r.cavalier 'Cavalier level') -ne $L) { throw 'Level record out of order.' }
                    if ((Get-KmcTacticianInt $r.poolMax 'pool maximum') -ne 1 + [Math]::Floor($L / 5)) { throw "Pool maximum $($r.poolMax)." }
                    foreach ($flag in @(@('tactician',$true),@('greater',($L -ge 9)),@('master',($L -ge 17)))) {
                        if ($r.($flag[0]) -isnot [bool] -or $r.($flag[0]) -ne $flag[1]) { throw "$($flag[0]) is not $($flag[1])." }
                    }
                    $expected = if ($L -lt 9) { 1 } elseif ($L -lt 17) { 2 } else { 3 }
                    if ($r.picks -isnot [array] -or $r.picks.Count -ne $expected -or @($r.picks | Where-Object { [string]$_ -cnotmatch '^\d+:[0-9a-f]{32}$' }).Count -ne 0 -or
                        @($r.picks | ForEach-Object { ([string]$_).Split(':')[1] } | Select-Object -Unique).Count -ne $expected) { throw "Expected $expected distinct picks." }
                    if ($null -ne $prev -and @($prev.picks | Where-Object { [string]$_ -cnotin @($r.picks) }).Count -ne 0) { throw 'An earlier pick was lost.' }
                    $standard = @($r.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -eq 1
                    $swiftForm = @($r.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianSwiftParent):shown" }).Count -eq 1
                    if ($standard -ne ($L -lt 9) -or $swiftForm -ne ($L -ge 9)) { throw 'The shown form is wrong.' }
                    $castable = @((Get-KmcTacticianVariants $r) | Where-Object { [string]$_ -clike '*:castable' }).Count
                    if ((Get-KmcTacticianInt $r.pool 'pool') -gt 0) { if ($castable -ne $expected) { throw "Castable variants $castable." } }
                    elseif ($castable -ne 0) { throw 'A variant is castable with an empty pool.' }
                }
            }
            foreach ($edge in @(@(4,5),@(9,10),@(14,15),@(19,20))) {
                $from = $records[$edge[0] - 1]; $to = $records[$edge[1] - 1]
                Step "swift pool $($edge[0])->$($edge[1])" {
                    if ((Get-KmcTacticianInt $to.poolMax 'to') -ne (Get-KmcTacticianInt $from.poolMax 'from') + 1) { throw 'The pool did not grow by one.' }
                }
            }
            Step 'swift form 8->9' {
                $from = $records[7]; $to = $records[8]
                if (@($from.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -ne 1 -or
                    @($to.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianSwiftParent):shown" }).Count -ne 1 -or
                    @($to.visible | Where-Object { [string]$_ -ceq "$($script:KmcTacticianStandardParent):shown" }).Count -ne 0) { throw 'The standard form did not give way to the swift form.' }
            }
        }
        $a = $null; $guid = $null; $swiftSet = $null
        try { $a = [string]$records[19].id } catch { }
        try { $guid = ([string]@($records[19].picks | Where-Object { ([string]$_).StartsWith('17:', [StringComparison]::Ordinal) })[0]).Split(':')[1] } catch { }
        try { $swiftSet = Get-KmcTacticianDerived $t.range } catch { }
        function Get-SwiftSet { if ($null -eq $swiftSet -or [string]::IsNullOrEmpty($a) -or [string]::IsNullOrEmpty($guid)) { throw 'The range, hire or level-17 pick is unreadable.' }; return ,$swiftSet }
        # The pool before the rest is recorded in the check's own name.
        $poolBefore = '?'
        try { $poolBefore = [string](Get-KmcTacticianInt $t.rest.poolBefore 'rest pool before') } catch { }
        Step "swift rest (pool before $poolBefore)" {
            if ((Get-KmcTacticianInt $t.rest.poolBefore 'rest pool before') -lt 0 -or (Get-KmcTacticianInt $t.rest.poolAfter 'rest pool after') -ne 5) { throw 'The native rest did not fill the five uses.' }
        }
        Step 'swift cast' { Assert-KmcTacticianPaid $t $t.cast $a 'Swift' 5 }
        Step 'swift cast command' { Assert-KmcTacticianCommand $t $t.cast $a 'Swift' $guid }
        # Review R4: one continuous actor and pool across the twenty level records, the rest and the cast. Levelling raises the
        # maximum without filling or spending the pool; the rest fills exactly the level-20 maximum; the cast starts from it.
        Step 'swift continuity' {
            if ($records -isnot [array] -or $records.Count -ne 20 -or [string]::IsNullOrEmpty($a)) { throw 'The level records are unreadable.' }
            if (@($records | ForEach-Object { [string]$_.id } | Select-Object -Unique).Count -ne 1) { throw 'The level records are not one actor.' }
            $pool = Get-KmcTacticianInt $records[0].pool 'level 1 pool'
            if ($pool -ne 1 -or (Get-KmcTacticianInt $records[0].poolMax 'level 1 maximum') -ne 1) { throw 'Level 1 does not start with its one use.' }
            for ($i = 1; $i -lt 20; $i++) {
                if ((Get-KmcTacticianInt $records[$i].pool 'level pool') -ne $pool) { throw "The pool changed during levelling at level $($i + 1)." }
                $kept = @($records[$i - 1].feats | Where-Object { [string]$_ -cnotin @($records[$i].feats) })
                if ($kept.Count -ne 0) { throw "Level $($i + 1) does not keep the earlier fact instances." }
            }
            $top = $records[19]; $max = Get-KmcTacticianInt $top.poolMax 'level 20 maximum'
            if ((Get-KmcTacticianInt $t.rest.poolBefore 'rest pool before') -ne $pool) { throw 'The rest did not start from the levelled pool.' }
            $rested = Get-KmcTacticianInt $t.rest.poolAfter 'rest pool after'
            if ($rested -ne $max) { throw 'The rest did not fill exactly the level-20 maximum.' }
            $feats = (@($top.feats) -join '|')
            foreach ($u in @($t.cast.before, (Get-KmcTacticianUnit $t.beforeShare $a))) {
                if ([string]$u.id -cne $a -or (Get-KmcTacticianInt $u.pool 'pool before the cast') -ne $rested -or (Get-KmcTacticianInt $u.poolMax 'maximum before the cast') -ne $max -or
                    (@($u.feats) -join '|') -cne $feats) { throw 'The caster before the cast is not the rested level-20 actor.' }
            }
            $spent = Get-KmcTacticianInt $t.cast.after.pool 'pool after the cast'
            $later = @($t.cast.world, $t.final) + @(@($t.expiries) | ForEach-Object { ,$_.world })
            foreach ($w in $later) {
                $u = Get-KmcTacticianUnit $w $a
                if ((Get-KmcTacticianInt $u.pool 'pool after the cast') -ne $spent -or (@($u.feats) -join '|') -cne $feats) { throw 'The caster pool or facts changed after the cast.' }
            }
        }
        # Record version 2: the rest names the levelled actor and its maximum.
        Step 'swift rest actor' {
            $id = [string](Get-KmcTacticianRecorded $t $t.rest 'id' 'The rested actor')
            $max = Get-KmcTacticianRecorded $t $t.rest 'poolMax' "The rested actor's maximum"
            if ([string]::IsNullOrEmpty($a) -or $id -cne $a) { throw 'The rest was applied to another actor than the levelled hire.' }
            if ((Get-KmcTacticianInt $max 'rest maximum') -ne (Get-KmcTacticianInt $records[19].poolMax 'level 20 maximum')) { throw 'The rested maximum is not the level-20 maximum.' }
        }
        # Review R4: every visible variant at every level is the shown form's variant of a distinct feat key, one per pick; a key is
        # added exactly at 9 and 17 and never lost (the 8->9 change keeps the level-1 key in the swift form).
        Step 'swift variant form' {
            if ($records -isnot [array] -or $records.Count -ne 20) { throw 'The level records are unreadable.' }
            $prev = $null
            for ($i = 0; $i -lt 20; $i++) {
                $L = $i + 1
                $keys = Get-KmcTacticianVariantKeys $records[$i] $(if ($L -lt 9) { 'Standard' } else { 'Swift' })
                if ($keys.Count -ne @($records[$i].picks).Count) { throw "Level $L shows $($keys.Count) variants for $(@($records[$i].picks).Count) picks." }
                if ($null -ne $prev) {
                    if (@($prev | Where-Object { $_ -cnotin $keys }).Count -ne 0) { throw "Level $L lost a variant." }
                    $added = @($keys | Where-Object { $_ -cnotin $prev }).Count
                    if ($added -ne $(if ($L -in @(9,17)) { 1 } else { 0 })) { throw "Level $L added $added variants." }
                }
                $prev = $keys
            }
        }
        # Review R4: the third pick. The variant key added at 17 is the key of the share buff the swift cast delivered, and that
        # share names the level-17 pick.
        Step 'swift third pick binding' {
            if ($records -isnot [array] -or $records.Count -ne 20 -or [string]::IsNullOrEmpty($guid)) { throw 'The level records or the level-17 pick are unreadable.' }
            $k17 = @((Get-KmcTacticianVariantKeys $records[16] 'Swift') | Where-Object { $_ -cnotin (Get-KmcTacticianVariantKeys $records[15] 'Swift') })
            if ($k17.Count -ne 1) { throw 'Level 17 did not add exactly one variant.' }
            $shared = Get-KmcTacticianShareBuffKey $t.cast.everyAfter $a $guid
            if ($shared -cne $k17[0]) { throw "The variant added at 17 is $($k17[0]) but the swift cast delivered the $shared share." }
        }
        # Review R4: against the pinned native feats (readable from earlier receipts too): each pick is a native teamwork feat, and
        # the one variant key added at its level (1, 9, 17) is that feat's key; the delivered share buff is the level-17 feat's key.
        Step 'swift native feats' {
            if ($records -isnot [array] -or $records.Count -ne 20 -or [string]::IsNullOrEmpty($guid)) { throw 'The level records or the level-17 pick are unreadable.' }
            foreach ($pick in @($records[19].picks)) {
                $level = [int]([string]$pick).Split(':')[0]; $key = Get-KmcTacticianNativeKey (([string]$pick).Split(':')[1])
                $form = if ($level -lt 9) { 'Standard' } else { 'Swift' }
                $now = Get-KmcTacticianVariantKeys $records[$level - 1] $form
                $before = if ($level -gt 1) { Get-KmcTacticianVariantKeys $records[$level - 2] $(if ($level - 1 -lt 9) { 'Standard' } else { 'Swift' }) } else { [string[]]@() }
                $added = @($now | Where-Object { $_ -cnotin $before })
                if ($added.Count -ne 1 -or $added[0] -cne $key) { throw "The variant added at level $level is not the native $key feat's." }
            }
            if ((Get-KmcTacticianShareBuffKey $t.cast.everyAfter $a $guid) -cne (Get-KmcTacticianNativeKey $guid)) { throw 'The delivered share buff is not the native level-17 feat key.' }
        }
        # Record version 2: each visible variant names an earned pick in the shown form, each key keeps its feat across levels, and
        # each pick's variant appears exactly at its level (1, 9 and 17, the third included).
        Step 'swift variant feats' {
            if ($records -isnot [array] -or $records.Count -ne 20) { throw 'The level records are unreadable.' }
            $keyFeat = @{}
            for ($i = 0; $i -lt 20; $i++) {
                $L = $i + 1
                $form = if ($L -lt 9) { 'Standard' } else { 'Swift' }
                $entries = Assert-KmcTacticianVariantFeats $t $records[$i] $form $(if ($L -lt 9) { $script:KmcTacticianStandardParent } else { $script:KmcTacticianSwiftParent })
                foreach ($e in $entries) {
                    $key = $script:KmcTacticianVariantKey[[string]$e.variant]
                    if ($keyFeat.ContainsKey($key) -and $keyFeat[$key] -cne [string]$e.feat) { throw "The $key variant changed its feat at level $L." }
                    $keyFeat[$key] = [string]$e.feat
                }
            }
            foreach ($pick in @($records[19].picks)) {
                $level = [int]([string]$pick).Split(':')[0]; $feat = ([string]$pick).Split(':')[1]
                $at = @($records[$level - 1].variantFeats | Where-Object { [string]$_.feat -ceq $feat }).Count
                $before = if ($level -gt 1) { @($records[$level - 2].variantFeats | Where-Object { [string]$_.feat -ceq $feat }).Count } else { 0 }
                if ($at -ne 1 -or $before -ne 0) { throw "The variant of the level-$level pick did not appear at level $level." }
            }
        }
        Step 'swift product refusal' { Assert-KmcTacticianRefusals $t.range $a }
        Step 'swift recipients' {
            if ((Get-SwiftSet).Count -eq 0) { throw 'No unit is admitted.' }
            $actual = Get-KmcTacticianShareSet $t.cast.everyAfter $a
            if (!(Test-KmcTacticianSameSet $actual (Get-SwiftSet))) { throw ('Recipients in the area (' + ($actual -join ',') + ') differ from the derived set (' + ((Get-SwiftSet) -join ',') + ').') }
            Assert-KmcTacticianDurations $t.cast.everyAfter $a 75 78.5 $guid
        }
        $recipient = [string]$f.rider
        Step 'swift recipient' {
            $null = Get-SwiftSet
            $u = $t.cast.recipient
            if ([string]::IsNullOrEmpty($recipient) -or $u.id -cne $recipient) { throw 'The recipient is not the foundation owner.' }
            # Review R4: named, untrained and admitted, holding one carried fact of the level-17 pick.
            if ([string]$t.olderCheckpoint.id -cne $recipient -or @($t.olderCheckpoint.picks).Count -ne 0 -or (Test-KmcTacticianHasFeat $t.olderCheckpoint $guid)) { throw 'The named recipient is not the untrained foundation owner.' }
            $prior = Get-KmcTacticianUnit $t.beforeShare $recipient
            if ((Test-KmcTacticianHasFeat $prior $guid) -or @($prior.shares).Count -ne 0) { throw 'The named recipient held the feat or a share before the cast.' }
            if ((Get-SwiftSet) -cnotcontains $recipient) { throw 'The named recipient is not admitted.' }
            $shares = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
            if ($shares.Count -ne 1 -or [string]$shares[0].feat -cne $guid -or !(Test-KmcTacticianNumber $shares[0].remaining) -or
                [double]$shares[0].remaining -lt 75 -or [double]$shares[0].remaining -gt 78.5 -or !(Test-KmcTacticianHasFeat $u $guid)) { throw 'The recipient does not hold thirteen rounds of the feat.' }
            if ($shares[0].carries -isnot [bool] -or !$shares[0].carries -or [string]$shares[0].carried -cne (Get-KmcTacticianFactHash $u $guid)) { throw 'The share does not carry the fact the recipient holds.' }
            if ((Get-KmcTacticianFactHash (Get-KmcTacticianUnit $t.cast.world $recipient) $guid) -cne (Get-KmcTacticianFactHash $u $guid)) { throw 'The world snapshot and the recipient record differ.' }
        }
        # Review R4: the swift expiry must have evidence. Exactly one expiry record (none is absent, two a duplicate), the recipient
        # exactly once in it without a share or the fact, and no share from the caster anywhere in the observed world.
        Step 'swift expiry' {
            $records = @($t.expiries)
            if ($records.Count -eq 0) { throw 'No expiry record: the swift expiry is absent.' }
            if ($records.Count -gt 1) { throw "$($records.Count) expiry records: a duplicate or extra record." }
            $u = Get-KmcTacticianUnit $records[0].world $recipient
            if (@($u.shares).Count -ne 0 -or [string]::IsNullOrEmpty($guid) -or (Test-KmcTacticianHasFeat $u $guid)) { throw 'At the expiry the recipient still holds a share or the fact.' }
            if (@($records[0].world | Where-Object { @($_.shares).Count -gt 0 }).Count -ne 0) { throw 'The expiry record still holds a share.' }
        }
        Step 'swift expiry timing' {
            $records = @($t.expiries)
            if ($records.Count -ne 1) { throw 'Not exactly one expiry record to time.' }
            if (!(Test-KmcTacticianNumber $t.cast.gameSecondsAfter)) { throw 'The cast has no recorded game time.' }
            $end = [double]$t.cast.gameSecondsAfter + (Get-KmcTacticianRemaining $t.cast.everyAfter $recipient $a)
            Assert-KmcTacticianLag $records[0].gameSeconds $end 'The swift expiry'
        }
        Step 'swift expiry bracket' {
            $records = @($t.expiries)
            if ($records.Count -ne 1) { throw 'Not exactly one expiry record to bracket.' }
            Assert-KmcTacticianBracket $t $records[0] ([double]$t.cast.gameSecondsAfter + (Get-KmcTacticianRemaining $t.cast.everyAfter $recipient $a)) 'The swift expiry'
        }
        # Record version 2: every variant's and share buff's product key names the native feat the derived teamwork map gives it.
        Step 'swift feat keys' {
            $map = Get-KmcTacticianTeamwork $t
            for ($i = 0; $i -lt 20; $i++) {
                foreach ($e in @((Get-KmcTacticianRecorded $t $records[$i] 'variantFeats' "Variant feats at level $($i + 1)"))) {
                    Assert-KmcTacticianKeyFeat $map $script:KmcTacticianVariantKey[[string]$e.variant] ([string]$e.feat) "Variant $($e.variant) at level $($i + 1)"
                }
            }
            $variant = [string](Get-KmcTacticianRecorded $t $t.cast 'variant' 'The cast variant')
            if (!$script:KmcTacticianVariantKey.ContainsKey($variant)) { throw "Cast variant $variant is not a Tactician variant." }
            Assert-KmcTacticianKeyFeat $map $script:KmcTacticianVariantKey[$variant] ([string](Get-KmcTacticianRecorded $t $t.cast 'variantFeat' "The cast variant's feat")) "Cast variant $variant"
            foreach ($s in @(@($t.cast.everyAfter) | ForEach-Object { @($_.shares) })) {
                if (!$script:KmcTacticianBuffKey.ContainsKey([string]$s.buff)) { throw "Share buff $($s.buff) is not a Tactician buff." }
                Assert-KmcTacticianKeyFeat $map $script:KmcTacticianBuffKey[[string]$s.buff] ([string]$s.feat) "Share buff $($s.buff)"
            }
        }
        # Record version 2: actual fact instances. The caster holds each of its three picks as one instance; any other unit holds
        # the shared feat exactly as often as it has a carrying share.
        Step 'swift fact instances' {
            if ([string]::IsNullOrEmpty($guid) -or [string]::IsNullOrEmpty($a)) { throw 'The hire or level-17 pick is unreadable.' }
            $named = @(@{ n = 'beforeShare'; w = $t.beforeShare }, @{ n = 'cast'; w = $t.cast.world }, @{ n = 'recipient'; w = @($t.cast.recipient) }, @{ n = 'final'; w = $t.final })
            $i = 0; foreach ($e in @($t.expiries)) { $named += @{ n = "expiry $i"; w = $e.world }; $i++ }
            foreach ($s in $named) { Assert-KmcTacticianInstances $t $s.w $guid @($a) $s.n }
            foreach ($pick in @($records[19].picks)) {
                $feat = ([string]$pick).Split(':')[1]
                foreach ($s in $named) {
                    if (@($s.w | Where-Object { [string]$_.id -ceq $a }).Count -eq 0) { continue }
                    $own = Get-KmcTacticianInstances $t (Get-KmcTacticianUnit $s.w $a) $feat
                    if ($own.Count -ne 1) { throw "$($s.n): the caster holds its pick $feat as $($own.Count) instances." }
                }
            }
        }
        Step 'swift final' {
            $null = Get-SwiftSet
            if ($t.everyFinal -isnot [array] -or $t.everyFinal.Count -ne 0) { throw 'A share remains somewhere in the area.' }
            if (@($t.final).Count -eq 0) { throw 'No final snapshot.' }
            foreach ($unit in @($t.final)) { if ($unit.shares -isnot [array] -or $unit.shares.Count -ne 0) { throw "$($unit.id) still holds a share." } }
            if (!(Test-KmcTacticianHasFeat $t.olderCheckpoint $guid) -and (Test-KmcTacticianHasFeat (Get-KmcTacticianUnit $t.final $f.rider) $guid)) { throw 'The untrained recipient kept the feat.' }
            if ($null -eq $t.beforeShare -or @($t.beforeShare).Count -eq 0) { throw 'No pre-cast snapshot.' }
            $swiftIds = Get-SwiftSet
            foreach ($id in $swiftIds) {
                $pre = Get-KmcTacticianUnit $t.beforeShare $id
                $post = Get-KmcTacticianUnit $t.final $id
                if ($null -eq $pre -or $null -eq $post) { throw "Recipient $id is missing from the snapshots." }
                if (!(Test-KmcTacticianHasFeat $pre $guid) -and (Test-KmcTacticianHasFeat $post $guid)) { throw "Recipient $id kept the temporary feat." }
            }
            $previous = $null
            foreach ($e in @($t.expiries)) {
                if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -le $previous)) { throw 'Expiries are not strictly ordered by game time.' }
                $previous = [double]$e.gameSeconds
            }
        }
    }

    if (!$share -and !$swift) { $failures.Add('scenario: not a Tactician scenario') }
    if ($failures.Count -ne 0) { throw ('Tactician evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,($passed.ToArray()) }
}

# Cavalier Sprint 03A life reader (cavalier-tactician-life). Every expectation is derived here from recorded native facts, never
# from the product's own decisions. The native feat (2.1.7b dump, BlueprintFeature CoordinatedDefense
# 992fd59da1783de49b135ad89142c6d7: no prerequisite, one Kingmaker.Designers.Mechanics.Facts.CoordinatedDefense component,
# Radius 5, partner fact itself) adds to the holder's RuleCalculateCMD as target, for every unit GameHelper.GetTargetsAround
# returns around the target (not dead, not untargetable, within radius plus the unit's footprint, in line of sight) that holds
# the partner fact (or with the target's Solo Tactics), is not hostile to the target and is not the target: 4 when the
# initiator is larger than the target and than that unit, otherwise at least 2; 0 when there is none. The int radius binds the
# native float (metre) overload; the run is laid out so the 5-foot reading gives the same bonus, and both readings must agree.
# A dying unit's buffs without StayOnDeath are removed by the native BuffCollection.Tick.
$script:KmcTacticianLifeFeat = '992fd59da1783de49b135ad89142c6d7'
$script:KmcTacticianLifeComponent = 'Kingmaker.Designers.Mechanics.Facts.CoordinatedDefense'
# The product identities (Domain/CavalierBlueprintIds.cs) of each shared native feat's standard share variant and share buff, keyed by
# the native feat: the cast must come from the standard variant of the recorded feat.
$script:KmcTacticianLifeVariants = @{ '992fd59da1783de49b135ad89142c6d7' = @{ standard = '77bb483b8a035460eea2df1f55b65f3a'; swift = '86f47a7d1ff686f2802c2fefb48e8812'; buff = '49fa1aaa57e7c0b1364b8950c7e9d09e' } }
$script:KmcTacticianLifeRespecPath = "Sprint8Build.StartRespec: Player.RespecCompanion 0x06000DE7 and the native builder's commits (no RespecCompanion game action)"

# Game-time tolerance (seconds) from the recorded clock samples. Native granularity (decompiled 2.1.7b): TimeController.Tick adds
# DeltaTime = min(PlayerTimeScale * DebugTimeScale / 12, Time.deltaTime) to the game time once per frame, and UnitBuffsController calls
# BuffCollection.Tick every frame, removing a buff on the first tick whose game time reaches its end. A removal is therefore at most one
# frame step late and the driver observes it at most one frame step later. The tolerance is twice the largest per-frame cap
# (PlayerTimeScale * DebugTimeScale / 12) computed from the time scales sampled at the five clock points, plus 1 ms of rounding; it is
# not a measured frame length. A speed change between two samples would go unseen; a higher scale there could make a late removal
# look on time, a lower one could only fail a check (the samples bracket every timed observation).
# Every sample must be out of turn-based combat (whose buffs follow the turn start time) in the Default mode, with a step of at most 0.25 s.
function Get-KmcTacticianLifeTolerance($T) {
    if ($T.clocks -isnot [array] -or $T.clocks.Count -ne 5 -or (@($T.clocks | ForEach-Object { [string]$_.at }) -join ',') -cne 'cast,death,levelUp,expiries,final') { throw 'The five clock samples are not recorded in order.' }
    $step = 0.0
    $previous = $null
    foreach ($c in $T.clocks) {
        if ($c.turnBased -isnot [bool] -or $c.turnBased -or [string]$c.mode -cne 'Default' -or !(Test-KmcTacticianNumber $c.playerTimeScale) -or !(Test-KmcTacticianNumber $c.debugTimeScale) -or
            !(Test-KmcTacticianNumber $c.gameSeconds) -or ($null -ne $previous -and [double]$c.gameSeconds -lt $previous)) { throw "Clock sample $($c.at) is not a real-time Default-mode sample in order." }
        $previous = [double]$c.gameSeconds
        $s = [double]$c.playerTimeScale * [double]$c.debugTimeScale / 12.0
        if ($s -le 0 -or $s -gt 0.25) { throw "Clock sample $($c.at) has a native frame step of $s s." }
        $step = [Math]::Max($step, $s)
    }
    return 2.0 * $step + 0.001
}

# The remaining seconds of the one share from $Caster on unit $Id of a snapshot (a world or an every-unit list).
function Get-KmcTacticianLifeRemaining($Snapshot, [string]$Id, [string]$Caster) {
    $s = @(@((Get-KmcTacticianUnit $Snapshot $Id).shares) | Where-Object { [string]$_.caster -ceq $Caster })
    if ($s.Count -ne 1 -or !(Test-KmcTacticianNumber $s[0].remaining)) { throw "$Id does not hold exactly one timed share from $Caster." }
    return [double]$s[0].remaining
}

# The bonus the native component gives one measurement row under a radius reading (metres).
function Get-KmcTacticianLifeBonus($Row, [double]$Radius) {
    $initiator = Get-KmcTacticianInt $Row.initiatorSize 'initiator size'
    $target = Get-KmcTacticianInt $Row.targetSize 'target size'
    if ($Row.soloTactics -isnot [bool] -or $Row.near -isnot [array]) { throw 'Measurement inputs are incomplete.' }
    $bonus = 0
    foreach ($u in $Row.near) {
        foreach ($field in @('los','dead','untargetable','enemy','hasFact')) { if ($u.$field -isnot [bool]) { throw "Neighbour $($u.id) lacks $field." } }
        if (!(Test-KmcTacticianNumber $u.distance) -or !(Test-KmcTacticianNumber $u.corpulence)) { throw "Neighbour $($u.id) lacks its distance or footprint." }
        $size = Get-KmcTacticianInt $u.size 'neighbour size'
        if ([string]$u.id -ceq [string]$Row.target) { throw 'The target is listed as its own neighbour.' }
        if ($u.dead -or $u.untargetable -or $u.enemy -or !$u.los -or [double]$u.distance -gt $Radius + [double]$u.corpulence) { continue }
        if (!$u.hasFact -and !$Row.soloTactics) { continue }
        $bonus = if ($initiator -gt $target -and $initiator -gt $size) { 4 } else { [Math]::Max($bonus, 2) }
    }
    return $bonus
}

# One measurement: the rule ran, both radius readings agree, and the recorded Coordinated Defense source equals the derived bonus
# (one source from the target's one fact of the feat when it holds it, none otherwise). Returns the derived bonus.
function Assert-KmcTacticianLifeRow($Row) {
    $pair = "$($Row.initiator)->$($Row.target)"
    if ($Row.triggered -isnot [bool] -or !$Row.triggered -or $Row.flatFooted -isnot [bool] -or $Row.targetHasFeat -isnot [bool]) { throw "The rule $pair was not recorded as run." }
    $metres = Get-KmcTacticianLifeBonus $Row 5.0
    $feet = Get-KmcTacticianLifeBonus $Row 1.524
    if ($metres -ne $feet) { throw "Adjacency for $pair is ambiguous ($metres by the metre reading, $feet by the foot reading)." }
    if ($Row.sources -isnot [array]) { throw "Sources of $pair are not an array." }
    $sum = 0
    foreach ($s in $Row.sources) { $sum += Get-KmcTacticianInt $s.bonus 'source bonus' }
    if ((Get-KmcTacticianInt $Row.additional 'additional bonus') -ne $sum) { throw "The additional bonus of $pair is not the sum of its sources." }
    $null = Get-KmcTacticianInt $Row.result 'result'
    $cd = @($Row.sources | Where-Object { [string]$_.fact -ceq $script:KmcTacticianLifeFeat })
    $facts = @($Row.targetFeatFacts)
    if ($Row.targetHasFeat) {
        if ($cd.Count -ne 1 -or (Get-KmcTacticianInt $cd[0].bonus 'feat bonus') -ne $metres) { throw "$pair carries Coordinated Defense $(@($cd | ForEach-Object { $_.bonus }) -join ',') where the native rule gives $metres." }
        if ($facts.Count -ne 1 -or [long]$cd[0].identity -ne [long]$facts[0]) { throw "The bonus of $pair does not come from the target's one fact of the feat." }
    }
    elseif ($cd.Count -ne 0 -or $facts.Count -ne 0) { throw "$pair has a Coordinated Defense source or fact without the feat." }
    return $metres
}

function Get-KmcTacticianLifePhase($T, [string]$Name) {
    $match = @($T.phases | Where-Object { [string]$_.name -ceq $Name })
    if ($match.Count -ne 1) { throw "Phase $Name is not recorded exactly once." }
    $p = $match[0]
    if ($p.guard -isnot [array] -or $p.guard.Count -ne 0 -or $null -ne $p.PSObject.Properties['skipped']) { throw "Phase $Name was skipped by a lasting-effect handler: $(@($p.guard) -join ', ')." }
    if ($p.rows -isnot [array] -or $p.rows.Count -ne 4) { throw "Phase $Name lacks its four measurements." }
    return $p
}

function Get-KmcTacticianLifeRow($Phase, [string]$Initiator, [string]$Target) {
    $match = @($Phase.rows | Where-Object { [string]$_.initiator -ceq $Initiator -and [string]$_.target -ceq $Target })
    if ($match.Count -ne 1) { throw "Phase $($Phase.name) lacks $Initiator->$Target." }
    return $match[0]
}

function Test-KmcTacticianLifeOwns($Unit) { return @($Unit.picks | Where-Object { ([string]$_).EndsWith(':' + $script:KmcTacticianLifeFeat, [StringComparison]::Ordinal) }).Count -gt 0 }

# The Coordinated Defense fact instances of a recorded unit (record version 2: featFacts holds every teamwork instance as
# guid/hash/rank; R4's Get-KmcTacticianInstances keeps this feat's, each rank 1, as guid/hash).
function Get-KmcTacticianLifeFacts($Unit) {
    if ($null -eq $Unit -or $Unit.featFacts -isnot [array]) { throw "The fact instances of $($Unit.id) are not recorded." }
    return ,(Get-KmcTacticianInstances $null $Unit $script:KmcTacticianLifeFeat)
}

# No carried fact without its share and no duplicate: a unit with a permanent pick of the feat holds exactly that one fact and
# carries none; any other unit holds exactly as many facts as carrying shares, at most one, and that fact is the carried one.
function Assert-KmcTacticianLifeHolders($World, [string]$Label) {
    if ($World -isnot [array] -or $World.Count -eq 0) { throw "$Label is not a snapshot." }
    foreach ($u in $World) {
        if ($u.featFacts -isnot [array] -or $u.shares -isnot [array]) { throw "$Label lacks the facts of $($u.id)." }
        $carriers = @($u.shares | Where-Object { $_.carries -is [bool] -and $_.carries })
        $facts = Get-KmcTacticianLifeFacts $u
        if (Test-KmcTacticianLifeOwns $u) { if ($facts.Count -ne 1 -or $carriers.Count -ne 0) { throw "$Label shows the permanent owner $($u.id) with $($facts.Count) facts and $($carriers.Count) carriers." } }
        elseif ($carriers.Count -gt 1 -or $facts.Count -ne $carriers.Count) { throw "$Label shows $($u.id) with $($facts.Count) facts of the feat and $($carriers.Count) carrying shares." }
        elseif ($facts.Count -eq 1 -and $facts[0].Split('/')[1] -cne [string]$carriers[0].carried) { throw "$Label shows $($u.id) holding another fact than the carried one." }
    }
}

# One paid share cast by $Caster of the recorded feat in the given form: the native Success, finished, no fault or interruption, before
# and after records of the caster, exactly one use spent, the form's variant of the feat (derived from the recorded feat) and its share buff.
# Record version 2: runFault (null) and interruptedUnfinished (false) are always written, and the command's ability and executor
# (R4's Assert-KmcTacticianCommand) must be the variant and the caster.
function Assert-KmcTacticianLifeCast($T, $C, [string]$Caster, [string]$Feat, [bool]$Swift) {
    if ($null -eq $C.PSObject.Properties['runFault'] -or $null -ne $C.runFault) { throw "The cast's run fault is not recorded as none." }
    if ($C.interruptedUnfinished -isnot [bool] -or $C.interruptedUnfinished) { throw 'The cast was interrupted unfinished (or that is not recorded).' }
    $action = if ($Swift) { 'Swift' } else { 'Standard' }
    Assert-KmcTacticianCommand $T $C $Caster $action (Get-KmcTacticianFeatGuid $Feat)
    if ($C.available -isnot [bool] -or !$C.available -or [string]$C.commandAction -cne $action -or $C.acted -isnot [bool] -or !$C.acted -or $C.finished -isnot [bool] -or !$C.finished -or
        [string]$C.result -cne 'Success' -or [string]$C.before.id -cne $Caster -or [string]$C.after.id -cne $Caster) { throw "The paid $action cast by $Caster did not finish with the native Success." }
    $before = Get-KmcTacticianInt $C.before.pool 'pool before'
    $after = Get-KmcTacticianInt $C.after.pool 'pool after'
    if ($before -lt 1 -or $before - $after -ne 1) { throw "The cast spent $($before - $after) uses of $before, not exactly one." }
    $guid = Get-KmcTacticianFeatGuid $Feat
    $v = $script:KmcTacticianLifeVariants[$guid]
    if ($null -eq $v) { throw "No share variant is known for the recorded feat $guid." }
    $variant = if ($Swift) { $v.swift } else { $v.standard }
    if ([string]$C.variant -cne $variant -or [string]$C.variantFeat -cne $guid -or $C.variantSwift -isnot [bool] -or $C.variantSwift -ne $Swift -or [string]$C.variantAction -cne $action) { throw "The cast did not use the $action Coordinated Defense variant $variant." }
    $shares = @(@($C.everyAfter) | ForEach-Object { @($_.shares) } | Where-Object { [string]$_.caster -ceq $Caster })
    if ($shares.Count -eq 0 -or @($shares | Where-Object { [string]$_.buff -cne $v.buff -or [string]$_.feat -cne $guid }).Count -ne 0) { throw 'A share from the cast is not the Coordinated Defense share buff.' }
}

function Assert-KmcCavalierTacticianLifeEvidence($Request, $Cold, [switch]$PassThru) {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) {
        try { $null = & $Body; $passed.Add($Name) }
        catch { $failures.Add($Name + ': ' + $_.Exception.Message) }
    }
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    $t = $f.tactician
    $cd = $script:KmcTacticianLifeFeat
    $a = $null; $b = $null; $aHorse = $null; $pickB = $null
    try { $a = [string]$t.hires.a; $b = [string]$t.hires.b; $aHorse = [string]$t.hires.aHorse } catch { }
    try { $pickB = ([string]@($t.hire1)[-1].picks[0]).Split(':')[1] } catch { }
    function Get-Ids { if ([string]::IsNullOrEmpty($a) -or [string]::IsNullOrEmpty($b) -or [string]::IsNullOrEmpty($aHorse)) { throw 'The hire identities are unreadable.' } }

    Step 'identity' {
        if ($Request.scenario -cne 'cavalier-tactician-life' -or $Request.runId -cnotin @('cav03-tactician-life-01','cav03-tactician-life-02','cav08-tactician-life-01','cav08-tactician-life-02','cav08-tactician-life-03','cav08-tactician-life-04') -or $f.runId -cne $Request.runId -or
            $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
            $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
            $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Tactician life source, candidate or actor differs.' }
        $ids = @($f.rider,$f.horse,$f.control)
        if (@($ids | Select-Object -Unique).Count -ne 3 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Three distinct native identities required.' }
    }
    Step 'no combat' {
        foreach ($prop in @('foe','beforeCombat','afterCombat','beforeCommand','afterCommand','debits','events','command','markAfterRemoval','checkpoint')) {
            if ($null -ne $f.PSObject.Properties[$prop]) { throw "Tactician life run recorded Challenge combat evidence ($prop)." }
        }
        if (@($f.levels).Count -ne 0) { throw 'The foundation owner was levelled.' }
        if ((Get-KmcTacticianInt $f.initialChallenge.marks 'initial marks') -ne 0 -or (Get-KmcTacticianInt $f.stage 'stage') -ne 13) { throw 'Tactician life run did not finish through its own step without a mark.' }
    }
    Step 'control identity' {
        if ($f.controlBefore.feature -isnot [bool] -or $f.controlBefore.feature) { throw 'The control holds Challenge.' }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'Full ordinary control identity changed.' }
    }
    Step 'cleanup' {
        if ($f.cleanup.errors -isnot [array] -or $f.cleanup.errors.Count -ne 0 -or $f.cleanup.pauseRestored -isnot [bool] -or !$f.cleanup.pauseRestored) { throw 'Fixture cleanup faulted or left the pause changed.' }
    }
    Step 'restored' {
        if ($t.aiRestored -isnot [bool] -or !$t.aiRestored -or $t.autoLevelRestored -isnot [bool] -or !$t.autoLevelRestored -or $t.leaseRestores -isnot [array] -or
            $t.leaseRestores.Count -ne 3 -or @($t.leaseRestores | Where-Object { $_ -isnot [bool] -or !$_ }).Count -ne 0) { throw 'AI (all three leases) or auto-level was not restored.' }
    }
    Step 'withdrawn exact' { if ($t.withdrawnExact -isnot [bool] -or !$t.withdrawnExact) { throw 'The private publication was not withdrawn exactly.' } }
    Step 'older checkpoint' {
        $o = $t.olderCheckpoint
        if ($o.id -cne $f.rider -or (Get-KmcTacticianInt $o.cavalier 'older Cavalier level') -ne 1 -or $o.tactician -isnot [bool] -or $o.tactician -or
            $o.picks -isnot [array] -or $o.picks.Count -ne 0 -or (Test-KmcTacticianHasFeat $o $cd)) { throw 'The foundation owner is not an untrained pre-Sprint-03 Cavalier.' }
    }
    Step 'life feat' {
        $n = $t.native
        if (!([string]$t.feat).StartsWith($cd + '/', [StringComparison]::Ordinal) -or [string]$n.component -cne $script:KmcTacticianLifeComponent -or
            (Get-KmcTacticianInt $n.radius 'native radius') -ne 5 -or [string]$n.partnerFact -cne $cd -or $n.prerequisites -isnot [array] -or $n.prerequisites.Count -ne 0 -or
            $n.shareStaysOnDeath -isnot [bool]) { throw 'The shared feat is not the native Coordinated Defense (radius 5, its own partner fact, no prerequisite).' }
    }
    Step 'life record version' {
        # Record version 2 (review R4): the driver's record version and its derived teamwork map, which must tie the product key
        # CoordinatedDefense to the recorded native feat.
        if (!(Test-KmcTacticianV2 $t)) { throw 'The life record is not record version 2.' }
        Assert-KmcTacticianKeyFeat (Get-KmcTacticianTeamwork $t) 'CoordinatedDefense' (Get-KmcTacticianFeatGuid ([string]$t.feat)) 'The shared feat'
    }
    Step 'life hires' {
        $null = Get-Ids
        if ($t.hire0 -isnot [array] -or $t.hire0.Count -ne 1 -or $t.hire1 -isnot [array] -or $t.hire1.Count -ne 8) { throw 'A has one level record and B eight.' }
        $r = $t.hire0[0]
        if ($r.id -cne $a -or (Get-KmcTacticianInt $r.cavalier 'A level') -ne 1 -or $r.picks -isnot [array] -or $r.picks.Count -ne 1 -or [string]$r.picks[0] -cne "1:$cd" -or
            (Get-KmcTacticianInt $r.pool 'A pool') -ne 1 -or (Get-KmcTacticianInt $r.poolMax 'A pool maximum') -ne 1) { throw 'A is not an L1 Tactician with Coordinated Defense and one use.' }
        for ($i = 0; $i -lt 8; $i++) {
            $L = $t.hire1[$i]
            if ($L.id -cne $b -or (Get-KmcTacticianInt $L.character 'B level') -ne $i + 1 -or (Get-KmcTacticianInt $L.cavalier 'B Cavalier level') -ne $i + 1) { throw 'B level records are out of order.' }
        }
        $last = $t.hire1[7]
        if ($last.picks -isnot [array] -or $last.picks.Count -ne 1 -or [string]$last.picks[0] -cnotmatch '^1:[0-9a-f]{32}$' -or $pickB -ceq $cd -or (Test-KmcTacticianHasFeat $last $cd)) { throw 'B is not untrained in Coordinated Defense at 8.' }
        $ids = @($f.rider,$f.horse,$f.control,$a,$b,$aHorse,[string]$t.hires.bHorse)
        if (@($ids | Select-Object -Unique).Count -ne 7 -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count) { throw 'Hire identities are not distinct.' }
    }
    Step 'life layout' {
        if ($null -ne $t.layout.PSObject.Properties['fits'] -or $t.layout.distances -isnot [array] -or $t.layout.distances.Count -ne 6) { throw 'The layout did not fit.' }
        # The owner, B and A's Horse stand within A's range; the owner's Horse, B's Horse and the main character beyond 30 ft (9.144 m).
        for ($i = 0; $i -lt 6; $i++) {
            $d = $t.layout.distances[$i]
            if ($d -isnot [double] -and $d -isnot [decimal] -and $d -isnot [int] -and $d -isnot [long]) { throw "Layout point $i has no distance." }
            if ($(if ($i -lt 3) { $d -gt 10.1 } else { $d -le 9.144 })) { throw "Layout point $i stands at $d m." }
        }
    }
    Step 'life cast action' {
        $null = Get-Ids
        $c = $t.cast
        Assert-KmcTacticianLifeCast $t $c $a ([string]$t.feat) $false
        if ((Get-KmcTacticianInt $c.before.pool 'pool before') -ne 1) { throw 'The first cast did not spend the one use of an L1 Tactician.' }
    }
    Step 'life recipients' {
        $null = Get-Ids
        Assert-KmcTacticianRefusals $t.range $a
        $derived = Get-KmcTacticianDerived $t.range
        $actual = Get-KmcTacticianShareSet $t.cast.everyAfter $a
        if (!(Test-KmcTacticianSameSet $actual $derived)) { throw ('Recipients (' + ($actual -join ',') + ') differ from the derived set (' + ($derived -join ',') + ').') }
        foreach ($id in @($f.rider,$b,$aHorse)) { if ($derived -cnotcontains $id) { throw "$id is not a derived recipient." } }
        foreach ($id in @($f.horse,$f.control,[string]$t.hires.bHorse)) { if ($derived -ccontains $id) { throw "$id is a derived recipient." } }
        Assert-KmcTacticianDurations $t.cast.everyAfter $a 15 18.5 $cd
        if (@($t.cast.everyBefore | Where-Object { @($_.shares).Count -gt 0 }).Count -ne 0) { throw 'A share existed before the cast.' }
    }
    Step 'life adjacency' {
        $null = Get-Ids
        $p = Get-KmcTacticianLifePhase $t 'share'
        foreach ($row in @($p.rows | Where-Object { [string]$_.target -ceq [string]$f.rider })) {
            $n = @($row.near | Where-Object { [string]$_.id -ceq $a })
            if ($n.Count -ne 1 -or $n[0].hasFact -isnot [bool] -or !$n[0].hasFact -or $n[0].los -isnot [bool] -or !$n[0].los -or
                [double]$n[0].distance -gt 1.524 + [double]$n[0].corpulence) { throw 'A, the permanent holder, is not adjacent to the owner under the 5-foot reading.' }
        }
    }
    foreach ($phaseName in @('none','share','after')) {
        Step "life effect $phaseName" {
            $p = Get-KmcTacticianLifePhase $t $phaseName
            foreach ($initiator in @([string]$f.control,[string]$f.horse)) {
                foreach ($target in @([string]$f.rider,$a)) {
                    $row = Get-KmcTacticianLifeRow $p $initiator $target
                    $bonus = Assert-KmcTacticianLifeRow $row
                    if ($target -ceq [string]$f.rider) {
                        if ($phaseName -ceq 'share') { if (!$row.targetHasFeat -or $bonus -le 0) { throw "The shared feat gave the owner no bonus against $initiator." } }
                        elseif ($row.targetHasFeat) { throw "The owner holds the feat in phase $phaseName." }
                    }
                    elseif (!$row.targetHasFeat) { throw 'A lost its own feat.' }
                    elseif ($phaseName -ceq 'share' -and $bonus -le 0) { throw "The owner's shared fact gave A no partner bonus against $initiator." }
                }
            }
        }
    }
    Step 'life size branch' {
        $null = Get-Ids
        $p = Get-KmcTacticianLifePhase $t 'share'
        $large = Get-KmcTacticianLifeRow $p ([string]$f.horse) ([string]$f.rider)
        $partner = @($large.near | Where-Object { [string]$_.id -ceq $a })
        $cdLarge = @($large.sources | Where-Object { [string]$_.fact -ceq $cd })
        if ($partner.Count -ne 1 -or (Get-KmcTacticianInt $large.initiatorSize 'initiator size') -le (Get-KmcTacticianInt $large.targetSize 'target size') -or
            (Get-KmcTacticianInt $large.initiatorSize 'initiator size') -le (Get-KmcTacticianInt $partner[0].size 'partner size') -or
            $cdLarge.Count -ne 1 -or (Get-KmcTacticianInt $cdLarge[0].bonus 'Large bonus') -ne 4) { throw 'The Large Horse, larger than the owner and its partner A, did not meet the native +4 branch.' }
        $cdMain = @((Get-KmcTacticianLifeRow $p ([string]$f.control) ([string]$f.rider)).sources | Where-Object { [string]$_.fact -ceq $cd })
        if ($cdMain.Count -ne 1 -or (Get-KmcTacticianInt $cdMain[0].bonus 'main bonus') -ne 2) { throw 'The main character did not meet the native +2 branch.' }
    }
    Step 'life guard scope' {
        foreach ($phaseName in @('none','share','after')) {
            $p = @($t.phases | Where-Object { [string]$_.name -ceq $phaseName })
            if ($p.Count -ne 1 -or $p[0].equipped -isnot [array]) { throw "Phase $phaseName does not record the equipped items it scanned." }
            $ids = @($p[0].equipped | ForEach-Object { [string]$_.id } | Sort-Object)
            $want = @(@([string]$f.rider,$a,[string]$f.control,[string]$f.horse) | Sort-Object)
            if (($ids -join '|') -cne ($want -join '|') -or @($p[0].equipped | Where-Object { (Get-KmcTacticianInt $_.items 'equipped items') -lt 0 }).Count -ne 0) { throw "Phase $phaseName did not scan every slot of each measured unit." }
        }
    }
    Step 'life effect baseline' {
        $none = Get-KmcTacticianLifePhase $t 'none'
        foreach ($phaseName in @('none','share','after')) {
            # Out of combat the native RuleCheckTargetFlatFooted is always true (UnitCombatState.CanActInCombat is false outside combat).
            foreach ($row in (Get-KmcTacticianLifePhase $t $phaseName).rows) { if ($row.flatFooted -isnot [bool] -or !$row.flatFooted) { throw "$($row.initiator)->$($row.target) is not flat-footed out of combat in phase $phaseName." } }
        }
        foreach ($phaseName in @('share','after')) {
            $p = Get-KmcTacticianLifePhase $t $phaseName
            foreach ($row in $p.rows) {
                $base = Get-KmcTacticianLifeRow $none ([string]$row.initiator) ([string]$row.target)
                if (([long]$row.result - [long]$row.additional) -ne ([long]$base.result - [long]$base.additional)) { throw "The defence of $($row.initiator)->$($row.target) changed apart from its bonus sources in phase $phaseName." }
                $other = @($row.sources | Where-Object { [string]$_.fact -cne $cd } | ForEach-Object { "$($_.fact)=$($_.bonus)" }) -join '|'
                $baseOther = @($base.sources | Where-Object { [string]$_.fact -cne $cd } | ForEach-Object { "$($_.fact)=$($_.bonus)" }) -join '|'
                if ($other -cne $baseOther) { throw "Another bonus source changed on $($row.initiator)->$($row.target) in phase $phaseName." }
            }
        }
    }
    Step 'life death recipient' {
        $null = Get-Ids
        if ([string]$t.death.unit -cne $aHorse) { throw "The dying unit is not A's Horse." }
        $u = Get-KmcTacticianUnit $t.death.before $aHorse
        if ($u.dead -isnot [bool] -or $u.dead -or @($u.shares | Where-Object { [string]$_.caster -ceq $a }).Count -ne 1 -or (Get-KmcTacticianCarriers $u) -ne 1 -or (Get-KmcTacticianLifeFacts $u).Count -ne 1) { throw "A's Horse was not a living carrying recipient before its death." }
    }
    Step 'life death native' {
        $null = Get-Ids
        $u = Get-KmcTacticianUnit $t.death.after $aHorse
        # Final (UnitState.ForceKill): a Death's Door death is undone by the native revival in the same tick.
        if ([string]$t.death.path -cne 'UnitState.ForceKill (GameHelper.KillUnit)' -or $t.death.finallyDead -isnot [bool] -or !$t.death.finallyDead) { throw "A's Horse did not die finally." }
        if ($u.dead -isnot [bool] -or !$u.dead -or [string]$u.lifeState -cne 'Dead' -or (Get-KmcTacticianInt $t.death.deadAtFrame 'death frame') -lt 1) { throw "A's Horse did not die natively." }
    }
    Step 'life death buff rule' {
        $null = Get-Ids
        $stay = $t.native.shareStaysOnDeath
        if ($stay -isnot [bool]) { throw 'The share blueprint StayOnDeath flag is missing.' }
        $u = Get-KmcTacticianUnit $t.death.after $aHorse
        if (!$stay) { if (@($u.shares).Count -ne 0 -or (Get-KmcTacticianLifeFacts $u).Count -ne 0) { throw 'A share without StayOnDeath or its carried fact remained on the dead Horse.' } }
        elseif (@($u.shares).Count -ne 1 -or (Get-KmcTacticianCarriers $u) -ne 1 -or (Get-KmcTacticianLifeFacts $u).Count -ne 1) { throw 'A StayOnDeath share was not kept with its one carried fact.' }
    }
    Step 'life death before expiry' {
        $null = Get-Ids
        $tol = Get-KmcTacticianLifeTolerance $t
        $d = $t.death
        $left = Get-KmcTacticianLifeRemaining $d.before $aHorse $a
        if (!(Test-KmcTacticianNumber $d.gameSecondsBefore) -or !(Test-KmcTacticianNumber $d.gameSecondsGone) -or !(Test-KmcTacticianNumber $d.gameSecondsAfter) -or
            (Get-KmcTacticianInt $d.shareGoneFrame 'share gone frame') -lt 1 -or [double]$d.gameSecondsGone -lt [double]$d.gameSecondsBefore -or [double]$d.gameSecondsGone -gt [double]$d.gameSecondsAfter) { throw 'The game time at which the Horse lost its share is not recorded within the death.' }
        $elapsed = [double]$d.gameSecondsGone - [double]$d.gameSecondsBefore
        if ($elapsed + $tol -ge $left) { throw "The Horse lost its share after $elapsed s with $left s remaining: not distinguishable from expiry." }
    }
    Step 'life death no leak' {
        $null = Get-Ids
        $before = @((Get-KmcTacticianShareSet $t.death.everyBefore $a) | Where-Object { $_ -cne $aHorse -or $t.native.shareStaysOnDeath })
        $after = Get-KmcTacticianShareSet $t.death.everyAfter $a
        if (!(Test-KmcTacticianSameSet $after ([string[]]$before))) { throw 'The death changed the shares of other units.' }
        Assert-KmcTacticianLifeHolders $t.death.after 'After the death'
        if ((Get-KmcTacticianSources $t.death.everyAfter) -cne (Get-KmcTacticianSources @($t.death.everyBefore | Where-Object { [string]$_.id -cne $aHorse -or $t.native.shareStaysOnDeath }))) { throw 'A share appeared or vanished elsewhere at the death.' }
    }
    Step 'life death caster' {
        $null = Get-Ids
        $x = Get-KmcTacticianUnit $t.death.before $a; $y = Get-KmcTacticianUnit $t.death.after $a
        if ((Get-KmcTacticianFeatEntry $x $cd) -cne (Get-KmcTacticianFeatEntry $y $cd) -or (@($x.feats) -join '|') -cne (@($y.feats) -join '|') -or (@($x.picks) -join '|') -cne (@($y.picks) -join '|')) { throw "The caster's own feats changed at the death." }
    }
    Step 'life level-up before' {
        $null = Get-Ids
        $u = $t.levelUp.before
        $s = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
        if ($u.id -cne $b -or (Get-KmcTacticianInt $u.character 'B level') -ne 8 -or (Get-KmcTacticianInt $u.cavalier 'B Cavalier level') -ne 8 -or (@($u.picks) -join '|') -cne "1:$pickB" -or
            $s.Count -ne 1 -or $s[0].carries -isnot [bool] -or !$s[0].carries -or !(Test-KmcTacticianNumber $s[0].remaining) -or [double]$s[0].remaining -le 0 -or (Get-KmcTacticianLifeFacts $u).Count -ne 1) { throw "B was not an L8 untrained recipient carrying A's share." }
    }
    Step 'life level-up pick' {
        $null = Get-Ids
        if ($null -ne $t.levelUp.PSObject.Properties['fault']) { throw "The level-up faulted: $($t.levelUp.PSObject.Properties['fault'].Value)" }
        if ($t.levelUp.rows -isnot [array] -or $t.levelUp.rows.Count -ne 1 -or (Get-KmcTacticianInt $t.levelUp.rows[0].level 'row level') -ne 9 -or (Get-KmcTacticianInt $t.levelUp.rows[0].classLevel 'row class level') -ne 9) { throw 'B did not gain exactly level 9.' }
        $u = $t.levelUp.after
        if ((Get-KmcTacticianInt $u.character 'B level') -ne 9 -or (Get-KmcTacticianInt $u.cavalier 'B Cavalier level') -ne 9 -or $u.greater -isnot [bool] -or !$u.greater -or
            (@($u.picks | Sort-Object) -join '|') -cne (@("1:$pickB","9:$cd" | Sort-Object) -join '|')) { throw 'B did not take Coordinated Defense permanently at its level-9 Tactician selection.' }
    }
    Step 'life level-up fact' {
        $u = $t.levelUp.after
        $facts = Get-KmcTacticianLifeFacts $u
        if ($facts.Count -ne 1 -or $facts[0] -cne (Get-KmcTacticianFeatEntry $u $cd)) { throw 'The level-up duplicated or lost the fact of the feat.' }
    }
    Step 'life level-up share' {
        $null = Get-Ids
        $u = $t.levelUp.after
        $s = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
        if ($s.Count -ne 1 -or !(Test-KmcTacticianNumber $s[0].remaining) -or [double]$s[0].remaining -le 0 -or $s[0].carries -isnot [bool] -or $s[0].carries) { throw "A's share did not stay active and stop carrying once B owns the feat." }
        Assert-KmcTacticianLifeHolders $t.levelUp.world 'After the level-up'
    }
    Step 'life level-up time' {
        $null = Get-Ids
        $tol = Get-KmcTacticianLifeTolerance $t
        $l = $t.levelUp
        if (!(Test-KmcTacticianNumber $l.gameSecondsBefore) -or !(Test-KmcTacticianNumber $l.gameSecondsAfter)) { throw 'The level-up game times are not recorded.' }
        $elapsed = [double]$l.gameSecondsAfter - [double]$l.gameSecondsBefore
        $drop = (Get-KmcTacticianLifeRemaining @($l.before) $b $a) - (Get-KmcTacticianLifeRemaining @($l.after) $b $a)
        if ($elapsed -lt 0 -or [Math]::Abs($drop - $elapsed) -gt $tol) { throw "B's share lost $drop s over $elapsed s of game time during the level-up (tolerance $tol s)." }
    }
    Step 'life clock' { $null = Get-KmcTacticianLifeTolerance $t }
    Step 'life expiry time' {
        $null = Get-Ids
        $tol = Get-KmcTacticianLifeTolerance $t
        if ($t.expiries -isnot [array] -or $t.expiries.Count -ne 1) { throw "$(@($t.expiries).Count) expiry records where the one share end gives exactly one." }
        $ends = @(foreach ($id in @([string]$f.rider,$b)) { [double]$t.cast.gameSecondsAfter + (Get-KmcTacticianLifeRemaining $t.cast.everyAfter $id $a) })
        if (!(Test-KmcTacticianNumber $t.cast.gameSecondsAfter) -or [Math]::Abs($ends[0] - $ends[1]) -gt 0.001) { throw 'The recipients do not share one end time.' }
        $g = $t.expiries[0].gameSeconds
        if (!(Test-KmcTacticianNumber $g) -or [double]$g -lt $ends[0] - 0.001 -or [double]$g -gt $ends[0] + $tol) { throw "The share ended at $g s, not at the cast end $($ends[0]) s within $tol s." }
    }
    Step 'life expiry recipients' {
        $null = Get-Ids
        $world = @($t.expiries)[0].world
        foreach ($id in @([string]$f.rider,$b)) {
            if (@((Get-KmcTacticianUnit $t.levelUp.world $id).shares | Where-Object { [string]$_.caster -ceq $a }).Count -ne 1) { throw "$id did not hold A's share before the expiry." }
            if (@((Get-KmcTacticianUnit $world $id).shares | Where-Object { [string]$_.caster -ceq $a }).Count -ne 0) { throw "$id kept A's share at the expiry." }
        }
        if ((Get-KmcTacticianShareSet $world $a).Count -ne 0) { throw "A share from A remained at the expiry." }
    }
    # Retraining (charter C03A): B, holding A's fresh share, its own swift share on others and its permanent Coordinated Defense, retrained
    # into Fighter through the direct native respec. Expectations come from the recorded native inputs: the respec restores only buffs
    # without a parent context, copies a fact of the feat only when the native copy rule admits it, and the product's RevokeUnearned ends
    # every share whose caster no longer earns its feat.
    $rec = $null
    try { $rec = $t.respec } catch { }
    function Get-Respec {
        if ($null -eq $rec) { throw 'No retraining record.' }
        if ($rec.started -isnot [bool] -or !$rec.started -or $null -ne $rec.PSObject.Properties['fault']) { throw 'The retraining did not complete.' }
        return $rec
    }
    Step 'life respec start' {
        $null = Get-Ids
        if ($null -eq $rec) { throw 'No retraining record.' }
        $fault = $rec.PSObject.Properties['fault']
        if ($rec.started -isnot [bool] -or !$rec.started) { throw "The native respec could not start: $(if ($null -ne $fault) { $fault.Value } else { 'no reason recorded' })" }
        if ($null -ne $fault) { throw "The native respec started but faulted: $($fault.Value)" }
        if ($rec.admitted -isnot [bool] -or !$rec.admitted) { throw 'The respec ran without the fixture and hire admission guards.' }
        $limit = Get-KmcTacticianInt $rec.classLevelLimit 'class level limit'
        if ([string]$rec.path -cne $script:KmcTacticianLifeRespecPath -or [string]$rec.unit -cne $b -or $rec.respecAllowed -isnot [bool] -or $rec.nativeCanRespec -isnot [bool] -or
            $rec.nativeCanRespec -ne ((Get-KmcTacticianInt $rec.before.character 'respec level') -gt $limit)) { throw 'The respec path, unit or native CanRespec inputs are not the declared ones.' }
    }
    Step 'life respec shares before' {
        $null = Get-Ids
        $r = Get-Respec
        foreach ($pair in @(@($r.restA,$a),@($r.restB,$b))) {
            if ([string]$pair[0].id -cne $pair[1] -or (Get-KmcTacticianInt $pair[0].poolAfter 'rested pool') -lt 1 -or (Get-KmcTacticianInt $pair[0].poolAfter 'rested pool') -gt (Get-KmcTacticianInt $pair[0].poolMax 'pool maximum')) { throw "The recorded rest of $($pair[1]) did not give a use." }
        }
        Assert-KmcTacticianLifeCast $t $r.castA $a ([string]$t.feat) $false
        Assert-KmcTacticianLifeCast $t $r.castB $b ([string]$t.feat) $true
        foreach ($pair in @(@($r.castA,$a),@($r.castB,$b))) {
            Assert-KmcTacticianRefusals $pair[0].range $pair[1]
            if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $pair[0].everyAfter $pair[1]) (Get-KmcTacticianDerived $pair[0].range))) { throw "The recipients of $($pair[1])'s fresh share differ from the derived set." }
        }
        $u = Get-KmcTacticianUnit $r.worldBefore $b
        $s = @($u.shares | Where-Object { [string]$_.caster -ceq $a })
        if ($s.Count -ne 1 -or $s[0].carries -isnot [bool] -or $s[0].carries -or !(Test-KmcTacticianLifeOwns $u) -or (Get-KmcTacticianLifeFacts $u).Count -ne 1) { throw "B did not hold A's share beside its own permanent Coordinated Defense." }
        if ((Get-KmcTacticianShareSet $r.everyBefore $b).Count -eq 0) { throw 'No unit held a share from B before the respec.' }
        Assert-KmcTacticianLifeHolders $r.worldBefore 'Before the respec'
    }
    Step 'life respec build' {
        $null = Get-Ids
        $r = Get-Respec
        $level = Get-KmcTacticianInt $r.before.character 'level before'
        $u = $r.after
        if ([string]$u.id -cne $b -or (Get-KmcTacticianInt $u.character 'level after') -ne $level -or (Get-KmcTacticianInt $u.cavalier 'Cavalier level after') -ne 0 -or
            $u.tactician -isnot [bool] -or $u.tactician -or $u.greater -isnot [bool] -or $u.greater -or @($u.picks).Count -ne 0) { throw 'B is not a former Cavalier without Tactician picks at its own level.' }
        if (@($r.levels).Count -ne $level -or (@($r.classesAfter) -join '|') -cne "FighterClass:$level") { throw "The native builder did not rebuild B as Fighter $level." }
    }
    Step 'life respec revoke' {
        $null = Get-Ids
        $r = Get-Respec
        if ((Get-KmcTacticianShareSet $r.everyAfter $b).Count -ne 0) { throw 'A share from B, which no longer earns the feat, remained.' }
        $want = @((Get-KmcTacticianShareSet $r.everyBefore $a) | Where-Object { $_ -cne $b })
        if (!(Test-KmcTacticianSameSet (Get-KmcTacticianShareSet $r.everyAfter $a) ([string[]]$want))) { throw "The respec changed A's shares on other units." }
    }
    Step 'life respec own share' {
        $null = Get-Ids
        $r = Get-Respec
        # A share's context is cloned from the cast (MechanicsContext.CloneFor sets the parent), so the native restore, which re-adds
        # only parentless buffs (with no context, making B the caster), never keeps it.
        $fromA = @(@($r.shareContexts) | Where-Object { [string]$_.caster -ceq $a })
        if ($r.shareContexts -isnot [array] -or $fromA.Count -lt 1 -or @($fromA | Where-Object { $_.parentContext -isnot [bool] -or !$_.parentContext }).Count -ne 0) { throw "A's share on B was not recorded with its parent context." }
        $now = @(@($r.after.shares) | Where-Object { [string]$_.caster -ceq $a }).Count
        if ($now -ne 0 -or @(@($r.after.shares)).Count -ne 0) { throw "B holds $now of A's shares (or another share) after the respec, where the native restore keeps none." }
    }
    Step 'life respec facts' {
        $null = Get-Ids
        $r = Get-Respec
        # Every native teamwork feat is a class feature (IsClassFeature true in the 2.1.7b dump), which the native copy rule never copies.
        if ($r.featSources -isnot [array] -or @($r.featSources).Count -lt 1 -or @($r.featSources | Where-Object { $_.copyable -isnot [bool] -or $_.classFeature -isnot [bool] -or !$_.classFeature }).Count -ne 0) { throw 'The native copy inputs of B''s facts are not recorded as a class feature.' }
        $copied = @($r.featSources | Where-Object { $_.copyable }).Count
        if ((Get-KmcTacticianLifeFacts $r.after).Count -ne $copied -or (Get-KmcTacticianCarriers $r.after) -ne 0) { throw "B holds $((Get-KmcTacticianLifeFacts $r.after).Count) facts of the feat where the native copy rule gives $copied, or carries one." }
        $others = @($r.worldAfter | Where-Object { [string]$_.id -cne $b })
        Assert-KmcTacticianLifeHolders $others 'After the respec'
    }
    # Session-only (no save) native side effects of Player.RespecCompanion's rebuild: AI as before, no respec counted (only the game
    # action counts), money changed only by the scroll refund of spellbooks, every equipment slot emptied.
    Step 'life respec session' {
        $null = Get-Ids
        $r = Get-Respec
        if ($r.aiBefore -isnot [bool] -or $r.aiAfter -isnot [bool] -or $r.aiAfter -ne $r.aiBefore) { throw "B's AI flag was not restored by the rebuild ($($r.aiBefore) to $($r.aiAfter))." }
        if ((Get-KmcTacticianInt $r.respecsAfter 'respecs after') -ne (Get-KmcTacticianInt $r.respecsBefore 'respecs before')) { throw 'The direct respec counted a paid respec.' }
        if ((Get-KmcTacticianInt $r.spellbooks 'spellbooks') -eq 0 -and (Get-KmcTacticianInt $r.moneyAfter 'money after') -ne (Get-KmcTacticianInt $r.moneyBefore 'money before')) { throw 'Money changed without a spellbook to refund.' }
        if ($r.equipmentAfter -isnot [array] -or $r.equipmentAfter.Count -ne 0 -or $r.equipmentMoved -isnot [array] -or @($r.equipmentMoved | Where-Object { $_.equipped -isnot [bool] -or $_.equipped }).Count -ne 0) { throw 'An item stayed equipped through the native rebuild.' }
    }
    Step 'life respec pet' {
        $null = Get-Ids
        $r = Get-Respec
        $p = $r.pet
        if ([string]$p.id -cne [string]$r.petBefore -or [string]$p.id -cne [string]$t.hires.bHorse -or $p.destroyed -isnot [bool] -or $null -ne $p.ownerPet -or
            (!$p.destroyed -and $null -ne $p.master)) { throw "B's Horse was not released (destroyed or masterless) by the rebuild." }
        if ($p.destroyed -and @($r.worldAfter | Where-Object { [string]$_.id -ceq [string]$p.id }).Count -ne 0) { throw 'A destroyed Horse is still observed.' }
    }
    # B (Cavalier 9) carries a live Banner into the respec (charter C03B-3): nothing of it may remain.
    Step 'life respec banner' {
        $null = Get-Ids
        $r = Get-Respec
        Assert-KmcBannerRespec $r.bannerBefore $r.bannerAfter $b
    }
    Step 'life respec expiry' {
        $null = Get-Ids
        $r = Get-Respec
        $previous = $null
        foreach ($e in @($r.expiries)) {
            if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -le $previous)) { throw 'Retraining expiries are not strictly ordered by game time.' }
            $previous = [double]$e.gameSeconds
            Assert-KmcTacticianLifeHolders @($e.world | Where-Object { [string]$_.id -cne $b }) 'A retraining expiry snapshot'
        }
        if ($r.everyFinal -isnot [array] -or $r.everyFinal.Count -ne 0 -or @($r.final | Where-Object { @($_.shares).Count -ne 0 }).Count -ne 0) { throw 'A fresh share remains in the area.' }
    }
    Step 'life expiries' {
        $previous = $null
        foreach ($e in @($t.expiries)) {
            if (!(Test-KmcTacticianNumber $e.gameSeconds) -or ($null -ne $previous -and [double]$e.gameSeconds -le $previous)) { throw 'Expiries are not strictly ordered by game time.' }
            $previous = [double]$e.gameSeconds
            Assert-KmcTacticianLifeHolders $e.world 'An expiry snapshot'
        }
        if ($t.everyFinal -isnot [array] -or $t.everyFinal.Count -ne 0) { throw 'A share remains somewhere in the area.' }
    }
    Step 'life final' {
        $null = Get-Ids
        foreach ($u in @($t.final)) { if ($u.shares -isnot [array] -or $u.shares.Count -ne 0) { throw "$($u.id) still holds a share." } }
        Assert-KmcTacticianLifeHolders $t.final 'The final snapshot'
        foreach ($id in @([string]$f.rider,$aHorse)) { if ((Get-KmcTacticianLifeFacts (Get-KmcTacticianUnit $t.final $id)).Count -ne 0) { throw "$id kept the temporary feat." } }
        if ((Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $t.final $a) $cd) -cne (Get-KmcTacticianFeatEntry (Get-KmcTacticianUnit $t.beforeShare $a) $cd)) { throw 'A lost or replaced its own feat.' }
        $u = Get-KmcTacticianUnit $t.final $b
        if (((Get-KmcTacticianLifeFacts $u) -join '|') -cne ((Get-KmcTacticianLifeFacts $t.levelUp.after) -join '|') -or (@($u.picks) -join '|') -cne (@($t.levelUp.after.picks) -join '|')) { throw "B's permanent feat did not outlast the share." }
    }

    if ($failures.Count -ne 0) { throw ('Tactician life evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,($passed.ToArray()) }
}
