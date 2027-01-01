# Barding: what the plans that handle a suit in the game share (RuntimeAutomationHost.BardingPlan.cs), and the judgement of their save opened in a new process.
$KmcLeatherSuit = '14a227093a21b7f73c8b5fe05329c937'; $KmcBreastplateSuit = '290dad4a3d51c1b1b7a1226f6fccf2ad'
function Same($Wanted, $Found, [string]$What) { if ([string]$Wanted -cne [string]$Found) { throw "${What}: wanted $Wanted, found $Found." } }
# What an animal wears, as one word; nothing for nothing.
function Worn($Look, [string]$Field) { if ($null -eq $Look.worn) { return '' }; return [string]$Look.worn.$Field }
# Everything a suit can change on its wearer: the sheet, each weapon, and what the game's own rule holds against a blow, a touch and a brilliant weapon, which the sheet need not show.
function Numbers($Look) { return ((@('ac','touch','flatFooted','dexterity','speed','mobility','athletics','stealth','attack') | ForEach-Object { "$_=$($Look.$_)" }) -join ' ') + ' attacks=' + (Attacks $Look) + ' rule=' + (Guarded $Look) }
function Guarded($Look) { $d = Get-KmcPlanField $Look 'defense'; if ($null -eq $d) { return '?' }; return "$($d.blow)/$($d.touch)/$($d.brilliant)" }
# Each weapon with its own attack bonus.
function Attacks($Look) { return (@($Look.attacks | ForEach-Object { "$($_.weapon)=$($_.bonus)" }) -join ',') }
# What the suit itself gives, modifier by modifier: each once. Of two that are the same the sums on the sheet show nothing.
function Given($Look, [int]$Armor, [int]$Speed, [int]$Check, [string]$What) {
    $due = @($(if ($Armor) { "AC $Armor" }), $(if ($Speed) { "Speed $Speed" })) + @($(if ($Check) { 'SkillAthletics','SkillMobility','SkillStealth' | ForEach-Object { "$_ $Check" } }))
    Same (@($due | Where-Object { $_ } | Sort-Object) -join ', ') (@($Look.given | Where-Object { $_ } | Sort-Object) -join ', ') "$What, what the suit gives"
}
# Suits on one side of a trade: a merchant's table stacks what the party's bags keep apart.
function Pieces($List) { return [int](@($List) | Where-Object { $null -ne $_ } | ForEach-Object { [int]$_.count } | Measure-Object -Sum).Sum }
# The magic of a piece as a part of its line; a record that says nothing of it is not the same as one that says none.
function Spell($Piece) { if ($null -eq $Piece.PSObject.Properties['marks']) { return '?' }; return Magic $Piece }
function Suits($Look) { return (@($Look.suits | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count):$($_.worn):$($_.on):$(Spell $_)" } | Sort-Object) -join ',') }
# What there is of the suits on one side, whole: kinds and pieces.
function Stand($List, [string]$Wanted, [string]$What) { Same $Wanted (@(@($List) | Where-Object { $null -ne $_ } | ForEach-Object { "$(([string]$_.item -split ':')[-1])x$($_.count)" } | Sort-Object) -join ',') $What }
function Unmoved($R, [string]$What) {
    Same (Numbers $R.before) (Numbers $R.after) "$What, numbers"; Same (Suits $R.before) (Suits $R.after) "$What, suits"
    Same $R.before.money $R.after.money "$What, gold"; Same (Worn $R.before 'id') (Worn $R.after 'id') "$What, worn"
    Same (Armors $R.before) (Armors $R.after) "$What, other armor"; Same (Bonus $R.before) (Bonus $R.after) "$What, the armor bonus"; Same (Holds $R.before) (Holds $R.after) "$What, how it is worn"
    Same (Body $R.before) (Body $R.after) "$What, its body and slot"
}
# Its size, whether it is in another shape, and whether its slot works.
function Body($Look) { return "size=$($Look.size) shape=$($Look.slot.polymorphed) slot=$($Look.slot.active) locked=$($Look.slot.locked)" }
# The armor bonuses one by one: two that make up the same sum are not the same.
function Bonus($Look) { return (@($Look.armor) -join ',') }
# Whether the worn piece belongs to its wearer and to the party's bags.
function Holds($Look) { if ($null -eq $Look.worn) { return '' }; return "$($Look.worn.wielder):$($Look.worn.listed)" }
# The magic of a piece, by the identity of each enchantment.
function Magic($Piece) { return (@($Piece.marks | Where-Object { $_ } | ForEach-Object { ([string]$_ -split ':')[-1] } | Sort-Object) -join '+') }
# What each suit gives without magic.
$KmcSuitArmor = @{ $KmcLeatherSuit = 2; $KmcBreastplateSuit = 6; '9ed54d2df18439da00c29efdca719e9a' = 9; '1a933910cf6030989a79e3e27a467754' = 3; '5be12256ce91e8322911a0c8d7a3d1b9' = 3; '53e859268b33afad169a1474b1aa0653' = 3; 'b2f8995b1ea94be4f526dbb7b4ea383a' = 3; '78d27fca6e096596e89cf22056b5d743' = 4
    '140991e7f20188d0db5b06a721749c8d' = 6; 'b13fcc277e2441a5ffb36d003bf9ea1b' = 6; 'da97c92b5073976ad9e2037611d7c348' = 6; '464f3a69800f5f1fc8ce193608eca1e1' = 9; 'db33640e24e63539be9ec990739c9dc5' = 9; '41578dd782d10d293291e378b8a222cc' = 9
    'd272b21b7dfaa90f113d846e0587cd85' = 3; '6b2234dd3b0bf60c9b7c2c371f6c96a6' = 3; '2093ef9a7dd679e8054f3ff4c7de02ee' = 4; '4e62cdaed22c203b2ab8f1c67f597e21' = 4; '5e2bfd4d6c9b09574cf967a5118ca7a0' = 4; '3754e12f254eec709e10362e81bf24c2' = 4; 'c262ab8edbd96f6839b62e477abbc3bd' = 4; '7182cea3c11ba7f27e4e99cba695c448' = 6; '6643dc56cebf0d7aa26e2b613bbc5b7a' = 6; '4e68fc8c10049c05a963abaa47249a37' = 9; 'c8fbf93d233c3685fb7bb8c9feec6682' = 9; 'a8655d77220e123dfc042b590a242ac2' = 4
    '9f02805c56462ebf2ee3a783439e6c66' = 3; '9b5900e0cc020332de6430ac46ee0509' = 6; 'df4f8d2cd280e075d5b3c6e307d66731' = 9 }
# The looks a step takes in between, by what it does. One that is missing, or does not say what the party has, is no look.
$KmcBetween = @{ cancel = @('open'); away = @('reserve','rejoined','detachment'); shape = @('on'); grow = @('on'); raise = @('dead'); sleep = @('dead') }
# Every look a step took: before, after and in between, all at the one animal.
function Looks($R, [string]$What) {
    $list = @($R.before); $between = $KmcBetween[[string]$R.act]; if ($between) { $during = Get-KmcPlanField $R 'during'; foreach ($name in $between) { $list += @(Get-KmcPlanField $during $name) } }; $list += @($R.after)
    if ($list.Count -ne 2 + @($between | Where-Object { $_ }).Count) { throw "$What does not say how the animal stands in between." }
    foreach ($look in $list) {
        foreach ($field in 'unit','suits','armors','stocked','stash','slot','worn','armor') { if ($null -eq $look -or $null -eq $look.PSObject.Properties[$field]) { throw "$What does not say what the party has ($field)." } }
        Same $R.before.unit $look.unit "$What, the animal"
    }
    return $list
}
# What must hold of any look. The slot and the bags say the same: the piece in the animal's slot is the one piece of the bags that is on this animal. The slot works but in another
# shape. The piece is its wearer's own and gives its one armor bonus while the slot works, and nothing does without one. Nobody wears anything without being there.
function Seated($Look, [string]$What) {
    foreach ($piece in @($Look.suits) + @($Look.armors)) { if ($null -ne $piece -and $piece.worn -eq $true -and ($piece.onLives -ne $true -or -not $piece.on)) { throw "${What}: $($piece.item) is on somebody who is gone." } }
    Same (Worn $Look 'id') (@(@($Look.suits) + @($Look.armors) | Where-Object { $null -ne $_ -and $_.worn -eq $true -and [string]$_.on -ceq [string]$Look.unit } | ForEach-Object { $_.id }) -join ',') "$What, the slot and the bags"
    if ($null -ne $Look.worn) {
        $entry = @(@($Look.suits) + @($Look.armors) | Where-Object { $null -ne $_ -and [string]$_.id -ceq [string]$Look.worn.id })[0]; Same ([string]$Look.worn.item -split ':')[-1] ([string]$entry.item -split ':')[-1] "$What, what the slot and the bags hold"
        if ($entry.PSObject.Properties['marks'] -and $Look.worn.PSObject.Properties['marks']) { Same (Magic $Look.worn) (Magic $entry) "$What, the magic in the slot and in the bags" } elseif ($KmcSuitArmor.ContainsKey(([string]$Look.worn.item -split ':')[-1])) { throw "$What does not say what magic the suit has." }
    }
    $works = $Look.slot.polymorphed -ne $true; Same $works $Look.slot.active "$What, whether the slot works"
    if ($null -eq $Look.worn) { Same '' (Bonus $Look) "$What, an armor bonus without armor"; return }
    Same "${works}:True" (Holds $Look) "$What, whose the worn piece is"; $own = $KmcSuitArmor[([string]$Look.worn.item -split ':')[-1]]
    if (-not $works) { Same '' (Bonus $Look) "$What, the armor bonus in another shape" }
    elseif ($null -eq $own) { Same 1 @($Look.armor).Count "$What, armor bonuses" }
    # Of several enhancements the game counts the highest.
    else { $most = 0; foreach ($mark in @($Look.worn.marks)) { if ([string]$mark -cmatch 'Enhancement(?:Bonus)?(\d)(?::|$)') { $most = [Math]::Max($most, [int]$Matches[1]) } }; Same ($own + $most) (Bonus $Look) "$What, the armor bonus" }
}
# Everything the party has of suits, other armor and gold, and what stands at the merchant.
function Stock($Look) { return "suits=$(Suits $Look) armor=$(Armors $Look) $(Table $Look)" }
function Table($Look) { return "gold=$($Look.money) table=$(@($Look.stocked | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count):$(Spell $_)" } | Sort-Object) -join ',')" }
# What an animal wears and has of it.
function Carried($Look) { return "worn=$(Worn $Look 'id') held=$(Holds $Look) bonus=$(Bonus $Look)" }
# What the mod's list says once the order is through.
function Settled($R, [string]$Wanted, [string]$What) { Same $Wanted (@($R.shownThen.list) -join ' / ') "$What, the list afterwards" }
# What the plan says of a step: the item it names, for one.
function Declared($Run, [string]$Id, [string]$Field) { return [string](Get-KmcPlanField (Get-KmcPlanRow $Run.plan $Id) $Field) }
# One piece of one kind more than there was, off everybody, and every other piece the same one, as many and in the same place. Only a merchant may put it
# on a pile of its kind. The new piece's number.
function OneMore($Was, $Is, [string]$Kind, [bool]$Pile, [string]$What) {
    $line = { param($p) "$($p.item):$(Get-KmcPlanField $p 'worn'):$(Get-KmcPlanField $p 'on')" }; $was = @($Was | Where-Object { $null -ne $_ }); $is = @($Is | Where-Object { $null -ne $_ }); $new = @()
    foreach ($side in $was, $is) { Same $side.Count @($side | ForEach-Object { [string]$_.id } | Select-Object -Unique).Count "$What, pieces of their own" }
    foreach ($piece in $is) {
        $old = @($was | Where-Object { [string]$_.id -ceq [string]$piece.id })
        if ($old.Count) { Same (& $line $old[0]) (& $line $piece) "$What, $($piece.item)"; if ([int]$piece.count -eq [int]$old[0].count) { continue }; if (-not $Pile) { throw "$What`: there are $($piece.count) of one piece." } }
        Same 1 ([int]$piece.count - $(if ($old.Count) { [int]$old[0].count } else { 0 })) "$What, pieces of $($piece.item)"; $new += $piece
    }
    foreach ($piece in $was) { if (-not @($is | Where-Object { [string]$_.id -ceq [string]$piece.id }).Count) { throw "$What`: $($piece.item) is gone." } }
    if ($new.Count -ne 1 -or [string]$new[0].item -cnotlike "*:$Kind" -or (Get-KmcPlanField $new[0] 'worn') -eq $true) { throw "$What`: $($new.Count) new pieces ($(@($new | ForEach-Object { $_.item }) -join ', '))." }
    return [string]$new[0].id
}
# What the plan lays out, buys and sells is one piece of the kind it names, for the gold it says, and nothing else changes for it.
function Supplied($Run, $Row) {
    $r = $Row.result; $id = [string]$Row.id; $kind = Declared $Run $id 'item'; $act = [string]$r.act
    Same (Numbers $r.before) (Numbers $r.after) "$id, numbers"; Same (Carried $r.before) (Carried $r.after) "$id, what the animal wears"
    if ($act -cne 'ordinary') { Same (Armors $r.before) (Armors $r.after) "$id, other armor" } else { [void](OneMore $r.before.armors $r.after.armors $kind $false "$id, other armor") }
    if ($act -cin 'stock','ordinary') { Same (Suits $r.before) (Suits $r.after) "$id, the party's suits" }
    if ($act -ceq 'ordinary') { Same (Table $r.before) (Table $r.after) "$id, the merchant and the gold"; return }
    # The plan gives gold for a dear suit and 2000 more.
    if ($act -ceq 'stock') { $dear = $(if ($KmcSuits.Contains($kind)) { [int]$KmcSuits[$kind][1] } else { 0 }); Same ([Math]::Max($(if ($dear -gt 2000) { $dear + 2000 } else { 2000 }), [long]$r.before.money)) $r.after.money "$id, the plan's gold"; [void](OneMore $r.before.stocked $r.after.stocked $kind $true "$id, the merchant"); return }
    $buy = $act -ceq 'buy'; Same ([long]$r.before.money + $(if ($buy) { -1 } else { 1 }) * [int]$r.price) $r.after.money "$id, the gold"
    # Sold is bought the other way round.
    $was, $is = $(if ($buy) { $r.before, $r.after } else { $r.after, $r.before }); $moved = OneMore $was.suits $is.suits $kind $false "$id, the party's suits"; $shelf = OneMore $is.stocked $was.stocked $kind $true "$id, the merchant"
    # It is the chosen one that goes over; only off a pile of its kind the game splits a new piece.
    $pile = $(if ($buy) { @($r.before.stocked | Where-Object { [string]$_.id -ceq [string]$r.thing -and [int]$_.count -gt 1 }).Count -gt 0 } else { $false }); if ($pile -eq ($moved -ceq [string]$r.thing) -or ($shelf -cne [string]$r.thing -and ($buy -or -not @($r.before.stocked | Where-Object { $null -ne $_ -and [string]$_.id -ceq $shelf }).Count))) { throw "$id`: another suit than the chosen one went over." }
}
# Nothing comes or goes between two steps, and each step looked at the animal it names (whose own name in the run is given by its plan).
function Unbroken($Run, $Units) {
    $last = $null; $seen = @{}
    foreach ($row in @($Run.steps | Where-Object { $_.do -ceq 'barding' })) {
        $r = $row.result; Same (Declared $Run ([string]$row.id) 'act') $r.act "$($row.id), what it does"; foreach ($look in $r.before, $r.after) { if ($null -eq $look.PSObject.Properties['armors'] -or $null -eq $look.PSObject.Properties['suits']) { throw "$($row.id) does not say what the party has." } }
        $name = $Units[[string]$row.id]; if (-not $name) { $name = 'riderMount' }
        foreach ($look in $r.before, $r.after) { Same $Run.units.$name.id $look.unit "$($row.id), the animal"; Seated $look $row.id }
        # A step leaves its animal as the next one at the same animal finds it.
        if ($seen.ContainsKey($name)) { Same (Carried $seen[$name]) (Carried $r.before) "$($row.id), the animal since its last step" }; $seen[$name] = $r.after
        # Looking moves nothing, and only a trade touches the merchant or the gold.
        if ([string]$r.act -cin 'look','pages') { Unmoved $r "$($row.id), looking" }
        if ([string]$r.act -cin 'look','pages','wear','off') { Same (Table $r.before) (Table $r.after) "$($row.id), the merchant and the gold" }
        if ([string]$r.act -cin 'stock','ordinary','buy','sell') { Supplied $Run $row }
        if ($null -ne $last) { Same (Stock $last.result.after) (Stock $r.before) "between $($last.id) and $($row.id)" }
        $last = $row
    }
}
# The same through everything that happens to a companion, whichever animal a step looks at: gold, merchant, suits and other armor are the same pieces from
# the first step to the last but for the plan's own trades, and nobody's suit changes its wearer between two steps but at the steps named here (what a
# retraining releases). The game's own retraining takes the retrained rider's armor off, and may give some: none may be missing.
# $Released names each step after which a companion is gone, and that companion: its own suit is back in the bags, and nobody else's was touched.
function Whole($Run, $Released = @{}) {
    $ids = { param($list) (@($list | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count)" } | Sort-Object) -join ',') }; $last = $null; $retrained = $false; $seen = @{}
    foreach ($row in @($Run.steps)) {
        if ($row.do -ceq 'retrain') {
            # The retraining itself says which companion went and which came; everybody else's stays the one it was.
            $retrained = $true; $of = "$(Declared $Run ([string]$row.id) 'actor')Mount"; $mount = @($row.result.mount); if ($mount.Count -ne 2) { throw "$($row.id) does not say which companion went and which came." }
            if ($seen.ContainsKey($of)) { Same $seen[$of] $mount[0] "$($row.id), the companion before it" }; $seen[$of] = [string]$mount[1]
        }
        if ($row.do -cne 'barding') { continue }
        $r = $row.result; $id = [string]$row.id; $act = [string]$r.act; Same (Declared $Run $id 'act') $act "$id, what it does"; $looks = @(Looks $r $id); foreach ($look in $looks) { Seated $look $id }
        # The capital's chest: only a step that lays something in it or takes it out may change it.
        foreach ($look in $looks) { if ($act -cnotin 'stash','fetch') { Same (Chest $r.before) (Chest $look) "$id, the chest" } }; if ($null -ne $last) { Same (Chest $last.result.after) (Chest $r.before) "between $($last.id) and $id, the chest" }
        # The same animal as at its last step or as the last retraining brought it, and its owner's.
        $name = Declared $Run $id 'unit'; if ($seen.ContainsKey($name)) { Same $seen[$name] $r.before.unit "$id, the animal" }; $seen[$name] = [string]$r.before.unit
        if ($name -clike '*Mount') { foreach ($look in $looks) { Same $Run.units.($name -creplace 'Mount$', '').id $look.owner "$id, whose animal it is" } } else { Same $Run.units.$name.id $r.before.unit "$id, the person" }
        if ($null -ne $last) {
            Same (Table $last.result.after) (Table $r.before) "between $($last.id) and $id, the merchant and the gold"
            $then = Copy-Look $last.result.after
            if ($Released.Contains($id)) { $free = @($then.suits | Where-Object { $_.worn -eq $true -and $_.on -ceq $Released[$id] }); Same 1 $free.Count "before $id, the suit of the companion that left"; $free[0].worn = $false; $free[0].on = $null }
            Same (Suits $then) (Suits $r.before) "between $($last.id) and $id, suits"; Same-Marks $then $r.before "between $($last.id) and $id"
            if ($retrained) { foreach ($piece in @($last.result.after.armors)) { if ($null -ne $piece -and -not @($r.before.armors | Where-Object { [string]$_.id -ceq [string]$piece.id -and $_.item -ceq $piece.item }).Count) { throw "between $($last.id) and ${id}: $($piece.item) is gone." } } }
            else { Same (Armors $last.result.after) (Armors $r.before) "between $($last.id) and $id, other armor" }
        }
        # The one mark a plan sets is the game's own +1, on the one suit it names.
        foreach ($look in $looks) {
            if ($act -ceq 'mark' -and [object]::ReferenceEquals($look, $r.after)) { $then = Copy-Look $r.before; $one = @($then.suits | Where-Object { [string]$_.id -ceq [string]$r.thing }); Same 1 $one.Count "$id, the marked suit"; $one[0].marks = @(@($one[0].marks) + 'ArmorEnhancementBonus1:a9ea95c5e02f9b7468447bc1010fe152' | Where-Object { $_ }); Same-Marks $then $look $id }
            else { Same-Marks $r.before $look $id }
        }
        if ($act -cin 'stock','ordinary','buy','sell') { Supplied $Run $row }
        # The one gift of a plan is gold, up to a round sum, and nothing beside it.
        elseif ($act -ceq 'purse') { if ([long]$r.after.money -lt [long]$r.before.money) { throw "$id takes gold." }; $then = Copy-Look $r.before; $then.money = $r.after.money; Same (Table $then) (Table $r.after) "$id, the merchant"; Same (Suits $r.before) (Suits $r.after) "$id, suits"; Same (Armors $r.before) (Armors $r.after) "$id, other armor" }
        elseif ($act -cin 'wear','off') { Same (& $ids $r.before.suits) (& $ids $r.after.suits) "$id, the pieces (suits)"; Same (& $ids $r.before.armors) (& $ids $r.after.armors) "$id, the pieces (armors)"; Same (Table $r.before) (Table $r.after) "$id, the merchant and the gold" }
        else { $put = { param($k) @($k.suits | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count):$($_.worn):$($_.on)" } | Sort-Object) -join ',' }; foreach ($look in $looks) { Same (& $put $r.before) (& $put $look) "$id, suits"; Same (Armors $r.before) (Armors $look) "$id, other armor"; Same (Table $r.before) (Table $look) "$id, the merchant and the gold" } }
        $last = $row; $retrained = $false
    }
}
function Chest($Look) { if ($null -eq $Look.PSObject.Properties['stash']) { throw 'A look does not say what is in the chest.' }; return (@($Look.stash | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count):$(Spell $_)" } | Sort-Object) -join ',') }
# An animal is at the start of its step what it was at the end of its last one, and only what is put on or taken off changes its numbers. For plans in which nothing else happens to it.
function Steady($Run) {
    $seen = @{}; foreach ($row in @($Run.steps | Where-Object { $_.do -ceq 'barding' })) {
        $r = $row.result; $unit = [string]$r.before.unit; if ($seen.ContainsKey($unit)) { Same (Numbers $seen[$unit]) (Numbers $r.before) "$($row.id), the animal's numbers since its last step" }; $seen[$unit] = $r.after
        if ([string]$r.act -cnotin 'wear','off') { Same (Numbers $r.before) (Numbers $r.after) "$($row.id), the animal's numbers" }
    }
}
function Copy-Look($Look) { return ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 20 -Compress -InputObject $Look) }
# The magic of every suit that is there before and after is the very same, by the identity of each enchantment.
function Same-Marks($Was, $Is, [string]$What) {
    foreach ($suit in @($Is.suits | Where-Object { $null -ne $_ })) {
        $old = @($Was.suits | Where-Object { $null -ne $_ -and [string]$_.id -ceq [string]$suit.id }); if ($old.Count -ne 1) { continue }
        Same (Magic $old[0]) (Magic $suit) "$What, the magic of $($suit.item) $($suit.id)"
    }
}
function Armors($Look) { return (@($Look.armors | ForEach-Object { "$($_.id):$($_.item)x$($_.count):$($_.worn):$($_.on)" } | Sort-Object) -join ',') }
# One piece on and one off, by their identities, and nothing else: every piece there was is there once, the same one and in the same place, and the
# wearer has the one armor bonus that goes with it. '' for none.
function Moved($R, [string]$What, [string]$On, [string]$Off, [string]$Bonus) {
    if ($R.done -ne $true) { throw "$What did not happen." }; Written $R $What
    Same $R.before.money $R.after.money "$What, gold"; Same $On (Worn $R.after 'id') "$What, what it wears"; Same $Off (Worn $R.before 'id') "$What, what it wore"
    if ($On -and ($R.after.worn.wielder -ne $true -or $R.after.worn.listed -ne $true)) { throw "$What`: the armor is not worn out of the party inventory." }
    Same $Bonus (@($R.after.armor) -join ',') "$What, the armor bonus"; $met = 0
    foreach ($list in 'suits','armors') {
        $was = @($R.before.$list | Where-Object { $null -ne $_ }); $is = @($R.after.$list | Where-Object { $null -ne $_ })
        Same (@($was | ForEach-Object { "$($_.id):$($_.item):$(Spell $_)" } | Sort-Object) -join ',') (@($is | ForEach-Object { "$($_.id):$($_.item):$(Spell $_)" } | Sort-Object) -join ',') "$What, the pieces ($list)"
        Same $is.Count @($is | ForEach-Object { [string]$_.id } | Select-Object -Unique).Count "$What, pieces of their own ($list)"
        foreach ($piece in $is) {
            $id = [string]$piece.id; $old = @($was | Where-Object { [string]$_.id -ceq $id })[0]; Same 1 $piece.count "$What, count of $($piece.item)"
            $place = $(if ($On -and $id -ceq $On) { $met++; "True:$($R.after.unit)" } elseif ($Off -and $id -ceq $Off) { $met++; 'False:' } else { "$($old.worn):$($old.on)" })
            Same $place "$($piece.worn):$($piece.on)" "$What, where $($piece.item) is"
            if ($piece.worn -eq $true -and $piece.onLives -ne $true) { throw "$What`: $($piece.item) is on somebody who is gone." }
        }
    }
    Same (@($On, $Off | Where-Object { $_ }).Count) $met "$What, the pieces that moved"
    if ($Off -and -not $On -and $R.returned -ne $true) { throw "$What`: what came off is not back in the bags." }
}
function Pictures($R, [int]$Count) { $s = @($R.shots); if ($s.Count -ne $Count -or @($s | Where-Object { (Get-KmcPlanField $_ 'error') -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' -or [string]$_.file -cnotlike 'movement-visuals/barding-*.png' }).Count) { throw "$($s.Count) of $Count pictures." } }
# Put on or taken off, or refused, by one click on the mod's list, while the drawing covers the game's own slot and stash.
function Listed($R, [string]$Text, [string]$What) {
    if ($R.route -cne 'panel' -or $R.click.reached -ne $true) { throw "$What was not done by a player's clicks on the list." }
    if ($R.place.reached -ne $false) { throw "$What`: the game's own slot can be reached, so the list has no business there." }
    if (@($R.rows | Where-Object { [string]$_ -clike $Text }).Count -lt 1) { throw "$What`: the list says $($R.rows -join ' / ')." }
    Written $R $What
}
# A suit offered to be put on, with what it changes; where it was put on, the sheet has changed by just that much.
function Offered($R, [string]$Name, [string]$What) {
    Listed $R "$Name`: put on: *" $What
    $text = @($R.rows | Where-Object { [string]$_ -clike "$Name`: put on: *" })[0]; $said = @{ AC = 0; speed = 0; attack = 0 }
    if ($text -cmatch 'effect shown once worn') { throw "$What`: the list cannot tell what the suit does." }
    foreach ($m in [regex]::Matches($text, '(AC|speed|attack) ([+-]\d+)')) { $said[$m.Groups[1].Value] = [int]$m.Groups[2].Value }
    $checks = Checks-Said $text; if ($null -eq $checks) { throw "$What`: the list cannot tell what the suit does to armor checks." }
    if ($said.AC -eq 0 -and $text -cnotmatch 'no AC gain|no change') { throw "$What`: a suit without a gain does not say so: $text." }
    $gifts = [regex]::Match($text, '(?:gains|loses) .*$').Value; $new = @($KmcSuits.Keys | Where-Object { $KmcSuits[$_][0] -ceq $Name }); if ($new.Count) { Same (Gift-Text (Suit-Of $R.before) $new[0]) $gifts "$What, the announced gifts" }
    if ($gifts -and $text -cmatch 'no change') { throw "$What`: a gift is no change: $text." }
    if ($R.done -eq $true) { Same ([int]$R.after.ac - [int]$R.before.ac) $said.AC "$What, the announced armor class"; Same ([int]$R.after.speed - [int]$R.before.speed) $said.speed "$What, the announced speed"; Same ([int]$R.after.attack - [int]$R.before.attack) $said.attack "$What, the announced attack"
        # A gift of Stealth is announced as a gift and not among the checks.
        $quiet = { param($look) if ($KmcGiftFacts[(Suit-Of $look)] -cmatch '^Stealth (\d+)$') { [int]$Matches[1] } else { 0 } }; $given = (& $quiet $R.after) - (& $quiet $R.before); $n = 0
        foreach ($skill in 'mobility','athletics','stealth') { Same ([int]$R.after.$skill - [int]$R.before.$skill - $(if ($skill -ceq 'stealth') { $given } else { 0 })) $checks[$n] "$What, the announced $skill"; $n++ } }
}
# The changes a row announces to Mobility, Athletics and Stealth: one word for all three where they are alike.
function Checks-Said([string]$Text) {
    if ($Text -cmatch 'armor checks shown once worn') { return $null }; $plain = $Text -creplace '(gains|loses) .*$', ''; $all = [regex]::Match($plain, 'armor checks ([+-]\d+)')
    return ,@('Mobility','Athletics','Stealth' | ForEach-Object { $m = [regex]::Match($plain, "$_ ([+-]\d+)"); if ($all.Success) { [int]$all.Groups[1].Value } elseif ($m.Success) { [int]$m.Groups[1].Value } else { 0 } })
}
# The sheet beside the page says what is true after the click, not what was true before it.
function Written($R, [string]$What) { if ($R.portrait -ne $true) { throw "$What`: the row of portraits lacks the animal." }; foreach ($n in 'ac','touch','flatFooted','speed') { Same $R.after.$n (([string]$R.sheet.$n) -replace '\D', '') "$What, $n on the sheet" } }
# One suit for another: asked first, with both names, and nothing moves before the answer.
function Asked($R, [string]$Old, [string]$New, [string]$Animal) {
    Offered $R $New 'the exchange'; Pictures $R 3; Question $R $Old $New $Animal
}
# The whole message, word for word, once.
function Question($R, [string]$Old, [string]$New, [string]$Animal) {
    if ($R.heldWhileAsked -ne $true -or $R.answer.reached -ne $true -or -not @($R.asked | Where-Object { [string]$_ -clike "*$New*$Old*" }).Count) { throw "The question was $($R.asked -join ' / ')." }
    # The numbers in the question: what the sheet says now, and what it says once the answer was yes.
    if (($R.asked -join ' ') -cnotmatch 'Armor Class (\d+) to (\d+), speed (\d+) to (\d+)\.') { throw "The question names no numbers: $($R.asked -join ' / ')." }
    $n = @($Matches[1], $Matches[2], $Matches[3], $Matches[4]); Same $R.before.ac $n[0] 'the armor class in the question'; Same $R.before.speed $n[2] 'the speed in the question'
    if ($R.done -eq $true) { Same $R.after.ac $n[1] 'the promised armor class'; Same $R.after.speed $n[3] 'the promised speed' }
    $guid = { param($name) $KmcSuits.Keys | Where-Object { $KmcSuits[$_][0] -ceq $name } | Select-Object -First 1 }; $gifts = Gift-Text (& $guid $Old) (& $guid $New); if ($gifts) { $gifts = " $($gifts.Substring(0, 1).ToUpperInvariant())$($gifts.Substring(1))." }
    # What the row announced stands in the question too, in whole words: the attack and the armor checks.
    $row = @($R.rows | Where-Object { [string]$_ -clike "$New`: put on: *" })[0]; $c = Checks-Said $row; $signed = { param($v) "$(if ($v -gt 0) { '+' })$v" }; $attack = $(if ($row -cmatch 'attack ([+-]\d+)') { " Attack $($Matches[1])." })
    $checks = $(if ($c[0] -eq $c[1] -and $c[1] -eq $c[2]) { if ($c[0]) { " Mobility, Athletics and Stealth $(& $signed $c[0])." } } else { ' ' + (@($(if ($c[0]) { "Mobility $(& $signed $c[0])" } else { '' }), $(if ($c[1]) { "Athletics $(& $signed $c[1])" } else { '' }), $(if ($c[2]) { "Stealth $(& $signed $c[2])" } else { '' }) | Where-Object { $_ }) -join ', ') + '.' })
    $said = @($R.asked | ForEach-Object { (([string]$_ -replace '<[^>]*>', '') -replace '\s+', ' ').Trim() } | Where-Object { $_ -ceq "Put $New on $Animal instead of ${Old}? Armor Class $($n[0]) to $($n[1]), speed $($n[2]) to $($n[3]).$attack$checks$gifts $Old goes back to your inventory." })
    if ($said.Count -ne 1) { throw "The question was $($R.asked -join ' / ')." }
}
function Traded($R, [int]$Price, [bool]$Bought) {
    $sign = $(if ($Bought) { -1 } else { 1 })
    Same $Price $R.price 'the price'; Same ($sign * $Price) $R.deal 'the deal'; Same ([long]$R.before.money + $sign * $Price) $R.after.money 'the gold'
    Same $R.before.money (([string]$R.shownMoney) -replace '\D', '') 'the gold the window shows before'; Same $R.after.money (([string]$R.shownMoneyAfter) -replace '\D', '') 'the gold the window shows after'
    $from, $to = $(if ($Bought) { 'stocked','suits' } else { 'suits','stocked' }); $kind = { param($list, $item) @($list | Where-Object { $_.item -ceq $item }) }
    $gone = @($R.before.$from | Where-Object { $_.id -eq $R.thing }); Same 1 $gone.Count 'the traded suit before'; $item = $gone[0].item
    Same ((Pieces (& $kind $R.before.$from $item)) - 1) (Pieces (& $kind $R.after.$from $item)) "suits left ($from)"; Same ((Pieces (& $kind $R.before.$to $item)) + 1) (Pieces (& $kind $R.after.$to $item)) "suits arrived ($to)"
    Same ((Pieces $R.before.suits) + (Pieces $R.before.stocked)) ((Pieces $R.after.suits) + (Pieces $R.after.stocked)) 'suits in all'
    # Nothing else comes or goes with it, kind by kind.
    foreach ($place in 'suits','stocked') { $rest = { param($list) @($list | Where-Object { $null -ne $_ -and $_.item -cne $item } | Group-Object item | ForEach-Object { "$($_.Name) x$(Pieces $_.Group)" } | Sort-Object) -join ', ' }; Same (& $rest $R.before.$place) (& $rest $R.after.$place) "the other $place" }
    # And piece by piece: the same thing with the same magic on the same wearer.
    foreach ($place in 'suits','stocked') { $rest = { param($list) @($list | Where-Object { $null -ne $_ -and $_.item -cne $item } | ForEach-Object { "$($_.id):$($_.item)x$($_.count):$(Magic $_):$(Get-KmcPlanField $_ 'worn'):$(Get-KmcPlanField $_ 'on')" } | Sort-Object) -join ', ' }; Same (& $rest $R.before.$place) (& $rest $R.after.$place) "the other $place, piece by piece" }
    $came = @($R.after.$to | Where-Object { $_.item -ceq $item -and @($R.before.$to | ForEach-Object { $_.id }) -notcontains $_.id }); foreach ($piece in $came) { Same (Magic $gone[0]) (Magic $piece) 'the magic of the traded suit' }
    # Those of its own kind as well: each is still the same thing with the same magic, on whom it was. Only the pile it came off is one less, and only at a merchant one pile may be one more.
    $line = { param($p) "$($p.item):$(Get-KmcPlanField $p 'worn'):$(Get-KmcPlanField $p 'on'):$(Spell $p)" }; $grew = 0
    foreach ($place in $from, $to) { foreach ($piece in (& $kind $R.before.$place $item)) {
        $now = @($R.after.$place | Where-Object { $_.id -eq $piece.id }); if ($place -ceq $from -and $piece.id -eq $R.thing) { if ($piece.count -gt 1) { Same 1 $now.Count 'the pile it came off'; Same "$(& $line $piece) x$($piece.count - 1)" "$(& $line $now[0]) x$($now[0].count)" 'the pile it came off' }; continue }
        if ($now.Count -ne 1) { throw "Another $item is gone ($place)." }; Same (& $line $piece) (& $line $now[0]) "another $item ($place)"; $more = [int]$now[0].count - [int]$piece.count
        if ($more -eq 1 -and $place -ceq $to -and -not $Bought) { $grew++; Same (Magic $gone[0]) (Magic $piece) 'the magic of the pile it went to' } elseif ($more) { throw "Another $item is $($now[0].count) instead of $($piece.count) ($place)." }
    } }
    Same 1 ($grew + $came.Count) 'the one suit that arrived'
    # The very item goes over; only a table that has one of its kind already may take it into that stack.
    if (@($R.after.$from | Where-Object { $_.id -eq $R.thing }).Count -and $gone[0].count -eq 1) { throw 'The traded suit is still where it was.' }
    # Out of a stack the game splits a new item off, and the stack keeps its identity.
    if ($gone[0].count -gt 1) {
        $new = @($R.after.$to | Where-Object { $_.item -ceq $item -and @($R.before.$to | ForEach-Object { $_.id }) -notcontains $_.id })
        if ($Bought -and ($new.Count -ne 1 -or $new[0].count -ne 1 -or $new[0].id -eq $R.thing -or @($R.after.$from | Where-Object { $_.id -eq $R.thing }).Count -ne 1)) { throw 'No single new suit came off the stack.' }
    }
    # One piece keeps its identity; only on a merchant's table may it go into a stack of its kind, which is then one more.
    elseif (@($R.after.$to | Where-Object { $_.id -eq $R.thing }).Count -ne 1 -and $grew -ne 1) { throw 'Another suit than the chosen one arrived.' }
    Same ($sign * $Price) (([string](@($R.shownDeal) -join '')) -replace '[^\d-]', '') 'the deal the window shows'
    if ($R.trader.ownTable -ne $true -or $R.pick.reached -ne $true -or $R.button.reached -ne $true) { throw 'The trade was not made at that table by its own buttons.' }
    Pictures $R 1
}
# The number of the suit a trade brought into the bags.
function Brought($R) { $had = @($R.before.suits | Where-Object { $null -ne $_ } | ForEach-Object { $_.id }); return [string]@($R.after.suits | Where-Object { $null -ne $_ -and $had -notcontains $_.id })[0].id }
# The catalog as the player is to find it: name, price, weight and the game's own enhancement. Written out here, not taken from the product.
$KmcSuits = [ordered]@{
    '14a227093a21b7f73c8b5fe05329c937' = @('Leather Barding', 40, 30, 0); '1a933910cf6030989a79e3e27a467754' = @('Studded Leather Barding', 100, 40, 0); '5be12256ce91e8322911a0c8d7a3d1b9' = @('Studded Leather Barding +1', 1250, 40, 1)
    '53e859268b33afad169a1474b1aa0653' = @('Studded Leather Barding +2', 4250, 40, 2); 'b2f8995b1ea94be4f526dbb7b4ea383a' = @('Studded Leather Barding +3', 9250, 40, 3); '78d27fca6e096596e89cf22056b5d743' = @('Chain Shirt Barding', 400, 50, 0)
    '290dad4a3d51c1b1b7a1226f6fccf2ad' = @('Breastplate Barding', 800, 60, 0); '140991e7f20188d0db5b06a721749c8d' = @('Breastplate Barding +1', 1950, 60, 1); 'b13fcc277e2441a5ffb36d003bf9ea1b' = @('Breastplate Barding +2', 4950, 60, 2)
    'da97c92b5073976ad9e2037611d7c348' = @('Breastplate Barding +3', 9950, 60, 3); '9ed54d2df18439da00c29efdca719e9a' = @('Full Plate Barding', 6000, 100, 0); '464f3a69800f5f1fc8ce193608eca1e1' = @('Full Plate Barding +1', 7150, 100, 1)
    'db33640e24e63539be9ec990739c9dc5' = @('Full Plate Barding +2', 10150, 100, 2); '41578dd782d10d293291e378b8a222cc' = @('Full Plate Barding +3', 15150, 100, 3)
    'd272b21b7dfaa90f113d846e0587cd85' = @('Studded Leather Barding +4', 16250, 40, 4); '6b2234dd3b0bf60c9b7c2c371f6c96a6' = @('Studded Leather Barding +5', 25250, 40, 5); '2093ef9a7dd679e8054f3ff4c7de02ee' = @('Chain Shirt Barding +1', 1550, 50, 1)
    '4e62cdaed22c203b2ab8f1c67f597e21' = @('Chain Shirt Barding +2', 4550, 50, 2); '5e2bfd4d6c9b09574cf967a5118ca7a0' = @('Chain Shirt Barding +3', 9550, 50, 3); '3754e12f254eec709e10362e81bf24c2' = @('Chain Shirt Barding +4', 16550, 50, 4)
    'c262ab8edbd96f6839b62e477abbc3bd' = @('Chain Shirt Barding +5', 25550, 50, 5); '7182cea3c11ba7f27e4e99cba695c448' = @('Breastplate Barding +4', 16950, 60, 4); '6643dc56cebf0d7aa26e2b613bbc5b7a' = @('Breastplate Barding +5', 25950, 60, 5)
    '4e68fc8c10049c05a963abaa47249a37' = @('Full Plate Barding +4', 22150, 100, 4); 'c8fbf93d233c3685fb7bb8c9feec6682' = @('Full Plate Barding +5', 31150, 100, 5)
    # The four named ones, which nobody sells.
    '9f02805c56462ebf2ee3a783439e6c66' = @('Stagrunner', 2250, 40, 1); '9b5900e0cc020332de6430ac46ee0509' = @('Cartguard', 2950, 60, 1); 'df4f8d2cd280e075d5b3c6e307d66731' = @('The Last Outrider', 18150, 100, 3); 'a8655d77220e123dfc042b590a242ac2' = @('The King''s Courier', 37550, 50, 5)
}
# The four gifts in the words of the list, and what it says of an exchange (guids, or nothing): what comes, then what goes.
$KmcGifts = @{ '9f02805c56462ebf2ee3a783439e6c66' = 'Stealth +5'; '9b5900e0cc020332de6430ac46ee0509' = '+4 on saves against fear'; 'df4f8d2cd280e075d5b3c6e307d66731' = 'cold resistance 10'; 'a8655d77220e123dfc042b590a242ac2' = 'freedom of movement' }
function Gift-Text([string]$Old, [string]$New) { $was = $(if ($Old) { $KmcGifts[$Old] }); $is = $(if ($New) { $KmcGifts[$New] }); if ($was -ceq $is) { return '' }; return (@($(if ($is) { "gains $is" }), $(if ($was) { "loses $was" }) | Where-Object { $_ }) -join ', ') }
function Suit-Of($Look) { return ([string](Worn $Look 'item') -split ':')[-1] }
$KmcMagic = @('', 'a9ea95c5e02f9b7468447bc1010fe152', '758b77a97640fd747abf149f5bf538d0', '9448d3026111d6d49b31fc85e7f3745a', 'eaeb89df5be2b784c96181552414ae5a', '6628f9d77fd07b54c911cd8930c0d531')
# From one visit to the next the party's gold is the same. A plan that pays for a dear suit says so: it fills the purse up to that very price before the purchase.
function Purse($Was, $Is, [string]$What, [int]$Filled = 0) { Same ([Math]::Max([long]$Was.after.money, $Filled)) $Is.before.money "$What, the gold between the visits" }
# And the suits in the bags and on his table are the same pieces with the same magic.
function Onward($Was, $Is, [string]$What) { Same (Suits $Was.after) (Suits $Is.before) "$What, the suits between the visits"; Same (Goods $Was.after) (Goods $Is.before) "$What, his table between the visits" }
# The magic a suit of this kind has, and no other: the game's own enhancement of its number, and of a named suit its gift.
$KmcGiftMagic = @{ '9f02805c56462ebf2ee3a783439e6c66' = 'd64d7aa52626bc24da3906dce17dbc7d'; '9b5900e0cc020332de6430ac46ee0509' = '35c2191e8fb0e1749b79fdb5a4b5e5ed'; 'df4f8d2cd280e075d5b3c6e307d66731' = 'c872314ecfab32949ad2e0eebd834919'; 'a8655d77220e123dfc042b590a242ac2' = '24e28456f0278b345a3f41036a5d8c42' }
function Kind-Magic([string]$Guid) { if (-not $KmcSuits.Contains($Guid)) { throw "Nobody knows a suit $Guid." }; return (@($KmcMagic[$KmcSuits[$Guid][3]], $KmcGiftMagic[$Guid] | Where-Object { $_ } | Sort-Object) -join '+') }
# The books of a whole plan in which suits are only looked at, laid out, traded, put on and taken off: from its first step to its last every piece, its magic and the gold are accounted for.
function Accounted($Run) {
    $last = $null
    foreach ($row in @($Run.steps | Where-Object { $_.do -ceq 'barding' })) {
        $id = [string]$row.id; $r = $row.result; $act = Declared $Run $id 'act'; $kind = Declared $Run $id 'item'; $unit = [string]$Run.units.(Declared $Run $id 'unit').id
        # The animal the plan names, what it wears in its slot as in the bags, and nobody else's clothes or chest touched by any of it.
        foreach ($look in $r.before, $r.after) { Same $unit $look.unit "$id, the books: the animal"; Seated $look "$id, the books"; Same (Elsewhere $r.before) (Elsewhere $look) "$id, the books: other armor and the chest"
            foreach ($x in @($look.suits) + @($look.stocked) | Where-Object { $null -ne $_ }) { $guid = ([string]$x.item -split ':')[-1]; Same (Kind-Magic $guid) (Magic $x) "$id, the books: the magic of $($KmcSuits[$guid][0])" } }
        if ($last) { Same $last.money $r.before.money "$id, the books: the gold since the last step"; Same (Suits $last) (Suits $r.before) "$id, the books: the suits since the last step"; Same (Goods $last) (Goods $r.before) "$id, the books: the table since the last step"; Same (Elsewhere $last) (Elsewhere $r.before) "$id, the books: other armor and the chest since the last step" }; $last = $r.after
        if ($act -cin 'stock','buy','sell') {
            if ($act -cne 'stock') { Same $(if ($act -ceq 'buy') { $KmcSuits[$kind][1] } else { [Math]::Floor($KmcSuits[$kind][1] / 4) }) $r.price "$id, the books: the price" } else { Same (Suits $r.before) (Suits $r.after) "$id, the books: the suits"; $due = $KmcSuits[$kind][1]; Same ([Math]::Max($(if ($due -gt 2000) { $due + 2000 } else { 2000 }), [long]$r.before.money)) $r.after.money "$id, the books: the plan's gold" }
            Entered $r $kind $act $id; continue
        }
        if ($act -cnotin 'look','draw','shelf','purse','wear','off','hide','show') { throw "$id, the books: nobody can account for $act." }
        Same (Goods $r.before) (Goods $r.after) "$id, the books: the table"; if ($act -ceq 'purse') { Same ([Math]::Max(2000, [long]$r.before.money)) $r.after.money "$id, the books: the purse" } else { Same $r.before.money $r.after.money "$id, the books: the gold" }
        $changed = $(if ($act -cin 'wear','off') { @((Worn $r.before 'id'), (Worn $r.after 'id')) } else { @() })
        $all = { param($look) @($look.suits | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count)$(if ($changed -cnotcontains [string]$_.id) { ":$($_.worn):$($_.on)" })" } | Sort-Object) -join ',' }; Same (& $all $r.before) (& $all $r.after) "$id, the books: the suits"
        # What comes off is off everybody. (What goes on is on this animal: Seated.)
        foreach ($x in @($r.after.suits | Where-Object { $null -ne $_ -and $changed -ccontains [string]$_.id -and [string]$_.id -cne (Worn $r.after 'id') })) { if ($x.worn -eq $true -or $x.on) { throw "$id, the books: $($x.item) went from one animal to another." } }
    }
    if (-not $last) { throw 'There are no books to read.' }
}
# What no step of such a plan touches: armor of the game's own with its wearers, and the capital's chest.
function Elsewhere($Look) { return "armor=$(Armors $Look) chest=$(Chest $Look)" }
# One piece of the kind comes to one side and, in a trade, leaves the other; all others stay what they are. Off a pile the game may split a piece with a name of its own.
function Entered($R, [string]$Kind, [string]$Act, [string]$What) {
    $moves = @{ stock = @{ stocked = 1 }; buy = @{ suits = 1; stocked = -1 }; sell = @{ suits = -1; stocked = 1 } }[$Act]
    # A piece that anybody wears is no part of a trade, and stays on whoever has it.
    $line = { param($x) $on = [string](Get-KmcPlanField $x 'on'); "$($x.id):$($x.item)$(if ($on -or (Get-KmcPlanField $x 'worn') -eq $true) { " on $on" })" }
    foreach ($side in @($moves.Keys)) {
        $count = @{}; foreach ($x in @($R.before.$side) | Where-Object { $null -ne $_ }) { $count[(& $line $x)] = -[int]$x.count }; foreach ($x in @($R.after.$side) | Where-Object { $null -ne $_ }) { $count[(& $line $x)] += [int]$x.count }
        $moved = @($count.Keys | Where-Object { $count[$_] -ne 0 }); if ($moved.Count -ne 1 -or $count[$moved[0]] -ne $moves[$side] -or $moved[0] -cnotlike "*:$Kind") { throw "$What, the books: $(@($moved | ForEach-Object { "$_ $($count[$_])" }) -join ', ') ($side)." }
    }
}
function Goods($Look) { return (@($Look.stocked | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count):$(Spell $_)" } | Sort-Object) -join ',') }
# The game's own rows of Oleg (84) and of the capital's smith (16), item and number, sorted, as the untouched game data of 2.1.7b have them.
if (-not (Test-Path variable:KmcTables)) { $KmcTables = @{ 84 = '31f39c2d8d6aec3c7b9ae90181e7fa247d7d01c1277d3cd99cc63090eb472156'; 16 = 'e7786a431574de6102eb3bc4aa551fb516d7a71a1715491fb23e4fdad8b3d3fa' } }
function Digest([string[]]$Rows) { $sha = [Security.Cryptography.SHA256]::Create(); try { return ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Rows -join "`n"))) -replace '-', '').ToLowerInvariant() } finally { $sha.Dispose() } }
# What a merchant's window shows of the suits: just these, each as the catalog has it, and all of the game's own goods beside them:
# as many kinds as the installed game gives him, Oleg 84 and the capital's smith 16, counted there and not on the table the mod has written to.
function Shelf($R, $Wanted, [string]$What, [int]$Goods = 84) {
    $rows = @($R.shelf | Where-Object { $null -ne $_ }); Same (@($Wanted.Keys | Sort-Object | ForEach-Object { "$_ x$($Wanted[$_])" }) -join ', ') (@($rows | ForEach-Object { "$(([string]$_.item -split ':')[-1]) x$($_.count)" } | Sort-Object) -join ', ') $What
    foreach ($row in $rows) {
        $s = $KmcSuits[([string]$row.item -split ':')[-1]]; Same $s[0] $row.name "$What, a name"; Same $s[1] $row.price "$What, the price of $($s[0])"; Same $s[2] ([int]$row.weight) "$What, the weight of $($s[0])"; Same ([int][Math]::Floor($s[1] / 4)) $row.back "$What, the value of $($s[0])"
        if ($row.reached -ne $true -or [string]::IsNullOrEmpty([string]$row.icon) -or [string]$row.text -cnotmatch 'animal companion' -or [string]$row.kind -cnotmatch '^(Light|Medium|Heavy) Barding ' -or [string]$row.name -cnotlike "$(([string]$row.kind -split ' ', 4)[-1]) Barding*") { throw "$What`: $($s[0]) is out of reach, or has no picture or text." }
        Same $KmcMagic[$s[3]] (Magic @{ marks = $row.enchantments }) "$What, the magic of $($s[0])"
        # What the window itself draws: the picture, and the number of a pile. A single one may be without.
        if ($null -eq $row.drawn -or $row.drawn.icon -cne $row.icon -or [string]$row.drawn.number -cne [string]$row.count -and -not ($null -eq $row.drawn.number -and $row.count -eq 1)) { throw "$What`: the window draws $($s[0]) as $(ConvertTo-Json $row.drawn -Compress)." }
    }
    $stood = { param($list) @($list | Where-Object { $null -ne $_ } | Group-Object item | ForEach-Object { "$(([string]$_.Name -split ':')[-1]) x$(Pieces $_.Group)" } | Sort-Object) -join ', ' }
    foreach ($look in 'before','after') { Same (& $stood $rows) (& $stood $R.$look.stocked) "$What, his table $look"; foreach ($x in @($R.$look.stocked | Where-Object { $null -ne $_ })) { Same $KmcMagic[$KmcSuits[([string]$x.item -split ':')[-1]][3]] (Magic $x) "$What, the magic of $($x.item) on his table $look" } }
    if ([int]$R.others.kinds -ne $Goods -or @($R.others.missing).Count) { throw "$What`: of $($R.others.kinds) goods of the game's own, $(@($R.others.missing) -join ', ') changed." }
    Same $KmcTables[$Goods] (Digest @($R.others.rows)) "$What, the game's own rows"
    if ($R.trader.ownTable -ne $true) { throw "$What`: that is not his table." }; Same (Suits $R.before) (Suits $R.after) "$What, the suits in the bags"; Same (Table $R.before) (Table $R.after) "$What, his table while the player looks"; Same $R.before.money $R.after.money "$What, gold"; Pictures $R 1
}
# At any look the animal has the gift of the named suit it wears, once, and no other; and every suit there has the magic of its kind.
$KmcGiftFacts = @{ '9f02805c56462ebf2ee3a783439e6c66' = 'Stealth 5'; '9b5900e0cc020332de6430ac46ee0509' = 'KingsHeartFeature'; 'df4f8d2cd280e075d5b3c6e307d66731' = 'ColdResistance10Feature'; 'a8655d77220e123dfc042b590a242ac2' = 'FreedomOfMovementBuffPermanent' }
function Gifted($Look, [string]$What) {
    Same $KmcGiftFacts[(Suit-Of $Look)] (@($Look.gifts) -join ',') "$What, the gift"
    foreach ($x in @($Look.suits) + @($Look.stocked) | Where-Object { $null -ne $_ }) { $kind = ([string]$x.item -split ':')[-1]; Same (Kind-Magic $kind) (Magic $x) "$What, the magic of $($KmcSuits[$kind][0])" }
}
# The same animal as it was: numbers, suit and the party's gold and suits.
function Kept($Was, $Is, [string]$What) {
    $line = { param($list) @($list | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.item)x$($_.count):$(Get-KmcPlanField $_ 'worn'):$(Get-KmcPlanField $_ 'on'):$(Spell $_)" } | Sort-Object) -join ',' }
    Same (Numbers $Was) (Numbers $Is) "$What, numbers"; Same $Was.money $Is.money "$What, gold"; Same (@($Was.armor) -join ',') (@($Is.armor) -join ',') "$What, armor bonus"
    Same (Worn $Was 'item') (Worn $Is 'item') "$What, worn"; Same (@($Was.training) -join ',') (@($Is.training) -join ',') "$What, training"
    foreach ($n in 'life','finally','hp') { Same (Get-KmcPlanField $Was $n) (Get-KmcPlanField $Is $n) "$What, $n" }
    foreach ($list in 'suits','stocked','stash','armors') { Same (& $line $Was.$list) (& $line $Is.$list) "$What, $list" }
}
# The books of a loading run, from the save to its last step. Each step is at the animal it names, and gold, suits, chest, merchant, ordinary armor and their wearers change by that one
# step and nothing else. What a suit is called may change with the process, so across the load itself it is compared by kind and wearer (Kept).
$KmcColdSteps = [ordered]@{
    'savesuit' = 'cold-off-horse off ownerMount','cold-wear-bear wear riderMount','cold-off-bear off riderMount',"cold-sell sell riderMount $KmcLeatherSuit"; 'savesold' = @(); 'saveworn' = 'loaded-drawn draw riderMount','cold-off-bear off riderMount','cold-drawn draw riderMount'; 'savetrain' = 'cold-off-bear off riderMount','cold-wear-bear wear riderMount'
    'saveshop' = 'loaded-shelf shelf ownerMount','cold-buy buy ownerMount 1a933910cf6030989a79e3e27a467754','cold-shelf shelf ownerMount'
    'saveplay' = 'cold-off-bear off riderMount','cold-wear-horse wear ownerMount','cold-off-horse off ownerMount','cold-sell sell ownerMount 1a933910cf6030989a79e3e27a467754','cold-buy buy ownerMount 1a933910cf6030989a79e3e27a467754','cold-shelf shelf ownerMount'
    'savegifts' = 'cold-off-bear off riderMount','cold-wear-bear wear riderMount','cold-wear-horse wear ownerMount','cold-wear-outrider wear ownerMount','cold-off-horse off ownerMount','cold-bare-bear off riderMount' }
function Onto-Load([string]$Producer, $Horse, $Bear, $Rows, $First) {
    if ([string]$Horse.unit -ceq [string]$Bear.unit) { throw 'The two animals of the save are one.' }
    # What each animal is as soon as the load has settled, before a wait, a dismount or a mounting could put anything right.
    if ($null -ne $First) { foreach ($x in @('horse', $Horse), @('bear', $Bear)) { $look = $First.($x[0]); Same $x[1].unit $look.unit "the first look at the $($x[0]), the animal"; Seated $look "the first look at the $($x[0])"; Kept $x[1] $look "the first look at the $($x[0])" } }
    elseif ($Producer -cmatch '-save(play|gifts|worn)-') { throw 'The loading run does not say what the animals were as soon as it had settled.' }
    foreach ($id in 'loaded-horse','loaded-bear') { foreach ($look in (Looks $Rows.$id $id)) { Seated $look $id }; Unmoved $Rows.$id $id }
    if ($Producer -cnotmatch '-(save[a-z]+)-0[1-4]$' -or -not $KmcColdSteps.Contains($Matches[1])) { return }
    $steps = @(foreach ($line in @('loaded-horse look ownerMount','loaded-bear look riderMount') + @($KmcColdSteps[$Matches[1]])) { $p = $line -split ' '; [pscustomobject]@{ id = $p[0]; act = $p[1]; unit = $p[2]; item = $(if ($p.Count -gt 3) { $p[3] } else { '' }) } })
    Same (@($steps | ForEach-Object { $_.id }) -join ',') (@($Rows.PSObject.Properties.Name) -join ',') 'the steps of the loading run'; foreach ($s in $steps) { Same $s.act $Rows.($s.id).act "$($s.id), what it does" }
    $run = [pscustomobject]@{ plan = [pscustomobject]@{ steps = $steps }; units = [pscustomobject]@{ ownerMount = [pscustomobject]@{ id = $Horse.unit }; riderMount = [pscustomobject]@{ id = $Bear.unit } }; steps = @($steps | ForEach-Object { [pscustomobject]@{ id = $_.id; do = 'barding'; result = $Rows.($_.id) } }) }
    Accounted $run; Steady $run
}
# At the save the one suit is on the dead Horse and the other in the chest, each the one that was bought for it, whichever animal is looked at.
function SavedDead([scriptblock]$Said) {
    $on = [string](& $Said 'wear-horse').after.worn.id; $laid = [string](& $Said 'buy-2').thing; if (-not $on -or -not $laid -or $on -ceq $laid) { throw 'The two suits of the save are not two.' }
    $horse = (& $Said 'wear-horse').after.unit
    foreach ($id in 'horse-at-save','bear-at-save') { foreach ($look in (Looks (& $Said $id) $id)) {
        Seated $look $id; Same $on (@($look.suits | ForEach-Object { $_.id }) -join ',') "$id, the suit in the bags, by name"; Same $laid (@($look.stash | ForEach-Object { $_.id }) -join ',') "$id, the suit in the chest, by name"
        Same "True:$horse" "$($look.suits[0].worn):$($look.suits[0].on)" "$id, who wears it"
    } }
}
# What an animal may wear, and how often its owner took the feat.
function Trained($Look, [string]$Kinds, [int]$Rank, [string]$What) {
    Same $Kinds (@('Light','Medium','Heavy' | Where-Object { @($Look.training) -ccontains $_ }) -join ',') "$What, training"; Same $Rank $Look.trainingRank "$What, the owner's feats"
}
# What a loading run did with the suits: first what each kind of save is about, then the books of all of it.
function Assert-KmcBardingCold([string]$Producer, $Rows, $Steps, $First = $null) {
    Cold-Story $Producer $Rows $Steps; $at = { param($id) (@($Steps | Where-Object { $_.id -ceq $id }))[0].result.after }; Onto-Load $Producer (& $at 'horse-at-save') (& $at 'bear-at-save') $Rows $First
}
function Cold-Story([string]$Producer, $Rows, $Steps) {
    $said = { param($id) (@($Steps | Where-Object { $_.id -ceq $id }))[0].result }
    if ($null -eq $Rows) { throw 'The loading run says nothing of the suit.' }
    $horse = (& $said 'horse-at-save').after; $bear = (& $said 'bear-at-save').after
    Kept $horse $Rows.'loaded-horse'.after 'the loaded Horse'; Kept $bear $Rows.'loaded-bear'.after 'the loaded Bear'
    # Nothing was earned or spent between the last trade and the save.
    $dead = $Producer -clike '*-savedead-*'; $trade = $(if ($dead) { 'buy-2' } elseif ($Producer -clike '*-savesold-*') { 'sell' } elseif ($Producer -clike '*-saveshop-*') { 'sell-leather' } elseif ($Producer -clike '*-saveplay-*') { 'buy-studded' } elseif ($Producer -clike '*-savegifts-*') { 'buy-outrider' } else { 'buy' })
    foreach ($look in $horse, $bear) { Same (& $said $trade).after.money $look.money 'the gold at the save' }
    $names = @($Rows.PSObject.Properties.Name) -join ','
    # Every look before the save and after the load, at the animal its step names.
    function Strictly { foreach ($id in @('horse-at-save','bear-at-save') + @($names -split ',')) { $row = $(if ($id -clike '*-at-save') { & $said $id } else { $Rows.$id }); foreach ($look in (Looks $row $id)) { Seated $look $id; if ($id -cmatch 'horse|bear') { Same $(if ($Matches[0] -ceq 'horse') { $horse.unit } else { $bear.unit }) $look.unit "$id, the animal" } } } }
    if ($Producer -clike '*-savesold-*') { if ($names -cne 'loaded-horse,loaded-bear' -or $null -ne $Rows.'loaded-horse'.after.worn -or @($Rows.'loaded-horse'.after.suits).Count) { throw 'The sold suit is back, or more was done.' }; Stand $Rows.'loaded-horse'.after.stocked "${KmcLeatherSuit}x1" 'the table after the load'; Strictly; return }
    if ($Producer -clike '*-saveworn-*') {
        # The animal of the plan, whichever it is, in its suit after the load, and without it.
        if ($names -cne 'loaded-horse,loaded-bear,loaded-drawn,cold-off-bear,cold-drawn') { throw "The loading run did $names." }
        . (Join-Path $PSScriptRoot 'BardingDrawnChecks.ps1')
        One $Rows.'loaded-drawn'.drawn 'Light/Leather' 'after the load'; Lies $Rows.'loaded-drawn' 'after the load'; None $Rows.'cold-drawn'.drawn 'after the load, the suit off'
        foreach ($k in 'loaded-drawn','cold-drawn') { Same $bear.unit $Rows.$k.drawn.unit "$k, the animal"; Same $(if ($k -ceq 'loaded-drawn') { $KmcLeatherSuit } else { '' }) $Rows.$k.drawn.wears "$k, the suit" }; $kindsOf = @{ bear = 'a207eff7953731b44acf1a3fa4354c2d'; boar = '3eb6ad60c8b9fe34fafa32e1f429ff5b'; dog = '918939943bf32ba4a95470ea696c2ba5'; wolf = 'eab864d9ca3415644a792792fd81bf87'; ekunwolf = 'ef4e6551044872b4cb99dff10f707971'; elk = '8e43d402ca1a2ad44ac9d2c9fe99f32c'; smilodon = '8a6986e17799d7d4b90f0c158b31c5b9'; leopard = '54cf380dee486ff42b803174d1b9da1b'; monitorlizard = '57381165c3f4b4740a872e54f62c3a14' }
        $which = $(if ($Producer -cmatch '-bearboar-([a-z]+)-saveworn-') { $kindsOf[$Matches[1]] }); if (-not $which) { throw "No animal is known for $Producer." }; foreach ($k in 'loaded-drawn','cold-drawn') { Same $which $Rows.$k.drawn.kind "$k, the kind of animal" }
        foreach ($k in 'loaded-drawn','cold-drawn') { foreach ($f in 'parts','renderers') { Same $(if ($k -ceq 'loaded-drawn') { 1 } else { 0 }) $Rows.$k.service.$f "$k, armors in the whole game" }; Same 0 $Rows.$k.service.refusals "$k, armors refused" }
        $id = Worn $Rows.'loaded-bear'.after 'id'; $o = $Rows.'cold-off-bear'; Same (Worn $bear 'item') (Worn $Rows.'loaded-bear'.after 'item') 'the suit after the load'
        foreach ($step in $names -split ',') { foreach ($look in (Looks $Rows.$step $step)) { Seated $look $step; Stand $look.suits "${KmcLeatherSuit}x1" "$step, the bags"; Same $id (@($look.suits | ForEach-Object { $_.id }) -join ',') "$step, the one suit"; Same $horse.money $look.money "$step, the gold" } }
        Moved $o 'the suit taken off' '' $id ''; Same (Numbers (& $said 'bare').after) (Numbers $o.after) 'the animal without the suit'; Strictly; return
    }
    if ($Producer -clike '*-saveplay-*') {
        # The same suit through the load, off the Bear, on the Horse, over the counter and back; the other one stays in the bags all the while.
        if ($names -cne 'loaded-horse,loaded-bear,cold-off-bear,cold-wear-horse,cold-off-horse,cold-sell,cold-buy,cold-shelf') { throw "The loading run did $names." }
        $studded = '1a933910cf6030989a79e3e27a467754'; $l = $Rows.'loaded-bear'.after; $id = Worn $l 'id'; $other = [string]@($l.suits | Where-Object { [string]$_.id -cne $id })[0].id; $both = @($id, $other | Sort-Object) -join ','; $last = $null
        foreach ($step in $names -split ',') {
            foreach ($look in (Looks $Rows.$step $step)) { Seated $look $step; if ($step -cnotin 'cold-sell','cold-buy','cold-shelf') { Same $both (@($look.suits | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') "$step, the two suits"; Stand $look.suits "${KmcLeatherSuit}x1,${studded}x1" "$step, the bags" } }
            if ($last) { Same $last.money $Rows.$step.before.money "$step, the gold since the last step"; Same (Suits $last) (Suits $Rows.$step.before) "$step, the suits since the last step"; Same (Table $last) (Table $Rows.$step.before) "$step, the merchant since the last step" }; $last = $Rows.$step.after
        }
        if ($l.worn.wielder -ne $true -or [string]$l.worn.item -cnotlike "*:$studded") { throw 'The loaded Bear does not wear the studded suit.' }
        $o = $Rows.'cold-off-bear'; Moved $o 'off the Bear' '' $id ''; Same (Numbers (& $said 'bare').after) (Numbers $o.after) 'the Bear without the suit'
        $w = $Rows.'cold-wear-horse'; Offered $w 'Studded Leather Barding' 'on the Horse'; Moved $w 'on the Horse' $id '' '3'; Same ([int]$w.before.ac + 3) $w.after.ac 'the Horse, armor class'; foreach ($n in 'mobility','athletics','stealth') { Same ([int]$w.before.$n - 1) $w.after.$n "the Horse, $n" }; Same $w.before.speed $w.after.speed 'the Horse, speed'
        Moved $Rows.'cold-off-horse' 'off the Horse' '' $id ''; Same (Numbers $w.before) (Numbers $Rows.'cold-off-horse'.after) 'the Horse without the suit'
        Traded $Rows.'cold-sell' 25 $false; Same $id $Rows.'cold-sell'.thing 'the suit that is sold'; Traded $Rows.'cold-buy' 100 $true; Shelf $Rows.'cold-shelf' @{ $KmcLeatherSuit = 1; $studded = 1 } 'the shelf at the end'
        Stand $Rows.'cold-shelf'.after.suits "${KmcLeatherSuit}x1,${studded}x1" 'the bags at the end'; Same ([long]$l.money + 25 - 100) $Rows.'cold-shelf'.after.money 'the gold at the end'; return
    }
    if ($Producer -clike '*-savegifts-*') {
        # Each gift is there once after the load, goes with its suit to another animal, and nothing of it stays: The King's Courier on the Horse, Cartguard on the Bear, Stagrunner and The Last Outrider in the bags.
        if ($names -cne 'loaded-horse,loaded-bear,cold-off-bear,cold-wear-bear,cold-wear-horse,cold-wear-outrider,cold-off-horse,cold-bare-bear') { throw "The loading run did $names." }
        $stag, $cart, $out, $free = '9f02805c56462ebf2ee3a783439e6c66','9b5900e0cc020332de6430ac46ee0509','df4f8d2cd280e075d5b3c6e307d66731','a8655d77220e123dfc042b590a242ac2'; $l = $Rows.'loaded-bear'.after; $of = @{}; foreach ($x in $l.suits) { $of[([string]$x.item -split ':')[-1]] = [string]$x.id }; $all = @($of.Values | Sort-Object) -join ','; $last = $null
        foreach ($step in $names -split ',') {
            foreach ($look in (Looks $Rows.$step $step)) { Gifted $look $step; Stand $look.suits "${cart}x1,${stag}x1,${free}x1,${out}x1" "$step, the bags"; Same $all (@($look.suits | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') "$step, the four suits"; Stand $look.stocked '' "$step, his table"; Same $horse.money $look.money "$step, the gold" }
            if ($last) { Same (Suits $last) (Suits $Rows.$step.before) "$step, the suits since the last step" }; $last = $Rows.$step.after
        }
        Same $free (Suit-Of $Rows.'loaded-horse'.after) 'the suit of the loaded Horse'; Same $cart (Suit-Of $l) 'the suit of the loaded Bear'; $bareHorse = (& $said 'bare-horse').after; $bareBear = (& $said 'bare').after
        Moved $Rows.'cold-off-bear' 'Cartguard off the Bear' '' $of[$cart] ''; Same (Numbers $bareBear) (Numbers $Rows.'cold-off-bear'.after) 'the Bear without the suit'
        $r = $Rows.'cold-wear-bear'; Offered $r 'Stagrunner' 'on the Bear'; Moved $r 'on the Bear' $of[$stag] '' '4'; Same ([int]$bareBear.ac + 4) $r.after.ac 'the Bear in Stagrunner, armor class'; Same ([int]$bareBear.stealth + 5) $r.after.stealth 'the Bear in Stagrunner, stealth'; foreach ($n in 'speed','mobility','athletics') { Same $bareBear.$n $r.after.$n "the Bear in Stagrunner, $n" }
        $r = $Rows.'cold-wear-horse'; Offered $r 'Cartguard' 'on the Horse'; Question $r "The King's Courier" 'Cartguard' ([string]$r.animal); Moved $r 'on the Horse' $of[$cart] $of[$free] '7'; Same ([int]$bareHorse.ac + 7) $r.after.ac 'the Horse in Cartguard, armor class'; Same ([int]$bareHorse.speed - 15) $r.after.speed 'the Horse in Cartguard, speed'; foreach ($n in 'mobility','athletics','stealth') { Same ([int]$bareHorse.$n - 3) $r.after.$n "the Horse in Cartguard, $n" }
        $r = $Rows.'cold-wear-outrider'; Offered $r 'The Last Outrider' 'on the Horse, the last'; Question $r 'Cartguard' 'The Last Outrider' ([string]$r.animal); Moved $r 'on the Horse, the last' $of[$out] $of[$cart] '12'; Same ([int]$bareHorse.ac + 12) $r.after.ac 'the Horse in The Last Outrider, armor class'; Same ([int]$bareHorse.speed - 15) $r.after.speed 'the Horse in The Last Outrider, speed'
        Moved $Rows.'cold-off-horse' 'The Last Outrider off the Horse' '' $of[$out] ''; Same (Numbers $bareHorse) (Numbers $Rows.'cold-off-horse'.after) 'the Horse without a suit'
        Moved $Rows.'cold-bare-bear' 'Stagrunner off the Bear' '' $of[$stag] ''; Same (Numbers $bareBear) (Numbers $Rows.'cold-bare-bear'.after) 'the Bear without a suit'; Strictly; return
    }
    if ($Producer -clike '*-saveshop-*') {
        if ($names -cne 'loaded-horse,loaded-bear,loaded-shelf,cold-buy,cold-shelf') { throw "The loading run did $names." }
        $leather = '14a227093a21b7f73c8b5fe05329c937'; $studded = '1a933910cf6030989a79e3e27a467754'
        # One left is one left, and of a kind that was bought out only what was sold to him is there, as is the magic suit he bought.
        Shelf $Rows.'loaded-shelf' @{ $leather = 1; $studded = 1; '140991e7f20188d0db5b06a721749c8d' = 1 } 'the shelf after the load'; Same $horse.money $Rows.'cold-buy'.before.money 'the gold before the last purchase'; Traded $Rows.'cold-buy' 100 $true; Purse $Rows.'cold-buy' $Rows.'cold-shelf' 'the last shelf'; Shelf $Rows.'cold-shelf' @{ $leather = 1; '140991e7f20188d0db5b06a721749c8d' = 1 } 'the shelf after the last one'; Strictly
        Same 1 @($Rows.'loaded-horse'.after.suits | Where-Object { [string]$_.item -clike "*$leather" }).Count 'leather suits in the bags'
        # Nothing comes or goes between two steps of the loading run: gold, suits and the merchant, piece by piece.
        $last = $null; foreach ($step in 'loaded-horse','loaded-bear') { $r = $Rows.$step; Same (Suits $r.before) (Suits $r.after) "$step, the suits while it is looked at"; Same (Table $r.before) (Table $r.after) "$step, the merchant while it is looked at" }
        foreach ($step in $names -split ',') { if ($last) { Same $last.money $Rows.$step.before.money "$step, the gold since the last step"; Same (Suits $last) (Suits $Rows.$step.before) "$step, the suits since the last step"; Same (Table $last) (Table $Rows.$step.before) "$step, the merchant since the last step" }; $last = $Rows.$step.after }
        return
    }
    if ($dead) {
        SavedDead $said
        # Loaded dead in its suit; a rest leaves this mod's Horse dead in it, and the revival of the game's spells raises it in the same one, once. The suit in the chest is one, before and after.
        if ($names -cne 'loaded-horse,loaded-bear,cold-sleep,cold-raise,cold-off-horse,cold-fetch') { throw "The loading run did $names." }
        $l = $Rows.'loaded-horse'.after; $rest = $Rows.'cold-sleep'; $s = $Rows.'cold-raise'; $o = $Rows.'cold-off-horse'; $f = $Rows.'cold-fetch'
        Same 'Dead/True' "$($l.life)/$($l.finally)" 'the loaded Horse'; Same 'Dead/True' "$($s.during.dead.life)/$($s.during.dead.finally)" 'the Horse before it is raised'; Same 'False/Dead/True/Dead/True' "$($rest.during.raises)/$($rest.during.dead.life)/$($rest.during.dead.finally)/$($rest.after.life)/$($rest.after.finally)" 'the Horse over the rest'
        if ($null -eq $l.worn -or $l.worn.wielder -ne $true -or $l.worn.listed -ne $true) { throw 'The loaded Horse does not wear its suit.' }
        Same 'Conscious/False/True' "$($s.after.life)/$($s.after.finally)/$($s.after.whole)" 'the raised Horse'; Same (Numbers (& $said 'wear-horse').after) (Numbers $s.after) 'the raised Horse, numbers'
        foreach ($look in $l, $s.after) { Same '2' (@($look.armor) -join ',') 'the armor bonus of the Horse'; Same $l.worn.id (Worn $look 'id') 'the suit of the Horse'; Stand $look.suits "${KmcLeatherSuit}x1" 'the bags'; Stand $look.stash "${KmcLeatherSuit}x1" 'the chest' }
        Moved $o 'taking the suit off' '' ([string]$l.worn.id) ''; Same (Numbers (& $said 'bare').after) (Numbers $o.after) 'the Horse without its suit'
        # In this one process both suits keep their names: the one that was worn and the one from the chest, each once, from the load to the end.
        $both = @([string]$l.worn.id, [string]@($l.stash)[0].id | Sort-Object); if ($both[0] -ceq $both[1]) { throw 'The worn suit and the one in the chest are one.' }
        # Every look of the loading run, the Bear's too: the bags hold the one, the chest the other, and the Horse wears its own until it is taken off.
        $on = $true
        foreach ($step in $names -split ',') {
            Same @{ 'loaded-horse' = 'look'; 'loaded-bear' = 'look'; 'cold-sleep' = 'sleep'; 'cold-raise' = 'raise'; 'cold-off-horse' = 'off'; 'cold-fetch' = 'fetch' }[$step] $Rows.$step.act "$step, what it does"
            foreach ($look in (Looks $Rows.$step $step)) {
                Seated $look $step; Same $(if ($step -ceq 'loaded-bear') { $bear.unit } else { $horse.unit }) $look.unit "$step, the animal"; if ($step -ceq 'cold-off-horse' -and [object]::ReferenceEquals($look, $o.after)) { $on = $false }; if ([object]::ReferenceEquals($look, $f.after)) { continue }
                Same $l.worn.id (@($look.suits | ForEach-Object { $_.id }) -join ',') "$step, the suit in the bags, by name"; Same @($l.stash)[0].id (@($look.stash | ForEach-Object { $_.id }) -join ',') "$step, the suit in the chest, by name"
                Stand $look.suits "${KmcLeatherSuit}x1" "$step, the bags, one by one"; Stand $look.stash "${KmcLeatherSuit}x1" "$step, the chest, one by one"
                Same $(if ($on) { "True:$($l.unit)" } else { 'False:' }) "$($look.suits[0].worn):$($look.suits[0].on)" "$step, who wears it"
            }
        }
        Stand $f.after.suits "${KmcLeatherSuit}x1,${KmcLeatherSuit}x1" 'both suits at the end, one by one'
        Same ($both -join ',') (@($f.after.suits | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') 'both suits at the end, by name'
        Same @($l.stash)[0].id $f.thing 'the suit from the chest'; Same 0 @($f.after.stash).Count 'the chest at the end'; Same 2 @($f.after.suits).Count 'the bags at the end'; Same 0 @($f.after.suits | Where-Object { $_.worn }).Count 'worn suits at the end'
        Same $horse.money $f.after.money 'the gold at the end'; return
    }
    if ($Producer -clike '*-savetrain-*') {
        # The Bear still knows what the feats taught it: the breastplate is on, comes off and goes on again.
        if ($names -cne 'loaded-horse,loaded-bear,cold-off-bear,cold-wear-bear') { throw "The loading run did $names." }
        $l = $Rows.'loaded-bear'.after; $o = $Rows.'cold-off-bear'; $n = $Rows.'cold-wear-bear'
        foreach ($look in $l, $o.after, $n.after) { Trained $look 'Light,Medium' 2 'the Bear after the load'; Stand $look.suits "${KmcBreastplateSuit}x1" 'the bags'; Same $horse.money $look.money 'the gold' }
        if ($null -eq $l.worn -or $l.worn.wielder -ne $true -or $l.worn.listed -ne $true) { throw 'The loaded Bear does not wear its suit.' }
        Moved $o 'taking the suit off' '' ([string]$l.worn.id) ''; Offered $n 'Breastplate Barding' 'the suit again'; if ($n.done -ne $true) { throw 'The breastplate did not go on again.' }
        Same $l.worn.id $n.after.worn.id 'the suit again'; Same (Numbers $l) (Numbers $n.after) 'the Bear in its suit again'; Same (Attacks $l) (Attacks $o.after) 'the attacks without the suit'; Same (Attacks $l) (Attacks $n.after) 'the attacks in it again'
        Strictly; return
    }
    if ($names -cne 'loaded-horse,loaded-bear,cold-off-horse,cold-wear-bear,cold-off-bear,cold-sell') { throw "The loading run did $names." }
    $w = $Rows.'loaded-horse'.after.worn; if ($null -eq $w -or $w.wielder -ne $true -or $w.listed -ne $true) { throw 'The loaded Horse does not wear its suit.' }
    foreach ($id in 'cold-off-horse','cold-wear-bear','cold-off-bear') { $r = $Rows.$id; Listed $r $(if ($id -clike '*wear*') { 'Leather Barding: put on: AC +2' } else { 'Leather Barding: worn, take off' }) $id; if ($r.done -ne $true) { throw "$id did not happen." }; Same $w.id $r.thing "$id, the suit"; Pictures $r 2; Same 1 @($r.after.suits).Count "$id, suits"; Same $horse.money $r.after.money "$id, gold" }
    Same (Numbers (& $said 'bare').after) (Numbers $Rows.'cold-off-horse'.after) 'the Horse without its suit'
    $on = $Rows.'cold-wear-bear'; Same ([int]$on.before.ac + 2) $on.after.ac 'the Bear''s armor class'; Same '2' (@($on.after.armor) -join ',') 'the Bear''s armor bonus'
    foreach ($n in 'touch','speed','mobility','athletics','stealth','attack','weapon') { Same $on.before.$n $on.after.$n "the Bear's $n" }; Same (Attacks $on.before) (Attacks $on.after) 'the Bear''s attacks'
    Same (Numbers $on.before) (Numbers $Rows.'cold-off-bear'.after) 'the Bear without the suit'
    Same $w.id $Rows.'cold-sell'.thing 'the sold suit'; Traded $Rows.'cold-sell' 10 $false; Same 0 @($Rows.'cold-sell'.after.suits).Count 'suits left'; Same $horse.money $Rows.'cold-sell'.before.money 'the gold before the last sale'
    # Everywhere the one suit there is, and it is the one the Horse wears.
    foreach ($look in @(@($horse, $horse.worn.id, 'at the save'), @($bear, $horse.worn.id, 'at the save, beside the Bear'), @($Rows.'loaded-horse'.after, $w.id, 'after the load'), @($Rows.'loaded-bear'.after, $w.id, 'after the load, beside the Bear'))) {
        Stand $look[0].stocked '' "the table $($look[2])"; Stand $look[0].suits "${KmcLeatherSuit}x1" "the bags $($look[2])"; Same $look[1] $look[0].suits[0].id "the suit $($look[2])"
    }
    Stand $Rows.'cold-sell'.after.stocked "${KmcLeatherSuit}x1" 'the table after the sale'; Strictly
}
