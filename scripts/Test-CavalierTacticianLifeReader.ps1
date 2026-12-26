[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Synthetic reader cases for the Sprint 03A Tactician life run (cavalier-tactician-life). Only the live game produces
# qualification evidence; these cases prove that the reader derives its expectations from the recorded native facts and fails
# each broken fact by its own named check.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }

# ---------------------------------------------------------------------------------------------------------------------------------
# Writer/reader field agreement. The writer model is extracted from the C# source of the life driver and the helpers it calls: per
# record type, every JObject key the writer sets (initializer keys at the record's own brace depth and indexed assignments to its
# variable), and per evidence path, which writer produces the nested record. The valid synthetic evidence below is projected onto
# exactly those fields (a field the test supplies but the writer never writes is dropped; a written field the test does not supply
# fails the test), so a field the reader needs at a path where the driver does not write it fails the valid case under strict mode.
# Separately, every property name the life reader and its helpers read (PowerShell AST) must be written by some life-path writer
# or be one of the named request, source or shared fixture fields. Only the combatFixture.tactician subtree is modelled; the shared
# fixture fields are the ones the share and swift readers read from the same fixture writer (native PASS rows 28 and 30).
$diagDir = Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics'
function Read-Source([string]$Name) { [IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $diagDir $Name))) }
$script:MaskCache = @{}
# The text with comments blanked and string and character literal contents replaced, same length (so indices agree).
function Get-Masked([string]$Text) {
    if ($script:MaskCache.ContainsKey($Text)) { return $script:MaskCache[$Text] }
    $c = $Text.ToCharArray(); $n = $c.Length; $i = 0
    while ($i -lt $n) {
        $ch = $c[$i]
        if ($ch -eq [char]'/' -and $i + 1 -lt $n -and $c[$i + 1] -eq [char]'/') { while ($i -lt $n -and $c[$i] -ne [char]"`n") { $c[$i] = ' '; $i++ }; continue }
        if ($ch -eq [char]'"' -or $ch -eq [char]"'") {
            $i++
            while ($i -lt $n -and $c[$i] -ne $ch) { if ($c[$i] -eq [char]'\') { $c[$i] = 'x'; $i++ }; $c[$i] = 'x'; $i++ }
            $i++; continue
        }
        $i++
    }
    $script:MaskCache[$Text] = -join $c
    return $script:MaskCache[$Text]
}
function Find-Close([string]$Masked, [int]$Open, [char]$O, [char]$C) {
    $depth = 0
    for ($i = $Open; $i -lt $Masked.Length; $i++) {
        if ($Masked[$i] -eq $O) { $depth++ } elseif ($Masked[$i] -eq $C) { $depth--; if ($depth -eq 0) { return $i } }
    }
    throw "Unbalanced $O at $Open."
}
# The body of one declared method (block or expression body), as text and mask.
function Get-Body([string]$Text, [string]$Method) {
    $m = Get-Masked $Text
    $decl = [regex]::Matches($m, '(?m)^[ \t]*(?:private|internal|public)[^;{}=\r\n]*?\b' + $Method + '\s*\(')
    if ($decl.Count -ne 1) { throw "Writer $Method is declared $($decl.Count) times." }
    $i = (Find-Close $m ($decl[0].Index + $decl[0].Length - 1) '(' ')') + 1
    while ([char]::IsWhiteSpace($m[$i])) { $i++ }
    if ($m[$i] -eq [char]'{') { $end = Find-Close $m $i '{' '}'; $start = $i }
    elseif ($m.Substring($i, 2) -ceq '=>') {
        $start = $i + 2; $depth = 0; $end = $start
        while ($true) { $ch = $m[$end]; if ('({['.Contains($ch)) { $depth++ } elseif (')}]'.Contains($ch)) { $depth-- } elseif ($ch -eq [char]';' -and $depth -eq 0) { break }; $end++ }
    }
    else { throw "Writer $Method has no body." }
    return @{ Text = $Text.Substring($start, $end - $start + 1); Masked = $m.Substring($start, $end - $start + 1) }
}
# Keys at the record's own depth of the initializer whose '{' is at Open.
function Get-InitKeys($Body, [int]$Open) {
    $close = Find-Close $Body.Masked $Open '{' '}'
    $keys = foreach ($k in [regex]::Matches($Body.Text, '\["(\w+)"\]\s*=(?!=)')) {
        if ($k.Index -le $Open -or $k.Index -ge $close -or $Body.Masked[$k.Index] -ne [char]'[') { continue }
        $inner = $Body.Masked.Substring($Open, $k.Index - $Open)
        if (($inner.Split('{').Count - 1) - ($inner.Split('}').Count - 1) -eq 1) { $k.Groups[1].Value }
    }
    return ,([string[]]@($keys))
}
# The first new JObject { after the n-th live match of the anchor.
function Get-AnchorInitKeys($Body, [string]$Anchor, [int]$Nth = 0) {
    $hits = @([regex]::Matches($Body.Text, $Anchor) | Where-Object { $Body.Masked[$_.Index] -ceq $Body.Text[$_.Index] })
    if ($hits.Count -le $Nth) { throw "Anchor $Anchor not found." }
    $from = $hits[$Nth].Index
    $o = [regex]::Match($Body.Masked.Substring($from), 'new JObject\s*\{')
    if (!$o.Success) { throw "No record after anchor $Anchor." }
    return Get-InitKeys $Body ($from + $o.Index + $o.Length - 1)
}
# A variable's record: its initializer (if any) and every indexed assignment to it.
function Get-VarKeys($Body, [string]$Var) {
    $keys = New-Object 'System.Collections.Generic.List[string]'
    $init = [regex]::Match($Body.Masked, '\bvar\s+' + $Var + '\s*=\s*new JObject\s*\{')
    if ($init.Success) { foreach ($k in (Get-InitKeys $Body ($init.Index + $init.Length - 1))) { $keys.Add($k) } }
    foreach ($k in [regex]::Matches($Body.Text, '\b' + $Var + '\["(\w+)"\]\s*=(?!=)')) { if ($Body.Masked[$k.Index] -ceq $Var[0]) { $keys.Add($k.Groups[1].Value) } }
    foreach ($k in [regex]::Matches($Body.Text, '\b' + $Var + '\.Add\(\s*"(\w+)"\s*,')) { if ($Body.Masked[$k.Index] -ceq $Var[0]) { $keys.Add($k.Groups[1].Value) } }
    if ($keys.Count -eq 0) { throw "Record $Var writes nothing." }
    return ,([string[]]@($keys | Select-Object -Unique))
}
# The writer named on the right of a live assignment (or initializer entry) matching Pattern: the first Tactician* call before the
# statement or entry ends; Array when the value is a new JArray of that writer's records.
function Resolve-Writer($Body, [string]$Pattern) {
    $hits = @([regex]::Matches($Body.Text, $Pattern) | Where-Object { $Body.Masked[$_.Index] -ceq $Body.Text[$_.Index] })
    if ($hits.Count -ne 1) { throw "Binding $Pattern is written $($hits.Count) times." }
    $rest = $Body.Text.Substring($hits[0].Index + $hits[0].Length)
    $stop = [regex]::Match($rest, ';|\["')
    $rhs = if ($stop.Success) { $rest.Substring(0, $stop.Index) } else { $rest }
    $w = [regex]::Match($rhs, '\b(Tactician\w+)\s*\(')
    return @{ Writer = $(if ($w.Success) { $w.Groups[1].Value } else { $null }); Array = ($rhs -match '^\s*new JArray\('); Rhs = $rhs }
}
function Union([string[][]]$Sets) { ,([string[]]@($Sets | ForEach-Object { $_ } | Select-Object -Unique)) }

function Get-WriterModel([string]$LifeSrc, [string]$TacSrc, [string]$FixSrc) {
    $life = Get-Body $LifeSrc 'TacticianLife'
    $cast = Get-Body $TacSrc 'TacticianCast'
    $facts = Get-Body $TacSrc 'TacticianFacts'
    $lifeUnit = Get-Body $LifeSrc 'TacticianLifeUnit'
    $cmd = Get-Body $LifeSrc 'TacticianLifeCmd'
    $phase = Get-Body $LifeSrc 'TacticianLifePhase'
    $place = Get-Body $LifeSrc 'TacticianLifePlace'
    # TacticianHires delegates to the shared CavalierHires (Sprint 03B), passing the tactician record as its into record.
    $tacHires = Get-Body $TacSrc 'TacticianHires'
    $hires = Get-Body $TacSrc 'CavalierHires'
    $expiries = Get-Body $TacSrc 'TacticianExpiries'
    $S = @{}
    $S.Unit = Get-AnchorInitKeys $facts 'return new JObject'
    if ($lifeUnit.Masked -notmatch '\bTacticianFacts\(') { throw 'TacticianLifeUnit no longer extends TacticianFacts.' }
    $S.LifeUnit = Union @($S.Unit, (Get-VarKeys $lifeUnit 'row'))
    $S.Share = Get-AnchorInitKeys (Get-Body $TacSrc 'TacticianShares') 'shares\.Add\('
    $S.Every = Get-AnchorInitKeys (Get-Body $TacSrc 'TacticianEveryShare') 'Select\(u =>'
    $S.Range = Get-AnchorInitKeys (Get-Body $TacSrc 'TacticianRange') '^'
    $S.Cmd = Get-VarKeys $cmd 'row'
    $S.Near = Get-AnchorInitKeys $cmd 'near\.Add\('
    $S.Source = Get-AnchorInitKeys $cmd 'BonusSources\.Select\('
    $S.Phase = Get-VarKeys $phase 'phase'
    $S.Equipped = Get-AnchorInitKeys (Get-Body $LifeSrc 'TacticianLifeEquipped') 'Select\(u =>'
    $S.Clock = Get-AnchorInitKeys (Get-Body $LifeSrc 'TacticianLifeClock') '^'
    $S.Cast = Union @((Get-VarKeys $cast 'into'), (Get-VarKeys $life 'cast'))
    $S.Death = Get-VarKeys $life 'death'
    $S.LevelUp = Get-VarKeys $life 'levelUp'
    $S.LevelRow = Get-VarKeys (Get-Body $FixSrc 'CommitChallengeFixtureLevel') 'row'
    $S.Expiry = Get-AnchorInitKeys $expiries 'into\.Add\('
    $S.Native = Get-AnchorInitKeys $life 'tactician\["native"\]\s*='
    $S.Hires = Get-AnchorInitKeys $life 'tactician\["hires"\]\s*='
    $fresh = Get-Body $LifeSrc 'TacticianLifeFreshShares'
    $respec = Get-Body $LifeSrc 'TacticianLifeRespec'
    if ($life.Text -notmatch 'tactician\["respec"\] = retrain;' -or $life.Text -notmatch 'TacticianLifeFreshShares\([^;]*\bretrain\)' -or $life.Text -notmatch 'TacticianLifeRespec\([^;]*\bretrain\)') { throw 'The retraining record is not filled by its two writers.' }
    $S.Respec = Union @((Get-VarKeys $fresh 'into'), (Get-VarKeys $respec 'into'))
    $S.Rest = Get-AnchorInitKeys (Get-Body $LifeSrc 'TacticianLifeRest') 'return new JObject'
    $S.Recast = Union @((Get-VarKeys (Get-Body $LifeSrc 'TacticianLifeRecast') 'recast'), (Get-VarKeys $cast 'into'))
    $S.FeatSource = Get-AnchorInitKeys (Get-Body $LifeSrc 'TacticianLifeFeatSources') 'Select\(f =>'
    $S.ShareContext = Get-AnchorInitKeys (Get-Body $LifeSrc 'TacticianLifeShareContexts') 'Select\(f =>'
    $S.RespecPet = Get-AnchorInitKeys $respec 'into\["pet"\]\s*='
    $S.Equipment = Get-AnchorInitKeys (Get-Body $LifeSrc 'TacticianLifeEquipment') 'Select\(i =>'
    $S.Layout = Get-AnchorInitKeys $place 'tactician\["layout"\]\s*='
    $count = [regex]::Match($life.Masked, '\bTacticianHires\(game, graph, (\d+),')
    if (!$count.Success -or $hires.Text -notmatch 'into\["hire" \+ i\]' -or $tacHires.Masked -notmatch '\bCavalierHires\([^;]*,\s*tactician\s*,') { throw 'The per-hire level records are not written as before.' }
    $S.Tactician = Union @((Get-VarKeys $life 'tactician'), (Get-VarKeys $hires 'into'), (Get-VarKeys $place 'tactician'),
        [string[]]@(0..([int]$count.Groups[1].Value - 1) | ForEach-Object { "hire$_" }))

    # Which writer produces each nested record the reader reads.
    $B = @{}
    foreach ($k in @('olderCheckpoint','beforeShare','range','final','everyFinal')) { $B[$k] = Resolve-Writer $life ('\btactician\["' + $k + '"\]\s*=\s*') }
    foreach ($k in @('before','after','everyBefore','everyAfter')) { $B["cast.$k"] = Resolve-Writer $cast ('\binto\["' + $k + '"\]\s*=\s*') }
    $B['cast.world'] = Resolve-Writer $life '\bcast\["world"\]\s*=\s*'
    foreach ($k in @('before','after','everyBefore','everyAfter')) { $B["death.$k"] = Resolve-Writer $life ('\bdeath\["' + $k + '"\]\s*=\s*') }
    foreach ($k in @('before','after','everyBefore','everyAfter','world')) { $B["levelUp.$k"] = Resolve-Writer $life ('\blevelUp\["' + $k + '"\]\s*=\s*') }
    $B['Unit.shares'] = Resolve-Writer $facts '\["shares"\]\s*=\s*'
    $B['Every.shares'] = Resolve-Writer (Get-Body $TacSrc 'TacticianEveryShare') '\["shares"\]\s*=\s*'
    foreach ($k in @('before','after','everyBefore','everyAfter','worldBefore','worldAfter','final','everyFinal','featSources','featSourcesAfter','shareContexts')) { $B["respec.$k"] = Resolve-Writer $respec ('\binto\["' + $k + '"\]\s*=\s*') }
    foreach ($k in @('equipmentBefore','equipmentAfter','equipmentMoved')) { $B["respec.$k"] = Resolve-Writer $respec ('\binto\["' + $k + '"\]\s*=\s*') }
    foreach ($k in @('restA','restB')) { $B["respec.$k"] = Resolve-Writer $fresh ('\binto\["' + $k + '"\]\s*=\s*') }
    foreach ($k in @('castA','castB')) { $B["respec.$k"] = Resolve-Writer $fresh ('\bvar ' + $k + '\s*=\s*') }
    $B['recast.range'] = Resolve-Writer (Get-Body $LifeSrc 'TacticianLifeRecast') '\["range"\]\s*=\s*'
    $B['phase.equipped'] = Resolve-Writer $phase '\["equipped"\]\s*=\s*'
    # HireTactician adds the facts delegate's record; TacticianHires binds that delegate to its writer.
    if ((Resolve-Writer (Get-Body $TacSrc 'HireTactician') '\blevels\.Add\(\s*').Rhs -notmatch '^\s*facts\(unit\)') { throw 'The per-hire level record is not the facts delegate.' }
    $B['hire'] = Resolve-Writer $tacHires '\bunit\s*=>\s*'
    $B['phase.rows'] = Resolve-Writer $phase '\brows\.Add\(\s*'
    $B['hire'].Array = $true; $B['phase.rows'].Array = $true
    $B['clocks'] = @{ Writer = $(if ($life.Text -match 'clocks\.Add\((Tactician\w+)\(') { $Matches[1] } else { $null }); Array = $true }
    # The expiry record's world: a writer named in TacticianExpiries itself, or its world parameter (the writer the calling body passes,
    # else the parameter's default).
    function Resolve-ExpiryWorld($Caller) {
        $world = Resolve-Writer $expiries '\["world"\]\s*=\s*'
        if ($null -ne $world.Writer) { return $world }
        $calls = [regex]::Matches($Caller.Masked, '\bTacticianExpiries\(')
        if ($calls.Count -ne 1) { throw "TacticianExpiries is called $($calls.Count) times in one body." }
        $callText = $Caller.Text.Substring($calls[0].Index, (Find-Close $Caller.Masked ($calls[0].Index + $calls[0].Length - 1) '(' ')') - $calls[0].Index)
        $passed = [regex]::Match($callText, '=>\s*(Tactician\w+)\(')
        $default = [regex]::Match($expiries.Text, 'world\s*=\s*\w+\s*=>\s*(Tactician\w+)\(')
        return @{ Writer = $(if ($passed.Success) { $passed.Groups[1].Value } elseif ($default.Success) { $default.Groups[1].Value } else { $null }); Array = $false }
    }
    $B['expiry.world'] = Resolve-ExpiryWorld $life
    $B['respec.expiry.world'] = Resolve-ExpiryWorld $respec
    foreach ($key in @($B.Keys)) { if ($null -eq $B[$key].Writer) { throw "No writer resolved for $key." } }
    # Writers of records and their arrays, checked against what each calls.
    if ((Get-Body $TacSrc 'TacticianWorld').Masked -notmatch '\bTacticianFacts\(' -or (Get-Body $LifeSrc 'TacticianLifeWorld').Masked -notmatch '\bTacticianLifeUnit\(') { throw 'A world writer changed its unit writer.' }
    # Records the life driver nests by variable (checked here, so the path links below follow the source).
    foreach ($pattern in @('tactician\["cast"\] = cast;','tactician\["death"\] = death;','tactician\["levelUp"\] = levelUp;','tactician\["phases"\] = phases;',
        'phases\.Add\(TacticianLifePhase\(','tactician\["expiries"\] = expiries;','levelUp\["rows"\] = rows;')) { if ($life.Text -notmatch $pattern) { throw "The life driver no longer nests $pattern." } }
    if ($respec.Text -notmatch 'into\["expiries"\] = expiries;' -or $cmd.Text -notmatch 'row\["near"\] = near;' -or $cmd.Text -notmatch '\["sources"\] = new JArray\(rule\.Base\.BonusSources') { throw 'A nested record moved.' }
    if ((Get-Body $FixSrc 'CommitChallengeFixtureLevel').Masked -notmatch '\blevels\.Add\(row\)' -or $life.Masked -notmatch '\bCommitChallengeFixtureLevel\(game, graph, b, bBuild, rows\)') { throw 'The level-up rows are not the fixture level rows.' }
    return @{ S = $S; B = $B }
}
$script:WriterKind = @{ TacticianFacts = @('Unit',$false); TacticianLifeUnit = @('LifeUnit',$false); TacticianWorld = @('Unit',$true); TacticianLifeWorld = @('LifeUnit',$true)
    TacticianEveryShare = @('Every',$true); TacticianShares = @('Share',$true); TacticianRange = @('Range',$false); TacticianLifeCmd = @('Cmd',$false)
    TacticianLifeEquipped = @('Equipped',$true); TacticianLifeClock = @('Clock',$false); TacticianLifeRest = @('Rest',$false); TacticianLifeRecast = @('Recast',$false)
    TacticianLifeFeatSources = @('FeatSource',$true); TacticianLifeShareContexts = @('ShareContext',$true); TacticianLifeEquipment = @('Equipment',$true) }
# Fields a writer sets only on a failure path: the valid evidence omits them unless a case supplies them.
# (Record version 2 writes the cast's runFault and interruptedUnfinished always, so they are no longer conditional.)
$script:Conditional = @{ Phase = @('skipped'); LevelUp = @('fault')
    LevelRow = @('demanding'); Respec = @('fault','cancelled') }
function Project([string]$Schema, $Full) {
    $keys = $script:W.S[$Schema]
    if ($null -eq $keys) { throw "No writer schema $Schema." }
    $out = [ordered]@{}
    foreach ($k in $keys) {
        if ($Full.Contains($k)) { $out[$k] = $Full[$k] }
        elseif (@($script:Conditional[$Schema]) -cnotcontains $k) { throw "Synthetic $Schema lacks the written field $k." }
    }
    return $out
}
# A record (or array of records) at an evidence path, shaped by the writer the source binds there.
function Shape([string]$Path, $Full) {
    $b = $script:W.B[$Path]
    $kind = $script:WriterKind[$b.Writer]
    if ($null -eq $kind) { throw "Writer $($b.Writer) at $Path is not modelled." }
    if ($kind[1] -or $b.Array) { return ,@(@($Full) | ForEach-Object { Project $kind[0] $_ }) }
    return Project $kind[0] $Full
}

$lifeSource = Read-Source 'RuntimeAutomationHost.CavalierTacticianLife.cs'
$tacSource = Read-Source 'RuntimeAutomationHost.CavalierTactician.cs'
$fixSource = Read-Source 'RuntimeAutomationHost.CavalierChallengeFixture.cs'
$model = Get-WriterModel $lifeSource $tacSource $fixSource
$script:W = $model
Check ((@($model.S.Keys).Count -eq 27) -and @($model.S.Values | Where-Object { $_.Count -eq 0 }).Count -eq 0) "the writer model extracts 27 record types from the driver source"
Check ($model.B['expiry.world'].Writer -ceq 'TacticianLifeWorld' -and $model.B['cast.world'].Writer -ceq 'TacticianLifeWorld' -and $model.B['cast.before'].Writer -ceq 'TacticianFacts' -and
    $model.S.LifeUnit -ccontains 'featFacts') 'expiry worlds are written by the life world writer (whose units carry featFacts), cast records by TacticianFacts (since the R4 merge the shared writer also records featFacts)'
foreach ($schema in @($script:Conditional.Keys)) { foreach ($k in $script:Conditional[$schema]) { Check ($model.S[$schema] -ccontains $k) "conditional field $schema.$k is a written field" } }

# The property names the life reader and every helper it calls read (AST member reads; dynamic members through their literal lists).
function Get-ReaderFields([string]$Script, [string]$Root) {
    $ast = [System.Management.Automation.Language.Parser]::ParseInput($Script, [ref]$null, [ref]$null)
    $defs = @{}
    foreach ($d in $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $false)) { $defs[$d.Name] = $d }
    $seen = New-Object 'System.Collections.Generic.HashSet[string]'
    $names = New-Object 'System.Collections.Generic.HashSet[string]'
    $queue = New-Object System.Collections.Queue
    $queue.Enqueue($Root)
    while ($queue.Count -gt 0) {
        $n = $queue.Dequeue()
        if (!$defs.ContainsKey($n) -or !$seen.Add($n)) { continue }
        $d = $defs[$n]
        foreach ($c in $d.Body.FindAll({ param($x) $x -is [System.Management.Automation.Language.CommandAst] }, $true)) { $cn = $c.GetCommandName(); if ($cn -and $defs.ContainsKey($cn)) { $queue.Enqueue($cn) } }
        foreach ($m in $d.Body.FindAll({ param($x) $x -is [System.Management.Automation.Language.MemberExpressionAst] -and $x -isnot [System.Management.Automation.Language.InvokeMemberExpressionAst] -and !$x.Static }, $true)) {
            if ($m.Member -is [System.Management.Automation.Language.StringConstantExpressionAst]) { $null = $names.Add($m.Member.Value) }
            elseif ($m.Member -is [System.Management.Automation.Language.VariableExpressionAst]) {
                $v = $m.Member.VariablePath.UserPath
                $loops = @($d.Body.FindAll({ param($x) $x -is [System.Management.Automation.Language.ForEachStatementAst] -and $x.Variable.VariablePath.UserPath -eq $v }, $true))
                $position = if ($null -ne $d.Parameters) { @($d.Parameters | ForEach-Object { $_.Name.VariablePath.UserPath }).IndexOf($v) } else { -1 }
                if ($loops.Count -gt 0) { foreach ($s in $loops[0].Condition.FindAll({ param($x) $x -is [System.Management.Automation.Language.StringConstantExpressionAst] }, $true)) { $null = $names.Add($s.Value) } }
                elseif ($position -ge 0) {
                    # A parameter used as a member name (R4's Get-KmcTacticianRecorded): every call of this function in the file passes
                    # a literal name at that position, or a parameter of the caller that is itself bound so (checked when the caller is read).
                    foreach ($call in $ast.FindAll({ param($x) $x -is [System.Management.Automation.Language.CommandAst] -and $x.GetCommandName() -ceq $d.Name }, $true)) {
                        $positional = @($call.CommandElements | Select-Object -Skip 1 | Where-Object { $_ -isnot [System.Management.Automation.Language.CommandParameterAst] })
                        if ($positional.Count -le $position) { continue }
                        if ($positional[$position] -is [System.Management.Automation.Language.StringConstantExpressionAst]) { $null = $names.Add($positional[$position].Value) }
                        elseif ($positional[$position] -isnot [System.Management.Automation.Language.VariableExpressionAst]) { throw "Dynamic member `$$v of $($d.Name) is passed a non-literal name." }
                    }
                }
                else { throw "Dynamic member `$$v is not bound by a literal list." }
            }
            else { throw 'An unresolved dynamic member is read.' }
        }
    }
    return ,([string[]]@($names | Sort-Object))
}
# Request, foundation-source and shared fixture fields (not written by the tactician writers) and PowerShell members.
$external = @('scenario','runId','commit','dllSha256','cavalierCold','producerRunId','manual','sha256','ownerId','petId','mainId','combatFixture','candidate','dll',
    'sourceRun','sourceSha256','rider','horse','control','controlBefore','feature','controlIdentityBefore','controlIdentityAfter','levels','initialChallenge','marks',
    'stage','cleanup','errors','pauseRestored','tactician','PSObject','Properties','Value','Exception','Message','Count','Keys','Values')
function Get-UnwrittenReads([string]$ReaderScript, $Model) {
    $written = Union @(@($Model.S.Values) + ,[string[]]$external)
    return ,([string[]]@((Get-ReaderFields $ReaderScript 'Assert-KmcCavalierTacticianLifeEvidence') | Where-Object { $written -cnotcontains $_ }))
}
$readerText = [IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'runtime/CavalierTactician.ps1')))
$unwritten = Get-UnwrittenReads $readerText $model
$readFields = Get-ReaderFields $readerText 'Assert-KmcCavalierTacticianLifeEvidence'
Check ($readFields.Count -gt 100 -and @('featFacts','initiatorSize','los','hasFact','casterHidden','gameSecondsGone','variant','nativeCanRespec' | Where-Object { $readFields -cnotcontains $_ }).Count -eq 0) "the reader field extraction sees $($readFields.Count) names, dynamic members included"
Check ($unwritten.Count -eq 0) "every field the life reader reads is written by a life-path writer (unwritten: $($unwritten -join ','))"
$typo = Get-UnwrittenReads ($readerText.Replace('$d.gameSecondsGone', '$d.gameSecondGone')) $model
Check (($typo -join ',') -ceq 'gameSecondGone') 'a reader field the driver never writes is reported by name'
$snippet = 'var row = new JObject(); row.Add("zed", 1); row["k"] = 2; // row.Add("ghost", 3);'
Check (((Get-VarKeys @{ Text = $snippet; Masked = (Get-Masked $snippet) } 'row') -join ',') -ceq 'k,zed') 'JObject.Add("x", ...) writes are recognised (and commented ones are not)'

