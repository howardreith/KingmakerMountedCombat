[CmdletBinding()]
param([switch]$Check)
# Writes docs/CAVALIER-TEXT-TABLE.md: every Cavalier text a player can read, before and after the alpha 2 wording pass. The old text is read from
# the commit the pass began at, the new text from the working tree. The texts of the mounts are put together when the product starts, so they are read
# from the built product, and every text the product holds must stand in the table. With -Check it writes nothing and fails when the table is out of date.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$base = '81fdd14f'
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$folder = 'src/KingmakerMountedCombat/Integration'
$table = Join-Path $repoRoot 'docs\CAVALIER-TEXT-TABLE.md'
$literal = '"((?:[^"\\]|\\.)*)"'

function Read-Texts([string]$source, [string]$file) {
    $found = [ordered]@{}
    $prefix = [regex]::Match($source, 'const string Text = "([^"]+)"').Groups[1].Value
    foreach ($m in [regex]::Matches($source, '\{ (?:(Text) \+ )?"((?:(?<=Text \+ ")|KMC\.)[\w.]+)", ' + $literal + ' \}')) {
        $found[$(if ($m.Groups[1].Success) { $prefix } else { '' }) + $m.Groups[2].Value] = $m.Groups[3].Value
    }
    # Texts built in a loop: a variable is shown as {name}.
    foreach ($m in [regex]::Matches($source, 'text\.Add\((.+?), (.+)\);')) {
        $parts = foreach ($side in $m.Groups[1].Value, $m.Groups[2].Value) {
            (@([regex]::Matches($side, $literal + '|(\w+)')) | ForEach-Object { if ($_.Groups[2].Success) { '{' + $_.Groups[2].Value + '}' } else { $_.Groups[1].Value } }) -join ''
        }
        # Two loops can build keys of one form (By My Honor: alignments, then saving throws).
        $key = $parts[0]; if ($found.Contains($key)) { $key += ' (2)' }
        $found[$key] = $parts[1]
    }
    # The reason shown when an ability cannot be used, and a prerequisite's text when it has none of its own.
    foreach ($m in [regex]::Matches($source, '(GetReason|GetUIText)\(\) => (?:Text == null \? )?' + $literal)) {
        $found[[IO.Path]::GetFileNameWithoutExtension($file) + '.' + $m.Groups[1].Value] = $m.Groups[2].Value
    }
    return $found
}
# The texts as the built product holds them, read in a process of its own: a gate that calls this script loads the product itself.
$dll = Join-Path $repoRoot 'bin\Release\KingmakerMountedCombat.dll'; if (-not (Test-Path -LiteralPath $dll)) { throw 'Build the product first (scripts/Build-Local.ps1): the table holds its live texts.' }
$reader = @'
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false
$layout = (Get-Content -Raw -LiteralPath '@@LAB\environment-intake.json' | ConvertFrom-Json).requestedLayout; $managed = Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data\Managed'
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($s, $e) foreach ($dir in $managed, (Join-Path $managed 'UnityModManager')) { $p = Join-Path $dir ($e.Name.Split(',')[0] + '.dll'); if (Test-Path -LiteralPath $p) { return [Reflection.Assembly]::LoadFrom($p) } }; return $null })
$kmc = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes('@@DLL')); $any = [Reflection.BindingFlags]'Static,Instance,NonPublic,Public'
function Pairs($Type, [string]$Member) { $t = $kmc.GetType($Type, $true); $m = $t.GetField($Member, $any); if ($m) { $v = $m.GetValue($null) } else { $v = $t.GetProperty($Member, $any).GetValue($null, $null) }; [Linq.Enumerable]::ToArray([Collections.Generic.IEnumerable[Collections.Generic.KeyValuePair[string,string]]]$v) | ForEach-Object { [pscustomobject]@{ key = $_.Key; text = $_.Value } } }
$mounts = $kmc.GetType('KingmakerMountedCombat.Domain.CavalierMounts', $true); $shapes = @(foreach ($mount in $mounts.GetField('Stock', $any).GetValue($null)) { foreach ($beside in $false, $true) {
    $sizes = $mounts.GetMethod('Expected', $any).Invoke($null, @($mount, $beside)); [pscustomobject]@{ key = $mounts.GetMethod('DescriptionKey', $any).Invoke($null, @($mount, $sizes)); beside = $beside } } })
