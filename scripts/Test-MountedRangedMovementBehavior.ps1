<#
Offline movement-to-roll regression. Compile the production service, movement
reader and domain with their actual callbacks and simulated game objects.
Run in a fresh PowerShell process, directly or through Test-Tiers -Focused.
No game installation or live play is involved.
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$product = Join-Path $repo 'src/KingmakerMountedCombat'
$tests = Join-Path $repo 'tests/MountedRangedMovement'
$template = [IO.File]::ReadAllText((Join-Path $tests 'GameTemplate.cs'))

# The selected callbacks use either a block closed at the declaration's
# indentation or an expression body. Refuse missing or ambiguous members.
$callbacks = @{
    MountedPatchController = @('NativeMovementUpdatePrefix', 'RangedMovementPrefix', 'RangedMovementPostfix')
    MountedLifecycleSubscriber = @('HandleUnitLeaveCombat', 'HandleUnitJoinCombat', 'HandlePartyCombatStateChanged')
    MountedCombatController = @('CarriedCommandForMove')
    GameMountedRelationshipService = @('ObserveNativeTurnBasedModeChanged')
    MountedWorldService = @('ForActor')
    MountedWorldTurnCoordinator = @('TryReadCurrentMountTravel')
    PairedActivationLifecycle = @('CurrentPairedGrant')
}
foreach ($file in $callbacks.Keys) {
    $text = [IO.File]::ReadAllText((Join-Path $product "Integration/$file.cs"))
    foreach ($name in $callbacks[$file]) {
        $pattern = '(?ms)^(?<indent> +)(?:internal|public) (?:static )?\w+ ' + $name + '\([^)]*\)\s*(?:=>[^;]*;|\{.*?^\k<indent>\})'
        $members = [regex]::Matches($text, $pattern)
        $marker = "/* $name */"
        if ($members.Count -ne 1 -or !$template.Contains($marker)) { throw "Expected one $file.$name and its template marker." }
        $template = $template.Replace($marker, $members[0].Value.TrimStart())
    }
}

$directory = Join-Path ([IO.Path]::GetTempPath()) ('kmc-ranged-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($directory)
try {
    $game = Join-Path $directory 'Game.cs'
    [IO.File]::WriteAllText($game, $template)
    $sources = @($game, (Join-Path $tests 'MountedRangedMovementBehavior.cs'))
    $sources += @(
        'Integration/MountedRangedMovementService', 'Integration/MountedMovementStateAdapter.RangedMovement',
        'Domain/MountedRangedMovementPolicy', 'Domain/MountedRealTimeTravel', 'Domain/MountedBoundedFaultReport',
        'Domain/MountedPair', 'Domain/RelationshipState', 'Domain/MountedPairRegistry', 'Domain/PairedActivation',
        'Domain/PairedActivationSnapshot', 'Domain/MidEncounterAdoptionPolicy', 'Domain/MountedMovementState',
        'Logging/IModLogger'
    ) | ForEach-Object { Join-Path $product "$_.cs" }

    if ($PSVersionTable.PSVersion.Major -ge 7) {
        Add-Type -LiteralPath $sources -CompilerOptions '/langversion:7.3'
        $result = [MountedRangedMovementBehavior]::Main()
    } else {
        $vs = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio/Installer/vswhere.exe'
        $compiler = @(& $vs -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/Roslyn/csc.exe') | Select-Object -First 1
        if (!$compiler) { throw 'Visual Studio Roslyn compiler not found.' }
        $exe = Join-Path $directory 'MountedRangedMovementBehavior.exe'
        & $compiler /nologo /target:exe /langversion:7.3 "/out:$exe" @sources
        if ($LASTEXITCODE -ne 0) { throw 'Mounted ranged movement regression did not compile.' }
        & $exe
        $result = $LASTEXITCODE
    }
    if ($result -ne 0) { throw 'Mounted ranged movement regression failed.' }
} finally {
    [IO.Directory]::Delete($directory, $true)
}