# Path-specific reads: a member chain rooted at the tactician (or a variable assigned once from such a chain, a foreach over one, or a
# reader helper of known record type) is walked through the record types; each name must be a field the writer of THAT record sets on
# its success path (the conditional failure-path fields are read only through PSObject.Properties).
function Get-Links($Model) {
    $L = @{}
    function Bind([string]$Type, [string]$Key, [string]$Path) { $b = $Model.B[$Path]; $k = $script:WriterKind[$b.Writer]; $L["$Type.$Key"] = @{ Type = $k[0]; Array = ($k[1] -or $b.Array) } }
    function Direct([string]$Type, [string]$Key, [string]$Child, [bool]$Array) { $L["$Type.$Key"] = @{ Type = $Child; Array = $Array } }
    foreach ($k in @('olderCheckpoint','beforeShare','range','final','everyFinal','clocks')) { Bind 'Tactician' $k $k }
    Bind 'Tactician' 'hire0' 'hire'; Bind 'Tactician' 'hire1' 'hire'
    foreach ($pair in @(@('cast','Cast'),@('death','Death'),@('levelUp','LevelUp'),@('respec','Respec'),@('native','Native'),@('hires','Hires'),@('layout','Layout'))) { Direct 'Tactician' $pair[0] $pair[1] $false }
    Direct 'Tactician' 'phases' 'Phase' $true; Direct 'Tactician' 'expiries' 'Expiry' $true
    foreach ($k in @('before','after','everyBefore','everyAfter')) { Bind 'Cast' $k "cast.$k"; Bind 'Recast' $k "cast.$k"; Bind 'Death' $k "death.$k"; Bind 'LevelUp' $k "levelUp.$k" }
    Bind 'Cast' 'world' 'cast.world'; Bind 'Recast' 'range' 'recast.range'; Bind 'LevelUp' 'world' 'levelUp.world'; Direct 'LevelUp' 'rows' 'LevelRow' $true
    foreach ($k in @('before','after','everyBefore','everyAfter','worldBefore','worldAfter','final','everyFinal','featSources','featSourcesAfter','shareContexts','restA','restB','castA','castB','equipmentBefore','equipmentAfter','equipmentMoved')) { Bind 'Respec' $k "respec.$k" }
    Direct 'Respec' 'pet' 'RespecPet' $false; Direct 'Respec' 'expiries' 'RespecExpiry' $true
    Bind 'Expiry' 'world' 'expiry.world'; Bind 'RespecExpiry' 'world' 'respec.expiry.world'
    Bind 'Unit' 'shares' 'Unit.shares'; Bind 'LifeUnit' 'shares' 'Unit.shares'; Bind 'Every' 'shares' 'Every.shares'
    Bind 'Phase' 'rows' 'phase.rows'; Bind 'Phase' 'equipped' 'phase.equipped'; Direct 'Cmd' 'near' 'Near' $true; Direct 'Cmd' 'sources' 'Source' $true
    return $L
}
$script:PsMembers = @('Count','Length','PSObject')
$script:ReaderHelpers = @{ 'Get-Respec' = 'Respec'; 'Get-KmcTacticianLifePhase' = 'Phase'; 'Get-KmcTacticianLifeRow' = 'Cmd' }
function Get-Single($N) {
    $pipe = $null
    if ($N -is [System.Management.Automation.Language.ParenExpressionAst]) { $pipe = $N.Pipeline }
    elseif ($N -is [System.Management.Automation.Language.ArrayExpressionAst] -and $N.SubExpression.Statements.Count -eq 1) { $pipe = $N.SubExpression.Statements[0] }
    if ($pipe -is [System.Management.Automation.Language.PipelineAst] -and $pipe.PipelineElements.Count -eq 1 -and $pipe.PipelineElements[0] -is [System.Management.Automation.Language.CommandExpressionAst]) { return $pipe.PipelineElements[0].Expression }
    return $null
}
function Get-Chain($Node) {
    $names = New-Object 'System.Collections.Generic.List[string]'
    $n = $Node
    while ($true) {
        if ($n -is [System.Management.Automation.Language.InvokeMemberExpressionAst]) { return $null }
        if ($n -is [System.Management.Automation.Language.MemberExpressionAst]) {
            if ($n.Static -or $n.Member -isnot [System.Management.Automation.Language.StringConstantExpressionAst]) { return $null }
            $names.Insert(0, $n.Member.Value); $n = $n.Expression; continue
        }
        if ($n -is [System.Management.Automation.Language.IndexExpressionAst]) { $names.Insert(0, '[]'); $n = $n.Target; continue }
        $inner = Get-Single $n
        if ($null -ne $inner) { $n = $inner; continue }
        if ($n -is [System.Management.Automation.Language.VariableExpressionAst]) { return @{ Var = $n.VariablePath.UserPath; Names = $names.ToArray(); Root = $n } }
        return $null
    }
}
# Walks names from a typed state; returns the final state, or $null where the walk leaves the modelled records. Violations are added.
function Step-Path($State, [string[]]$Names, $Model, $Links, $Violations) {
    foreach ($name in $Names) {
        if ($null -eq $State) { return $null }
        if ($name -ceq '[]') { if ($State.Array) { $State = @{ Type = $State.Type; Array = $false }; continue }; return $null }
        if ($script:PsMembers -ccontains $name) { return $null }
        $schema = if ($State.Type -ceq 'RespecExpiry') { 'Expiry' } else { $State.Type }
        $keys = @($Model.S[$schema] | Where-Object { @($script:Conditional[$schema]) -cnotcontains $_ })
        if ($keys -cnotcontains $name) { if ($null -ne $Violations) { $null = $Violations.Add("$schema.$name") }; return $null }
        $link = $Links["$($State.Type).$name"]
        if ($null -eq $link) { return $null }
        $State = @{ Type = $link.Type; Array = ($link.Array -or $State.Array) }
    }
    return $State
}
function Resolve-VarType($Root, [string]$Name, $Model, $Links, [int]$Depth) {
    if ($Name -ieq 't') { return @{ Type = 'Tactician'; Array = $false } }
    if ($Depth -gt 6) { return $null }
    $p = $Root.Parent
    while ($null -ne $p) {
        if ($p -is [System.Management.Automation.Language.ScriptBlockAst]) {
            $defs = @($p.FindAll({ param($x) ($x -is [System.Management.Automation.Language.AssignmentStatementAst] -and $x.Left -is [System.Management.Automation.Language.VariableExpressionAst] -and
                $x.Left.VariablePath.UserPath -ieq $Name) -or ($x -is [System.Management.Automation.Language.ForEachStatementAst] -and $x.Variable.VariablePath.UserPath -ieq $Name) }, $false))
            if ($defs.Count -gt 1) { return $null }
            if ($defs.Count -eq 1) {
                $d = $defs[0]
                $pipe = if ($d -is [System.Management.Automation.Language.ForEachStatementAst]) { $d.Condition } else { $d.Right }
                if ($pipe -is [System.Management.Automation.Language.CommandBaseAst]) { $el = $pipe }
                elseif ($pipe -is [System.Management.Automation.Language.PipelineAst] -and $pipe.PipelineElements.Count -eq 1) { $el = $pipe.PipelineElements[0] }
                else { return $null }
                $state = $null
                if ($el -is [System.Management.Automation.Language.CommandAst]) { $h = $script:ReaderHelpers[$el.GetCommandName()]; if ($h) { $state = @{ Type = $h; Array = $false } } }
                elseif ($el -is [System.Management.Automation.Language.CommandExpressionAst]) {
                    $c = Get-Chain $el.Expression
                    if ($null -ne $c) { $base = Resolve-VarType $c.Root $c.Var $Model $Links ($Depth + 1); if ($null -ne $base) { $state = Step-Path $base $c.Names $Model $Links $null } }
                }
                if ($null -eq $state) { return $null }
                if ($d -is [System.Management.Automation.Language.ForEachStatementAst]) { if (!$state.Array) { return $null }; return @{ Type = $state.Type; Array = $false } }
                return $state
            }
        }
        $p = $p.Parent
    }
    return $null
}
function Get-PathViolations([string]$ReaderScript, $Model) {
    $links = Get-Links $Model
    $ast = [System.Management.Automation.Language.Parser]::ParseInput($ReaderScript, [ref]$null, [ref]$null)
    $defs = @{}
    foreach ($d in $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $false)) { $defs[$d.Name] = $d }
    $seen = New-Object 'System.Collections.Generic.HashSet[string]'
    $violations = New-Object 'System.Collections.Generic.HashSet[string]'
    $script:PathReads = 0
    $queue = New-Object System.Collections.Queue
    $queue.Enqueue('Assert-KmcCavalierTacticianLifeEvidence')
    while ($queue.Count -gt 0) {
        $n = $queue.Dequeue()
        if (!$defs.ContainsKey($n) -or !$seen.Add($n)) { continue }
        foreach ($c in $defs[$n].Body.FindAll({ param($x) $x -is [System.Management.Automation.Language.CommandAst] }, $true)) { $cn = $c.GetCommandName(); if ($cn -and $defs.ContainsKey($cn)) { $queue.Enqueue($cn) } }
        foreach ($m in $defs[$n].Body.FindAll({ param($x) $x -is [System.Management.Automation.Language.MemberExpressionAst] -and $x -isnot [System.Management.Automation.Language.InvokeMemberExpressionAst] }, $true)) {
            $chain = Get-Chain $m
            if ($null -eq $chain) { continue }
            $root = Resolve-VarType $chain.Root $chain.Var $Model $links 0
            if ($null -eq $root) { continue }
            $script:PathReads++
            $null = Step-Path $root $chain.Names $Model $links $violations
        }
    }
    return ,([string[]]@($violations | Sort-Object))
}
$pathViolations = Get-PathViolations $readerText $model
Check ($pathViolations.Count -eq 0 -and $script:PathReads -gt 150) "every typed reader path ($script:PathReads member reads) is written by the writer of its own record (violations: $($pathViolations -join ','))"
$wrongPath = Get-PathViolations ($readerText.Replace('$d.gameSecondsGone', '$d.featFacts')) $model
Check ((Get-UnwrittenReads ($readerText.Replace('$d.gameSecondsGone', '$d.featFacts')) $model).Count -eq 0 -and ($wrongPath -join ',') -ceq 'Death.featFacts') 'a field written elsewhere but not by the death record''s writer is reported for that path only'
$failRead = Get-PathViolations ($readerText.Replace("`$t.levelUp.PSObject.Properties['fault'].Value", '$t.levelUp.fault')) $model
Check (($failRead -join ',') -ceq 'LevelUp.fault') 'a failure-path field read directly (not through PSObject.Properties) is reported'