ConvertTo-Json -Compress -Depth 5 @{ mounts = @(Pairs 'KingmakerMountedCombat.Integration.CavalierBondBlueprints' 'EnglishText'); all = @(Pairs 'KingmakerMountedCombat.Integration.CavalierClassService' 'EnglishText'); shapes = $shapes }
'@.Replace('@@LAB', [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))).Replace('@@DLL', $dll)
$live = (& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -OutputFormat Text -EncodedCommand ([Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($reader)))) -join ''
if ($LASTEXITCODE -ne 0) { throw 'The texts of the built product could not be read.' }
$live = ConvertFrom-Json $live; $beside = @{}; foreach ($shape in $live.shapes) { $beside[$shape.key] = @($beside[$shape.key] | Where-Object { $_ }) + $(if ($shape.beside) { 'beside Call of the Wild' } else { 'the game alone' }) }
# As the source writes it, so that one form is compared and shown.
function Format-Live([string]$text) { return $text.Replace('\', '\\').Replace('"', '\"').Replace("`n", '\n') }

function Format-Cell([string]$text) { return $text.Replace('\n', '<br>').Replace('\"', '"').Replace('|', '\|') }

$lines = New-Object Collections.Generic.List[string]
$lines.AddRange([string[]]@('# Cavalier text table', '',
    ('Every Cavalier text a player can read. "Old text" is the text at commit `' + $base + '`. `<br>` marks a line break in the game.'),
    'A part in braces is a value: `{0}` is filled in by the game, and a named one stands for each alignment or saving throw.', '',
    'Generated by `scripts/New-CavalierTextTable.ps1`. Do not edit by hand.'))
$total = 0; $changed = 0; $seen = @{}
foreach ($path in @(Get-ChildItem -LiteralPath (Join-Path $repoRoot $folder) -Filter 'Cavalier*.cs' | Sort-Object Name)) {
    $now = Read-Texts ([IO.File]::ReadAllText($path.FullName)) $path.Name
    $listed = @(& git -C $repoRoot ls-tree --name-only $base ($folder + '/' + $path.Name)); if ($LASTEXITCODE -ne 0) { throw "Commit $base is not available." }
    $old = if ($listed.Count -eq 0) { @{} } else { Read-Texts ((& git -C $repoRoot show ($base + ':' + $folder + '/' + $path.Name)) -join "`n") $path.Name }
    if ($path.Name -ceq 'CavalierBondBlueprints.cs') {
        # What the source holds as one plain text must be the product's; what it puts together is the product's own.
        $held = [ordered]@{}; foreach ($pair in $live.mounts) { $held[$pair.key] = Format-Live $pair.text }
        foreach ($key in @($now.Keys)) { if ($key -like 'KMC.*' -and $held[$key] -cne $now[$key]) { throw "The built product holds another text for $key. Build it again." } elseif ($key -notlike '{*' -and $key -notlike 'KMC.*') { $held[$key] = $now[$key] } }
        $now = $held
    }
    foreach ($key in @($now.Keys)) { $seen[$key] = $now[$key] }
    $keys = @($now.Keys) + @($old.Keys | Where-Object { -not $now.Contains($_) })
    if ($keys.Count -eq 0) { continue }
    $lines.AddRange([string[]]@('', ('## ' + $path.BaseName), '', '| Key | Old text | New text |', '| --- | --- | --- |'))
    foreach ($key in $keys) {
        $total++
        $before = if ($old.Contains($key)) { Format-Cell $old[$key] } else { '(none)' }
        $after = if (-not $now.Contains($key)) { '(removed)' } elseif ($old.Contains($key) -and $now[$key] -ceq $old[$key]) { 'Unchanged' } else { Format-Cell $now[$key] }
        if ($after -cne 'Unchanged') { $changed++ }
        $shape = if ($now.Contains($key) -and $beside.ContainsKey($key)) { ' (' + ($beside[$key] -join ', and ') + ')' } else { '' }
        $lines.Add('| `' + $key + '`' + $shape + ' | ' + $before + ' | ' + $after + ' |')
    }
}
# Every text the product holds stands in the table with these words, or belongs to a row with a part in braces.
$forms = @($seen.Keys | Where-Object { $_ -like '*{*' } | ForEach-Object { '^' + ([regex]::Escape(($_ -creplace ' \(2\)$', '')) -creplace '\\\{\w+}', '.+') + '$' })
foreach ($pair in $live.all) {
    $key = $pair.key; if ($seen.ContainsKey($key)) { if ($seen[$key] -cne (Format-Live $pair.text)) { throw "The table holds another text for $key than the built product. Build it again." } }
    elseif (@($forms | Where-Object { $key -cmatch $_ }).Count -eq 0) { throw "The text $key of the built product is missing from the table." }
}
if ($total -lt 100) { throw "Only $total Cavalier texts were found." }
$content = ($lines -join "`r`n") + "`r`n"
if ($Check) {
    $held = if (Test-Path -LiteralPath $table) { [IO.File]::ReadAllText($table).Replace("`r`n", "`n") } else { '' }
    if ($held -cne $content.Replace("`r`n", "`n")) { throw 'docs/CAVALIER-TEXT-TABLE.md is out of date. Run scripts/New-CavalierTextTable.ps1.' }
} else { [IO.File]::WriteAllText($table, $content, (New-Object Text.UTF8Encoding $false)) }
Write-Output "PASS Cavalier text table: $total texts, $changed changed"