# ---------------------------------------------------------------------------------------------------------------------------------
$CD = '992fd59da1783de49b135ad89142c6d7'; $X = 'd26eb8ab2aabd0e45a4d7eec0340bbce'
$CDStandard = '77bb483b8a035460eea2df1f55b65f3a'; $CDSwift = '86f47a7d1ff686f2802c2fefb48e8812'; $CDBuff = '49fa1aaa57e7c0b1364b8950c7e9d09e'
$src = [ordered]@{ producerRunId='cav02-foundation-horse-01';ownerId='rider';petId='horse';mainId='main'
    manual=@{sha256='eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'} }
function New-Request([string]$Scenario, [string]$Run) { [ordered]@{runId=$Run;scenario=$Scenario;commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src} }
$ordinary = [ordered]@{id='main';blueprint=('a'*32);characterLevel=1;classes=@('fighter:1');featureCount=1;features=@('armour');featureIdentities=@('aa|1||armour');cavalierLevel=0;hasPet=$false}
function New-Fixture([string]$Run, $Tactician) {
    [ordered]@{runId=$Run;candidate=('a' * 40);dll=('b' * 64);sourceRun='cav02-foundation-horse-01';sourceSha256=$src.manual.sha256
        rider='rider';horse='horse';control='main';initialChallenge=[ordered]@{feature=$true;featureCount=1;abilities=1;resourceMax=1;resourceLeft=1;marks=0}
        controlIdentityBefore=$ordinary;controlIdentityAfter=$ordinary;controlBefore=[ordered]@{feature=$false;featureCount=0;abilities=0;resourceMax=0;resourceLeft=0;marks=0}
        levels=@();weaponObserverErrors=@();petLevels=@();stage=13
        cleanup=[ordered]@{targetRemoved=$null;groupRemoved=$null;factionRemoved=$null;peerMemoryRemoved=$null;memoryRemoved=$null;brainReleased=$null
            sleeplessReleased=$null;aiRestored=$null;pairAiRestored=$null;pauseRestored=$true;errors=@()}
        tactician=$Tactician}
}
function Share([string]$Caster, [double]$Remaining, [bool]$Carries, [int]$Carried) {
    Project 'Share' ([ordered]@{feat=$CD;caster=$Caster;buff=$CDBuff;remaining=$Remaining;carries=$Carries;carried=$(if ($Carries) { $Carried } else { 0 })})
}
# One unit with every field either unit writer sets; Shape projects it onto the writer bound at its path.
# Record version 2: featFacts holds every teamwork fact instance as guid/hash/rank (here each feats entry at rank 1; FeatFacts is
# kept as the carried identities the callers name, equal to the hashes in feats).
function LUnit([string]$Id, [string[]]$Feats, [int[]]$FeatFacts, [object[]]$Shares, [string[]]$Picks = @(), [int]$Level = 0, [int]$Pool = 0, [bool]$Dead = $false) {
    [ordered]@{id=$Id;cavalier=$Level;character=[Math]::Max($Level,1);tactician=($Level -gt 0);greater=($Level -ge 9);master=$false;pool=$Pool;poolMax=$Pool;picks=@($Picks)
        feats=@($Feats);shares=@($Shares);visible=@();variantFeats=@();standard=0;swift=0;conscious=!$Dead;position=@(0,0,0);featFacts=@($Feats | ForEach-Object { "$_/1" });dead=$Dead;finallyDead=$false
        lifeState=$(if ($Dead) { 'Dead' } else { 'Conscious' })}
}
function EveryOf($World) { ,@(@($World) | Where-Object { @($_.shares).Count -gt 0 } | ForEach-Object { [ordered]@{id=$_.id;shares=@($_.shares)} }) }
function Row([string]$Id, [bool]$In, [string]$Refusal, [bool]$IsCaster = $false) {
    [ordered]@{id=$Id;isCaster=$IsCaster;ally=$true;conscious=$true;blind=$false;casterHidden=$false;distance=3.0;corpulence=0.5;inRange=$In;los=$true;refusal=$Refusal}
}
$aOwn = @("$CD/111"); $bPick = @("1:$X")
# The world at a moment: whether the owner, A's Horse and B carry A's share, A's Horse dead, B's permanent pick taken.
function World([double]$Remaining, [bool]$Shared, [bool]$HorseDead, [bool]$BOwns) {
    $rider = if ($Shared) { LUnit 'rider' @("$CD/901") @(901) @(Share 'hireA' $Remaining $true 901) } else { LUnit 'rider' @() @() @() }
    $aHorse = if ($HorseDead) { LUnit 'hireAHorse' @() @() @() -Dead $true } elseif ($Shared) { LUnit 'hireAHorse' @("$CD/903") @(903) @(Share 'hireA' $Remaining $true 903) } else { LUnit 'hireAHorse' @() @() @() }
    $b = if ($BOwns) { LUnit 'hireB' @("$X/222","$CD/950") @(950) @(if ($Shared) { Share 'hireA' $Remaining $false 0 }) @("1:$X","9:$CD") 9 }
        elseif ($Shared) { LUnit 'hireB' @("$X/222","$CD/905") @(905) @(Share 'hireA' $Remaining $true 905) $bPick 8 }
        else { LUnit 'hireB' @("$X/222") @() @() $bPick 8 }
    @($rider, (LUnit 'horse' @() @() @()), (LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 $(if ($Shared) { 0 } else { 1 })), $aHorse, $b, (LUnit 'hireBHorse' @() @() @()), (LUnit 'main' @() @() @()))
}
# One native measurement (out of combat: flat-footed). The owner's partner is A at 1.2 m (inside 5 ft plus its footprint); B and A's
# Horse lie beyond 5 m plus theirs. The Large Horse (size 5) is larger than the owner and A (size 4): +4; the main character +2.
function Cmd([string]$Initiator, [int]$InitiatorSize, [string]$Target, [bool]$Shared, [bool]$BOwns) {
    $targetHas = $Target -ceq 'hireA' -or $Shared
    $facts = @(if ($Target -ceq 'hireA') { 111 } elseif ($Shared) { 901 })
    $partner = if ($Target -ceq 'rider') { [ordered]@{id='hireA';distance=1.2;corpulence=0.5;los=$true;dead=$false;untargetable=$false;enemy=$false;hasFact=$true;size=4} }
        else { [ordered]@{id='rider';distance=1.2;corpulence=0.5;los=$true;dead=$false;untargetable=$false;enemy=$false;hasFact=$Shared;size=4} }
    $near = @((Project 'Near' $partner), (Project 'Near' ([ordered]@{id='hireB';distance=7.6;corpulence=0.5;los=$true;dead=$false;untargetable=$false;enemy=$false;hasFact=($Shared -or $BOwns);size=4})),
        (Project 'Near' ([ordered]@{id='hireAHorse';distance=7.4;corpulence=0.9;los=$true;dead=!$Shared -and $BOwns;untargetable=$false;enemy=$false;hasFact=$Shared;size=5})))
    $bonus = if (!$targetHas -or !$partner.hasFact) { 0 } elseif ($InitiatorSize -gt 4) { 4 } else { 2 }
    $base = if ($Target -ceq 'rider') { 20 } else { 21 }
    $sources = @(Project 'Source' ([ordered]@{bonus=1;fact=('c'*32);identity=55})) + @(if ($targetHas) { Project 'Source' ([ordered]@{bonus=$bonus;fact=$CD;identity=$facts[0]}) })
    [ordered]@{initiator=$Initiator;target=$Target;initiatorSize=$InitiatorSize;targetSize=4;targetHasFeat=$targetHas;targetFeatFacts=@($facts);soloTactics=$false
        near=$near;triggered=$true;result=($base + 1 + $bonus);additional=(1 + $bonus);flatFooted=$true;sources=$sources}
}
function Phase([string]$Name, [bool]$Shared, [bool]$BOwns) {
    $equipped = @(foreach ($id in @('rider','hireA','main','horse')) { [ordered]@{id=$id;items=$(if ($id -ceq 'horse') { 0 } else { 3 })} })
    Project 'Phase' ([ordered]@{name=$Name;frame=1;gameSeconds=1.0;guard=@();equipped=(Shape 'phase.equipped' $equipped)
        rows=(Shape 'phase.rows' @((Cmd 'main' 4 'rider' $Shared $BOwns),(Cmd 'horse' 5 'rider' $Shared $BOwns),(Cmd 'main' 4 'hireA' $Shared $BOwns),(Cmd 'horse' 5 'hireA' $Shared $BOwns)))})
}
function Clock([string]$At, [double]$Seconds) { [ordered]@{at=$At;gameSeconds=$Seconds;playerTimeScale=1.0;debugTimeScale=1.0;turnBased=$false;mode='Default'} }

# Game time: the cast ends at 41.0 with 17.9 s left (end 58.9); the Horse dies 42.0-43.0 (share gone at 42.3 with 16.9 s left); B levels
# 43.0-44.0 (15.9 to 14.9 s left); the one expiry record at 58.95 (tolerance 2/12 s + 1 ms).
function New-LifeCold {
    $clean = World 0 $false $false $false
    $cast = World 17.9 $true $false $false
    $dying = World 16.9 $true $false $false
    $dead = World 15.9 $true $true $false
    $levelled = World 14.9 $true $true $true
    $final = World 0 $false $true $true
    $older = LUnit 'rider' @() @() @(); $older.cavalier = 1
    $hireA = LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 1
    $hireA.visible = @("$($script:KmcTacticianStandardParent):shown", "${CDStandard}:castable")
    $hireB = foreach ($L in 1..8) { $r = LUnit 'hireB' @("$X/222") @() @() $bPick $L 1; $r.character = $L; $r }
    $castRecord = [ordered]@{variant=$CDStandard;variantFeat=$CD;variantSwift=$false;variantAction='Standard';available=$true;visible=$true;before=(Shape 'cast.before' $hireA)
        everyBefore=(Shape 'cast.everyBefore' @());gameSecondsBefore=40.0;commandAction='Standard';acted=$true;finished=$true;result='Success';gameSecondsAfter=41.0
        commandSpell=$CDStandard;commandExecutor='hireA';runFault=$null;interruptedUnfinished=$false
        after=(Shape 'cast.after' (LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 0));everyAfter=(Shape 'cast.everyAfter' (EveryOf $cast));world=(Shape 'cast.world' $cast)}
    $death = [ordered]@{unit='hireAHorse';path='UnitState.ForceKill (GameHelper.KillUnit)';before=(Shape 'death.before' $dying);everyBefore=(Shape 'death.everyBefore' (EveryOf $dying))
        gameSecondsBefore=42.0;frames=12;deadAtFrame=2;finallyDead=$true;shareGoneFrame=2;gameSecondsGone=42.3;after=(Shape 'death.after' $dead);everyAfter=(Shape 'death.everyAfter' (EveryOf $dead));gameSecondsAfter=43.0}
    $levelRow = Project 'LevelRow' ([ordered]@{level=9;xpBefore=1;threshold=2;rate=100;xpAfter=2;builder=@{};classLevel=9;challenge=@{}})
    $levelUp = [ordered]@{before=(Shape 'levelUp.before' $dead[4]);everyBefore=(Shape 'levelUp.everyBefore' (EveryOf $dead));gameSecondsBefore=43.0;rows=@($levelRow);petLevels=@()
        after=(Shape 'levelUp.after' $levelled[4]);everyAfter=(Shape 'levelUp.everyAfter' (EveryOf $levelled));gameSecondsAfter=44.0;world=(Shape 'levelUp.world' $levelled)}
    # Retraining: one rest each; A's fresh standard share (owner carrying, B not); B's swift share (owner and A); B retrained to Fighter 9.
    $w1 = @((LUnit 'rider' @("$CD/920") @(920) @(Share 'hireA' 18.0 $true 920)), (LUnit 'horse' @() @() @()), (LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 0),
        (LUnit 'hireAHorse' @() @() @() -Dead $true), (LUnit 'hireB' @("$X/222","$CD/950") @(950) @(Share 'hireA' 18.0 $false 0) @("1:$X","9:$CD") 9 2), (LUnit 'hireBHorse' @() @() @()), (LUnit 'main' @() @() @()))
    $w2 = @((LUnit 'rider' @("$CD/920") @(920) @((Share 'hireA' 17.0 $true 920),(Share 'hireB' 11.0 $false 0))), (LUnit 'horse' @() @() @()),
        (LUnit 'hireA' $aOwn @(111) @(Share 'hireB' 11.0 $false 0) @("1:$CD") 1 0), (LUnit 'hireAHorse' @() @() @() -Dead $true),
        (LUnit 'hireB' @("$X/222","$CD/950") @(950) @(Share 'hireA' 17.0 $false 0) @("1:$X","9:$CD") 9 1), (LUnit 'hireBHorse' @() @() @()), (LUnit 'main' @() @() @()))
    $fighter = LUnit 'hireB' @() @() @() @() 0 0; $fighter.character = 9
    $w3 = @((LUnit 'rider' @("$CD/920") @(920) @(Share 'hireA' 15.0 $true 920)), (LUnit 'horse' @() @() @()), (LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 0),
        (LUnit 'hireAHorse' @() @() @() -Dead $true), $fighter, (LUnit 'main' @() @() @()))
    $w4 = @((LUnit 'rider' @() @() @()), (LUnit 'horse' @() @() @()), (LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 0), (LUnit 'hireAHorse' @() @() @() -Dead $true), $fighter, (LUnit 'main' @() @() @()))
    function Range([string]$Caster) {
        @(foreach ($id in @('rider','horse','hireA','hireAHorse','hireB','hireBHorse','main')) {
            $in = $id -cin @('rider','hireA','hireAHorse','hireB')
            $r = Row $id $in $(if ($id -ceq $Caster) { 'Caster' } elseif ($id -ceq 'hireAHorse') { 'Unconscious' } elseif ($in) { 'None' } else { 'OutOfRange' }) ($id -ceq $Caster)
            if ($id -ceq 'hireAHorse') { $r.conscious = $false }
            $r })
    }
    $bL9 = LUnit 'hireB' @("$X/222","$CD/950") @(950) @() @("1:$X","9:$CD") 9 2
    $bL9.visible = @("$($script:KmcTacticianSwiftParent):shown", "${CDSwift}:castable")
    $bAfterCast = LUnit 'hireB' @("$X/222","$CD/950") @(950) @() @("1:$X","9:$CD") 9 1
    $castA2 = [ordered]@{variant=$CDStandard;variantFeat=$CD;variantSwift=$false;variantAction='Standard';range=(Shape 'recast.range' (Range 'hireA'));available=$true;visible=$true
        before=(Shape 'cast.before' $hireA);everyBefore=(Shape 'cast.everyBefore' @());gameSecondsBefore=60.0;commandAction='Standard';acted=$true;finished=$true;result='Success';gameSecondsAfter=61.0
        commandSpell=$CDStandard;commandExecutor='hireA';runFault=$null;interruptedUnfinished=$false
        after=(Shape 'cast.after' (LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 0));everyAfter=(Shape 'cast.everyAfter' (EveryOf $w1))}
    $castB2 = [ordered]@{variant=$CDSwift;variantFeat=$CD;variantSwift=$true;variantAction='Swift';range=(Shape 'recast.range' (Range 'hireB'));available=$true;visible=$true
        before=(Shape 'cast.before' $bL9);everyBefore=(Shape 'cast.everyBefore' (EveryOf $w1));gameSecondsBefore=61.5;commandAction='Swift';acted=$true;finished=$true;result='Success';gameSecondsAfter=62.0
        commandSpell=$CDSwift;commandExecutor='hireB';runFault=$null;interruptedUnfinished=$false
        after=(Shape 'cast.after' $bAfterCast);everyAfter=(Shape 'cast.everyAfter' (EveryOf $w2))}
    # B's live Banner (Cavalier 9) before the respec, nothing of it after (BannerState; its fields are checked by the Banner reader's test).
    function BannerOf([bool]$After) {
        $ids = @('rider','horse','hireA','hireAHorse','hireB') + @(if (!$After) { 'hireBHorse' }) + @('main')
        $world = @(foreach ($id in $ids) {
            $live = !$After -and $id -cne 'hireAHorse'
            [ordered]@{id=$id;cavalier=$(if ($id -ceq 'hireB' -and !$After) { 9 } elseif ($id -cin @('rider','hireA')) { 1 } else { 0 });banner=($id -ceq 'hireB' -and !$After);aura=($id -ceq 'hireB' -and !$After)
                effects=@(if ($live) { [ordered]@{caster='hireB';area='area-hireB';instance=(800 + [array]::IndexOf($ids, $id));icon=$true;name='Banner';hidden=$false} });listeners=[ordered]@{save=[int]$live;attack=[int]$live}} })
        [ordered]@{frame=$(if ($After) { 1800 } else { 1700 });world=$world;inGame=$ids;areas=@(if (!$After) { [ordered]@{id='area-hireB';caster='hireB';ended=$false;units=$ids} })
            census=@($world | Where-Object { $_.effects.Count } | ForEach-Object { [ordered]@{id=$_.id;effects=$_.effects} })}
    }
    $respec = [ordered]@{bannerBefore=(BannerOf $false);bannerAfter=(BannerOf $true);restA=(Shape 'respec.restA' ([ordered]@{id='hireA';poolBefore=0;poolAfter=1;poolMax=1}));restB=(Shape 'respec.restB' ([ordered]@{id='hireB';poolBefore=1;poolAfter=2;poolMax=2}))
        castA=(Shape 'respec.castA' $castA2);castB=(Shape 'respec.castB' $castB2)
        unit='hireB';path="Sprint8Build.StartRespec: Player.RespecCompanion 0x06000DE7 and the native builder's commits (no RespecCompanion game action)";respecAllowed=$true;classLevelLimit=0
        nativeCanRespec=$true;moneyBefore=1000;respecsBefore=0;before=(Shape 'respec.before' $w2[4])
        featSources=(Shape 'respec.featSources' @([ordered]@{identity=950;source=('e'*32 + '/CavalierProgression');sourceKind='Progression';classFeature=$true;item=$false;copyable=$false}))
        shareContexts=(Shape 'respec.shareContexts' @([ordered]@{caster='hireA';buff=$CDBuff;parentContext=$true}))
        everyBefore=(Shape 'respec.everyBefore' (EveryOf $w2));worldBefore=(Shape 'respec.worldBefore' $w2);petBefore='hireBHorse';aiBefore=$true;spellbooks=0
        equipmentBefore=(Shape 'respec.equipmentBefore' @([ordered]@{item=('f'*32 + '/77');sharedInventory=$false;equipped=$true}))
        observes="native respec behaviour only; the product's respec isolation is not exercised (session-only, no save)";admitted=$true
        levels=@(1..9 | ForEach-Object { [ordered]@{mode=$(if ($_ -eq 1) { 'Respec' } else { 'LevelUp' });nextLevel=$_} });started=$true
        after=(Shape 'respec.after' $fighter);classesAfter=@('FighterClass:9');featSourcesAfter=(Shape 'respec.featSourcesAfter' @())
        everyAfter=(Shape 'respec.everyAfter' (EveryOf $w3));worldAfter=(Shape 'respec.worldAfter' $w3)
        pet=(Project 'RespecPet' ([ordered]@{id='hireBHorse';destroyed=$true;inGame=$false;master=$null;ownerPet=$null}));aiAfter=$true;moneyAfter=1000;respecsAfter=0
        equipmentAfter=(Shape 'respec.equipmentAfter' @());equipmentMoved=(Shape 'respec.equipmentMoved' @([ordered]@{item=('f'*32 + '/77');sharedInventory=$true;equipped=$false}))
        expiries=@(Project 'Expiry' ([ordered]@{frame=1900;previousFrame=1899;previousGameSeconds=78.95;gameSeconds=79.0;world=(Shape 'respec.expiry.world' $w4)}));final=(Shape 'respec.final' $w4);everyFinal=(Shape 'respec.everyFinal' @())}
    $lifeT = [ordered]@{
        recordVersion=2;teamwork=@($script:KmcTacticianIdentities | ForEach-Object { $k = $_.Split('|')[0]; "$k=$($script:KmcTacticianNativeFeats[$k])/$k" })
        olderCheckpoint=(Shape 'olderCheckpoint' $older);feat="$CD/CoordinatedDefense"
        native=(Project 'Native' ([ordered]@{component='Kingmaker.Designers.Mechanics.Facts.CoordinatedDefense';radius=5;partnerFact=$CD;prerequisites=@();shareStaysOnDeath=$false;trueDeath=$false}))
        hire0=(Shape 'hire' @($hireA));hire1=(Shape 'hire' @($hireB));withdrawnExact=$true;autoLevelRestored=$true
        hires=(Project 'Hires' ([ordered]@{a='hireA';b='hireB';aHorse='hireAHorse';bHorse='hireBHorse'}))
        leaseRestores=@($true,$true,$true);aiRestored=$true
        layout=(Project 'Layout' ([ordered]@{originsTried=1;crowdedOrigins=0;bystanders=0;origin=@(0,0,0);distances=@(1.2,7.6,7.9,11.1,11.4,10.8)}))
        beforeShare=(Shape 'beforeShare' $clean)
        range=(Shape 'range' @((Row 'rider' $true 'None'),(Row 'horse' $false 'OutOfRange'),(Row 'hireA' $true 'Caster' $true),(Row 'hireAHorse' $true 'None'),(Row 'hireB' $true 'None'),(Row 'hireBHorse' $false 'OutOfRange'),(Row 'main' $false 'OutOfRange')))
        phases=@((Phase 'none' $false $false),(Phase 'share' $true $false),(Phase 'after' $false $true))
        clocks=(Shape 'clocks' @((Clock 'cast' 40.0),(Clock 'death' 42.0),(Clock 'levelUp' 43.0),(Clock 'expiries' 44.0),(Clock 'final' 59.0)))
        cast=(Project 'Cast' $castRecord);death=(Project 'Death' $death);levelUp=(Project 'LevelUp' $levelUp);respec=(Project 'Respec' $respec)
        expiries=@(Project 'Expiry' ([ordered]@{frame=900;previousFrame=899;previousGameSeconds=58.88;gameSeconds=58.95;world=(Shape 'expiry.world' $final)}));final=(Shape 'final' $final);everyFinal=(Shape 'everyFinal' @())
    }
    Copy-Evidence ([ordered]@{owner=@{id='rider'};combatFixture=(New-Fixture 'cav03-tactician-life-01' (Project 'Tactician' $lifeT))})
}
$req = New-Request 'cavalier-tactician-life' 'cav03-tactician-life-01'
$cold = New-LifeCold

# Valid synthetic evidence passes, every check reported.
$passed = Assert-KmcCavalierTacticianLifeEvidence $req $cold -PassThru
Check ($passed.Count -eq 46) "valid life evidence passes all $($passed.Count) independent checks"
foreach ($id in 'cav08-tactician-life-01','cav08-tactician-life-02','cav08-tactician-life-03','cav08-tactician-life-04') {
    $req.runId = $cold.combatFixture.runId = $id
    $actual = Assert-KmcCavalierTacticianLifeEvidence $req $cold -PassThru
    Check (($actual -join '|') -ceq ($passed -join '|')) ("the same Tactician observations on " + $id)
}
$req.runId = 'cav03-tactician-life-02'; $cold.combatFixture.runId = 'cav03-tactician-life-02'
Check ($null -eq (Assert-KmcCavalierTacticianLifeEvidence $req $cold)) 'the second declared life run passes and the reader writes nothing to the pipeline'
$req.runId = 'cav03-tactician-life-01'; $cold.combatFixture.runId = 'cav03-tactician-life-01'
# A StayOnDeath share would have to stay, with its one carried fact: the native flag decides, not the product.
$stay = Copy-Evidence $cold; $stay.combatFixture.tactician.native.shareStaysOnDeath = $true
$m = $null; try { Assert-KmcCavalierTacticianLifeEvidence $req $stay } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('life death buff rule:') -and $m.Contains('life death no leak:')) 'a recorded StayOnDeath share blueprint makes the removal at death a failure'

# The review's HIGH finding, as a mechanism: a writer swapped at one path is replayed through the same model. The original expiry
# call (TacticianWorld) no longer differs in a field the reader reads at that path since record version 2 writes featFacts in
# TacticianFacts too, so the death record is used: written by TacticianWorld, its units lack dead and lifeState, and the evidence
# the writer can produce fails exactly 'life death native'.
Check ($lifeSource.Contains('TacticianExpiries(game, graph, all, expiries, units => TacticianLifeWorld(graph, feat, units))')) 'the expiry call passes the life world writer'
$original = $lifeSource.Replace('death["after"] = TacticianLifeWorld(graph, feat, all);', 'death["after"] = TacticianWorld(graph, all);')
Check ($original -cne $lifeSource) 'the death record is written by the life world writer'
$script:W = Get-WriterModel $original $tacSource $fixSource
$m = $null
try { $badCold = New-LifeCold; Check ($script:W.B['death.after'].Writer -ceq 'TacticianWorld') 'without it the death record binds to TacticianWorld'; Assert-KmcCavalierTacticianLifeEvidence $req $badCold } catch { $m = $_.Exception.Message }
$script:W = $model
Check ($null -ne $m -and $m.StartsWith('Tactician life evidence failed 1 check(s): life death native:')) "a reader field the writer does not produce at that path fails the valid case by 'life death native'"

function Refuse([scriptblock]$Mutate, [string[]]$Steps, [string]$Name) {
    $copy = Copy-Evidence $cold
    & $Mutate $copy.combatFixture.tactician $copy.combatFixture
    $message = $null
    try { Assert-KmcCavalierTacticianLifeEvidence $req $copy } catch { $message = $_.Exception.Message }
    $named = $null -ne $message -and @($Steps | Where-Object { !$message.Contains("$($_):") }).Count -eq 0 -and
        ([regex]::Matches($message, 'check\(s\)')).Count -eq 1 -and $message.StartsWith("Tactician life evidence failed $($Steps.Count) check(s)")
    Check $named "refuses $Name (reported by exactly $($Steps -join ', '))"
}
function Unit-Of($World, [string]$Id) { @($World | Where-Object { $_.id -ceq $Id })[0] }
function Row-Of($T, [string]$Phase, [string]$Initiator, [string]$Target) { @((Phase-Of $T $Phase).rows | Where-Object { $_.initiator -ceq $Initiator -and $_.target -ceq $Target })[0] }
function Phase-Of($T, [string]$Name) { @($T.phases | Where-Object { $_.name -ceq $Name })[0] }
function Cd-Of($Row) { @($Row.sources | Where-Object { $_.fact -ceq $CD })[0] }
$leak = [pscustomobject]@{feat=$CD;caster='hireA';buff='d';remaining=1.0;carries=$false;carried=0}

# (1) The real teamwork effect, derived from the native component inputs.
Refuse { param($t) $r = Row-Of $t 'share' 'horse' 'rider'; (Cd-Of $r).bonus = 2; $r.additional = 3; $r.result = 23 } @('life effect share','life size branch') 'a +2 where the Large initiator is larger than both (native +4)'
Refuse { param($t) foreach ($r in @((Phase-Of $t 'share').rows | Where-Object { $_.target -ceq 'rider' })) { @($r.near | Where-Object { $_.id -ceq 'hireA' })[0].distance = 3.0 } } @('life adjacency','life effect share') 'a partner adjacent only under the metre reading (ambiguous radius)'
Refuse { param($t) foreach ($r in @((Phase-Of $t 'share').rows | Where-Object { $_.target -ceq 'rider' })) { @($r.near | Where-Object { $_.id -ceq 'hireA' })[0].los = $false } } @('life adjacency','life effect share') 'a bonus recorded through a partner without line of sight'
Refuse { param($t) $r = Row-Of $t 'after' 'main' 'rider'; $r.targetHasFeat = $true; $r.targetFeatFacts = @(901) } @('life effect after') 'the owner still holding the feat after the share ended'
Refuse { param($t) (Phase-Of $t 'none').guard = @('rider:abc:Some.Lasting.Handler'); (Phase-Of $t 'none').rows = @() } @('life effect none','life effect baseline') 'a measurement skipped by a lasting-effect handler'
Refuse { param($t) $r = Row-Of $t 'share' 'main' 'hireA'; $r.result = $r.result + 1 } @('life effect baseline') 'a defence that changed apart from its bonus sources'
Refuse { param($t) $t.native.radius = 10 } @('life feat') 'a native radius other than the dump''s 5'
Refuse { param($t) $t.native.prerequisites = @('PrerequisiteFeature') } @('life feat') 'a feat with a prerequisite at level 1'
# Review fixes 4, 5 and 7: the +4 size branch occurs, flat-footed out of combat, every equipped slot scanned.
Refuse { param($t) $r = Row-Of $t 'share' 'horse' 'rider'; $r.initiatorSize = 4; (Cd-Of $r).bonus = 2; $r.additional = 3; $r.result = 23 } @('life size branch') 'a share phase whose Horse is not larger (the +4 branch never occurs)'
Refuse { param($t) $r = Row-Of $t 'share' 'main' 'rider'; $r.initiatorSize = 5; (Cd-Of $r).bonus = 4; $r.additional = 5; $r.result = 25 } @('life size branch') 'a main character measured through the +4 branch'
Refuse { param($t) (Row-Of $t 'after' 'horse' 'hireA').flatFooted = $false } @('life effect baseline') 'a measurement not flat-footed out of combat'
Refuse { param($t) $p = Phase-Of $t 'share'; $p.equipped = @($p.equipped | Where-Object { $_.id -cne 'horse' }) } @('life guard scope') 'a phase whose guard did not scan one measured unit''s slots'
# Recipients and the cast (review fix 2).
Refuse { param($t) $t.cast.everyAfter = @($t.cast.everyAfter | Where-Object { $_.id -cne 'hireB' }) } @('life recipients','life expiry time') 'a derived recipient (B) without the share'
Refuse { param($t) $t.cast.after.pool = 1 } @('life cast action') 'a cast that did not spend its use'
Refuse { param($t) $t.cast.result = 'Fail' } @('life cast action') 'a cast that did not finish with the native Success'
Refuse { param($t) $t.cast.interruptedUnfinished = $true } @('life cast action') 'an interrupted cast'
Refuse { param($t) $t.cast.runFault = 'InvalidOperationException: x' } @('life cast action') 'a cast whose command faulted'
Refuse { param($t) $t.cast.commandExecutor = 'hireB' } @('life cast action') 'a command executed by another unit (record version 2)'
Refuse { param($t) $t.recordVersion = 1 } @('life record version') 'a life record below record version 2'
Refuse { param($t) $t.teamwork = @($t.teamwork | ForEach-Object { if ($_ -clike 'CoordinatedDefense=*') { 'CoordinatedDefense=' + ('0' * 32) + '/CoordinatedDefense' } else { $_ } }) } @('life record version') 'a teamwork map that ties CoordinatedDefense to another feat'
Refuse { param($t) (Unit-Of $t.levelUp.world 'rider').featFacts = @("$CD/999/1") } @('life level-up share') 'a carrier holding another fact instance than the one its share carries'
Refuse { param($t) $t.cast.after.id = 'hireB' } @('life cast action') 'an after record of another unit'
Refuse { param($t) $t.cast.variant = $CDSwift; $t.cast.variantSwift = $true } @('life cast action') 'a share cast through the swift variant'
Refuse { param($t) foreach ($u in $t.cast.everyAfter) { foreach ($s in $u.shares) { $s.buff = 'dcfb8dcde6d6a4e72e6216b4be920ebd' } } } @('life cast action') 'a share buff of another feat'
Refuse { param($t) foreach ($r in $t.hire1) { $r.picks = @("1:$CD") } } @('life hires','life level-up before','life level-up pick') 'a second hire already trained in the feat'
# (2) Death during the share.
Refuse { param($t) (Unit-Of $t.death.after 'hireAHorse').shares = @($leak) } @('life death buff rule') 'a share without StayOnDeath kept by the dead Horse'
Refuse { param($t) (Unit-Of $t.death.after 'hireAHorse').featFacts = @("$CD/903/1") } @('life death buff rule','life death no leak') 'a carried fact left on the dead Horse without its share'
Refuse { param($t) (Unit-Of $t.death.after 'hireAHorse').dead = $false; (Unit-Of $t.death.after 'hireAHorse').lifeState = 'Conscious' } @('life death native') 'a recipient that never died'
Refuse { param($t) $t.layout.distances = @(1.2,7.6,7.9) } @('life layout') 'a layout without the three units that must stand out of range'
Refuse { param($t) $t.layout.distances[5] = 8.0 } @('life layout') 'a main character placed within range'
# The record's length follows the driver: four searched points and the outside units, less the caster's own.
$outsiders = [regex]::Match($lifeSource, 'var outsiders = new\[\] \{ ([^}]*) \};').Groups[1].Value.Split(',').Count
$near = [regex]::Match($lifeSource, 'var points = new\[\] \{ ([^}]*) \}\.Concat\(outside\)').Groups[1].Value.Split(',').Count
Check ($near + $outsiders - 1 -eq 6 -and $lifeSource.Contains('new JArray(points.Skip(1)')) 'the synthetic layout has exactly the points the driver records'
# The fixture's difficulty has Death's Door: a death that is not final is undone in the same native tick, out of combat.
Refuse { param($t) $t.death.finallyDead = $false; $t.death.deadAtFrame = -1; $h = (Unit-Of $t.death.after 'hireAHorse'); $h.dead = $false; $h.lifeState = 'Conscious' } @('life death native') "a Horse revived at Death's Door"
Refuse { param($t) $t.death.finallyDead = $false } @('life death native') 'a death that is not final'
Refuse { param($t) $t.death.everyAfter = @($t.death.everyAfter | Where-Object { $_.id -cne 'rider' }) } @('life death no leak') "a death that ended another recipient's share"
Refuse { param($t) (Unit-Of $t.death.after 'hireA').feats = @("$CD/112") } @('life death caster') "the caster's own feat replaced at the death"
Refuse { param($t) (Unit-Of $t.death.before 'hireAHorse').shares[0].remaining = 0.3 } @('life death before expiry') 'a Horse share that ran out by itself rather than by the death'
Refuse { param($t) $t.death.gameSecondsGone = $null } @('life death before expiry') 'a death without the game time of the removal'
# (3) Level-up during the share.
Refuse { param($t) $t.levelUp.after.featFacts = @("$X/222/1","$CD/905/1","$CD/950/1") } @('life level-up fact','life final') 'a level-up that duplicated the fact'
Refuse { param($t) $t.levelUp.after.featFacts = @("$X/222/1","$CD/950/2") } @('life level-up fact','life final') 'a level-up that raised the rank of the held fact (a native duplicate grant)'
Refuse { param($t) $t.levelUp | Add-Member fault 'InvalidOperationException: The native controller refused CoordinatedDefense' } @('life level-up pick') 'a refused permanent pick'
Refuse { param($t) $t.levelUp.after.picks = @("1:$X","9:$X") } @('life level-up pick','life final') 'another feat at the level-9 selection'
Refuse { param($t) $t.levelUp.after.shares[0].carries = $true } @('life level-up share') 'a share still carrying beside the permanent pick'
Refuse { param($t) $t.levelUp.after.shares = @() } @('life level-up share','life level-up time') 'a share that ended before the level-up finished'
Refuse { param($t) $t.levelUp.before.shares = @() } @('life level-up before','life level-up time') 'a level-up without an active share'
Refuse { param($t) $t.levelUp.after.shares[0].remaining = 17.9 } @('life level-up time') 'a share whose time was renewed during the level-up'
Refuse { param($t) (Unit-Of $t.final 'hireB').featFacts = @("$X/222/1"); (Unit-Of $t.final 'hireB').feats = @("$X/222") } @('life final') 'a permanent feat lost when the share ended'
Refuse { param($t) (Unit-Of $t.final 'rider').featFacts = @("$CD/901/1") } @('life final') 'the untrained owner keeping the temporary fact'
Refuse { param($t) $t.everyFinal = @([pscustomobject]@{id='rider';shares=@($leak)}) } @('life expiries') 'a share left in the area'
# Expiry in game time and the clock (review fix 3).
Refuse { param($t) $t.clocks[2].playerTimeScale = 4.0 } @('life clock','life death before expiry','life level-up time','life expiry time') 'a native frame step above a quarter second'
Refuse { param($t) $t.clocks[1].turnBased = $true } @('life clock','life death before expiry','life level-up time','life expiry time') 'a clock sample in turn-based combat'
Refuse { param($t) $t.expiries[0].gameSeconds = 59.2 } @('life expiry time') 'an expiry later than the cast end plus two frame steps'
Refuse { param($t) $t.expiries[0].gameSeconds = 58.5 } @('life expiry time') 'an expiry before the cast end'
Refuse { param($t) $e = $t.expiries[0]; $t.expiries = @($e, [pscustomobject]@{frame=901;gameSeconds=59.0;world=$e.world}) } @('life expiry time') 'a duplicate expiry record'
Refuse { param($t) (Unit-Of $t.expiries[0].world 'hireB').shares = @($t.levelUp.after.shares[0]) } @('life expiry recipients') "B keeping A's share at the expiry"
Refuse { param($t) $u = Unit-Of $t.levelUp.world 'rider'; $u.shares = @(); $u.featFacts = @(); $u.feats = @() } @('life expiry recipients') 'an owner that did not hold the share before the expiry'
# Retraining (charter C03A): B retrained into Fighter during the fresh shares, every outcome derived from the recorded native inputs.
$respecChecks = @('life respec start','life respec shares before','life respec build','life respec revoke','life respec own share','life respec facts','life respec session','life respec pet','life respec banner','life respec expiry')
Refuse { param($t) $t.respec.started = $false; $t.respec | Add-Member fault 'start: InvalidOperationException: The native respec did not open its builder.' } $respecChecks 'a respec that could not start (every retraining check fails)'
$m = $null; $copy = Copy-Evidence $cold; $copy.combatFixture.tactician.respec.started = $false; $copy.combatFixture.tactician.respec | Add-Member fault 'start: InvalidOperationException: The native respec did not open its builder.'
try { Assert-KmcCavalierTacticianLifeEvidence $req $copy } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('life respec start: The native respec could not start: start: InvalidOperationException: The native respec did not open its builder.')) 'a respec that could not start is reported distinctly with its native reason'
Check (((Get-KmcTacticianControlOwners $req $copy) -join ',') -ceq 'rider,hireA,hireB') 'a hire whose respec never started stays a mounted-control owner'
Refuse { param($t) $t.respec | Add-Member fault 'commit 4: InvalidOperationException: The native level was not complete' } $respecChecks 'a respec whose chain faulted after starting'
Refuse { param($t) $t.respec.nativeCanRespec = $false } @('life respec start') 'native CanRespec inputs that disagree with the recorded result'
Refuse { param($t) $t.respec.castB.variant = $CDStandard } @('life respec shares before') "B's share not cast through its swift variant"
Refuse { param($t) (Unit-Of $t.respec.worldBefore 'hireB').shares[0].carries = $true } @('life respec shares before') "B carrying A's share beside its own feat"
Refuse { param($t) $t.respec.classesAfter = @('CavalierClass:9') } @('life respec build') 'a rebuild that kept the Cavalier class'
Refuse { param($t) $t.respec.after.picks = @("1:$X") } @('life respec build') 'a rebuild that kept a Tactician pick'
Refuse { param($t) (Unit-Of $t.respec.everyAfter 'rider').shares += [pscustomobject]@{feat=$CD;caster='hireB';buff=$CDBuff;remaining=9.0;carries=$false;carried=0} } @('life respec revoke') 'a share from the retrained B left in place (not revoked)'
Refuse { param($t) $t.respec.everyAfter = @($t.respec.everyAfter | Where-Object { $_.id -cne 'rider' }) } @('life respec revoke') "the respec ending A's share on another unit"
Refuse { param($t) $t.respec.after.shares = @([pscustomobject]@{feat=$CD;caster='hireA';buff=$CDBuff;remaining=15.0;carries=$false;carried=0}) } @('life respec own share') "A's share on B kept where the native restore drops a parented buff"
Refuse { param($t) $t.respec.shareContexts[0].parentContext = $false } @('life respec own share') "A's share on B recorded without the parent context CloneFor sets"
Refuse { param($t) $t.respec.admitted = $false } @('life respec start') 'a respec run without the fixture and hire admission guards'
Refuse { param($t) $t.respec.featSources[0].classFeature = $false } @('life respec facts') 'a teamwork feat fact recorded as not a class feature'
Refuse { param($t) $t.respec.aiAfter = $false } @('life respec session') "B's AI flag not restored by the rebuild"
Refuse { param($t) $t.respec.respecsAfter = 1 } @('life respec session') 'the direct respec counted as a paid respec'
Refuse { param($t) $t.respec.moneyAfter = 1500 } @('life respec session') 'money changed without a spellbook to refund'
Refuse { param($t) $t.respec.equipmentAfter = @($t.respec.equipmentBefore[0]) } @('life respec session') 'an item still equipped after the native rebuild'
Refuse { param($t) $t.respec.after.featFacts = @("$CD/950/1") } @('life respec facts') 'a fact of the feat kept that the native copy rule does not copy'
Refuse { param($t) (Unit-Of $t.respec.worldAfter 'rider').featFacts = @("$CD/920/1","$CD/921/1") } @('life respec facts') 'an orphaned carried fact on another unit after the respec'
Refuse { param($t) $t.respec.pet.destroyed = $false; $t.respec.pet.master = 'hireB' } @('life respec pet') "B's old Horse still bound to B"
Refuse { param($t) $t.respec.pet.ownerPet = 'hireBHorse2' } @('life respec pet') 'B holding a pet after a rebuild without the bond'
Refuse { param($t) (Unit-Of $t.respec.bannerAfter.world 'hireB').aura = $true } @('life respec banner') 'the Banner aura kept by the retrained B'
Refuse { param($t) (Unit-Of $t.respec.bannerAfter.world 'rider').listeners.attack = 1 } @('life respec banner') 'a Banner listener leaked by the respec'
Refuse { param($t) $t.respec.bannerBefore.areas = @() } @('life respec banner') 'no live Banner before the respec'
Refuse { param($t) $t.respec.everyFinal = @([pscustomobject]@{id='rider';shares=@($leak)}) } @('life respec expiry') 'a fresh share left in the area at the end'
# Restoration and identity.
Refuse { param($t) $t.leaseRestores = @($true,$false,$true) } @('restored') 'the death-time AI lease not restored'
Refuse { param($t) $t.leaseRestores = @($true,$true) } @('restored') 'the respec-time lease restoration not recorded'
Refuse { param($t,$f) $f.sourceSha256 = ('0' * 64) } @('identity') 'another foundation Manual'
Refuse { param($t,$f) $f.cleanup.errors = @('pause') } @('cleanup') 'a cleanup fault'
# Independence: an effect, a death and a level-up failure are reported together.
Refuse { param($t) $t.native.radius = 10; (Unit-Of $t.death.after 'hireA').feats = @("$CD/112"); $t.levelUp.rows = @() } @('life feat','life death caster','life level-up pick') 'three independent failures at once'

# Run IDs and scenarios: only the declared runs; each reader keeps to its own scenarios.
$m = $null; $copy = Copy-Evidence $cold; $copy.combatFixture.runId = 'cav03-tactician-life-03'
try { Assert-KmcCavalierTacticianLifeEvidence (New-Request 'cavalier-tactician-life' 'cav03-tactician-life-03') $copy } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('identity:')) 'refuses an undeclared life run'
$m = $null; try { Assert-KmcCavalierTacticianEvidence $req $cold } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('scenario:')) 'the share and swift reader refuses the life scenario'
Check (((Get-KmcTacticianControlOwners $req $cold) -join ',') -ceq 'rider,hireA') 'life control owners are the owner and A (B was retrained out of the class)'
foreach ($pair in @(@('cav03-tactician-life-01','cavalier-tactician-life'),@('cav03-tactician-life-02','cavalier-tactician-life'),@('cav03-tactician-life-03',''),
    @('cav08-tactician-life-01','cavalier-tactician-life'),@('cav08-tactician-life-02','cavalier-tactician-life'),@('cav08-tactician-life-03','cavalier-tactician-life'),@('cav08-tactician-life-04','cavalier-tactician-life'),@('cav08-tactician-life-05',''))) {
    Check ((Get-KmcCavalierPlannedScenario $pair[0]) -ceq $pair[1]) "display plan maps $($pair[0]) to '$($pair[1])'"
}
Check (((Get-KmcSprint03StableAttempts) | Where-Object { $_ -clike 'cav??-tactician-life-*' }) -join ',' -ceq 'cav03-tactician-life-01,cav03-tactician-life-02,cav08-tactician-life-01,cav08-tactician-life-02,cav08-tactician-life-03,cav08-tactician-life-04') 'all declared life runs carry the stable-session protection'
foreach ($rel in @('runtime/Test-RuntimeGameResult.ps1','runtime/Test-RuntimeResult.ps1')) {
    $lines = [IO.File]::ReadAllLines([IO.Path]::GetFullPath((Join-Path $PSScriptRoot $rel)))
    $life = @($lines | Where-Object { $_.Contains('Assert-KmcCavalierTacticianLifeEvidence') })
    Check ($life.Count -eq 1 -and $life[0].Contains("elseif (`$request.scenario -ceq 'cavalier-tactician-life')")) "$rel dispatches the life run to its own reader only"
}
$launcher = [IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1')))
Check ($launcher.Contains("'cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-party-save','cavalier-plan') -or (`$Scenario -ceq 'cavalier-strike-dual'") -and
    ([regex]::Matches($launcher, "'cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low'")).Count -eq 13) 'the launcher authorizes the life hires and lists the life run wherever the Tactician runs are'
$protocol = [IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics\RuntimeProtocol.cs')))
Check ($protocol.Contains('if (scenario == CavalierTacticianLifeScenario) return run == "cav03-tactician-life-01" || run == "cav03-tactician-life-02" || run == "cav08-tactician-life-01" || run == "cav08-tactician-life-02" || run == "cav08-tactician-life-03" || run == "cav08-tactician-life-04";') -and
    $protocol.Contains('scenario == CavalierTacticianSwiftScenario || scenario == CavalierTacticianLifeScenario || scenario == CavalierTacticianCombatScenario;')) 'the protocol declares exactly six life runs as a Tactician scenario'
# Review fix 6: the life hires are admitted by hire order (A to 1, B to 9), never either ceiling for either hire.
$admission = [IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $diagDir 'CavalierCombatFixtureAdmission.cs')))
Check ($admission.Contains('request.Scenario == RuntimeRequest.CavalierTacticianLifeScenario ? ceiling != (tacticianHires.Count == 0 ? 1 : 9) : ceiling != 20') -and
    !$admission.Contains('ceiling != 1 && ceiling != 9')) 'the life admission binds A to ceiling 1 and B to ceiling 9 by hire order'

if ($checks -eq 0) { throw 'No Tactician life reader check ran.' }
Write-Host "PASS Cavalier Tactician life reader checks $checks"
