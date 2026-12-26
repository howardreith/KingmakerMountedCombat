# Passive owner-session checks. Source after runtime/RuntimeHarness.Common.ps1.
# Neither this library nor the offline rehearsal admits a launch or a verdict.
Set-StrictMode -Version Latest

function Assert-KmcOwnerSeparateTrees([string[]]$Roots) {
    if ($Roots.Count -lt 2) { throw 'Missing protected or disposable tree.' }
    $seen = @()
    foreach ($path in $Roots) {
        if ($path -cnotmatch '^[A-Za-z]:\\[^:~]+$' -or $path -match '[. ](\\|$)' -or
            $path -cne [IO.Path]::GetFullPath($path).TrimEnd('\') -or ![IO.Directory]::Exists($path)) {
            throw 'An owner tree must use its full ordinary local directory name.'
        }
        Assert-KmcNotReparsePoint $path 'owner tree'
        $prefix = $path + '\'
        foreach ($other in $seen) {
            if ($prefix.StartsWith($other, [StringComparison]::OrdinalIgnoreCase) -or
                $other.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
                throw 'An owner tree overlaps another tree.'
            }
        }
        $seen += $prefix
    }
}

function Get-KmcOwnerTreeSnapshot([string]$Root, [ValidateSet('save-root','mods-root')][string]$Scope = 'save-root') {
    # Include the root and empty directories as well as every file, with no
    # exclusions. The ordinary launcher and its other continuity checks still apply.
    $tree = Get-KmcQualificationTreeInventory -Root $Root -Scope $Scope
    $attributes = foreach ($entry in $tree.entries) {
        [int][IO.File]::GetAttributes((Join-Path $Root $entry.path))
    }
    return [pscustomobject][ordered]@{
        rootWriteTicks = [IO.Directory]::GetLastWriteTimeUtc($tree.root).Ticks
        rootAttributes = [int][IO.File]::GetAttributes($tree.root)
        attributes = @($attributes)
        tree = $tree
    }
}

function Assert-KmcOwnerTreeRestored($Before, $After, [string]$Description) {
    foreach ($capture in $Before,$After) {
        [void](Assert-KmcQualificationTreeInventorySchema $capture.tree $Before.tree.scope $Before.tree.root $Description)
        if ($capture.attributes -isnot [Array] -or $capture.attributes.Count -ne $capture.tree.entries.Count -or
            $capture.rootWriteTicks -isnot [long] -or $capture.rootWriteTicks -le 0) {
            throw "$Description incomplete root or entry metadata."
        }
    }
    [void](Assert-KmcQualificationTreeInventoriesEqual $Before.tree $After.tree $Description)
    if ($Before.rootWriteTicks -ne $After.rootWriteTicks -or $Before.rootAttributes -ne $After.rootAttributes -or
        ($Before.attributes -join ',') -cne ($After.attributes -join ',')) {
        throw "$Description root or attributes changed."
    }
}

function Assert-KmcOwnerSaveScope([string]$RunRoot, [string]$ObservedSavePath, [string]$ObservedStash,
    [string[]]$ProtectedRoots) {
    # These are observations to compare with a separately admitted run root,
    # never hints from which to choose a new root.
    if (!$ProtectedRoots -or $ObservedSavePath -cne (Join-Path $RunRoot 'Saved Games') -or
        $ObservedStash -cne (Join-Path $RunRoot 'Areas')) { throw 'Save or Areas path is outside its assigned root.' }
    Assert-KmcOwnerSeparateTrees (@($RunRoot) + $ProtectedRoots)
    if (![IO.Directory]::Exists($ObservedSavePath) -or ![IO.Directory]::Exists($ObservedStash)) {
        throw 'Missing save root or Areas folder.'
    }
    Assert-KmcDirectoryTreeCloneable $RunRoot 'owner session'
}

function Assert-KmcOwnerColdCopy([string]$WriterRoot, [string]$ColdRoot, [string]$Manual, [string]$ExpectedSha256) {
    Assert-KmcOwnerSeparateTrees @($WriterRoot,$ColdRoot)
    if ($Manual -cnotmatch '\AManual_[1-9][0-9]*_[A-Za-z0-9_]+\.zks\z' -or
        $ExpectedSha256 -cnotmatch '\A[0-9a-f]{64}\z') { throw 'Missing exact Manual name or SHA-256.' }
    foreach ($folder in $WriterRoot,$ColdRoot) {
        $path = Join-Path $folder $Manual
        Assert-KmcRecoveryLeafNoLinks $path 'owner Manual'
        if ((Get-Item -LiteralPath $path).Length -le 0 -or (Get-KmcSha256 $path) -cne $ExpectedSha256) {
            throw 'Manual or its ordinary copy differs from the writer pin.'
        }
    }
    $files = @(Get-ChildItem -Force -LiteralPath $ColdRoot)
    if ($files.Count -ne 1 -or $files[0].Name -cne $Manual) { throw 'The cold root must contain just the pinned Manual.' }
}

# The inputs are two complete slot inventories around ONE ordinary autosave,
# paired with the settings observed at that write. Do not project Ironman or
# the lab's forced one-slot mode onto a normal player's session.
function Get-KmcOwnerRotatedSlot($Before, $After, [string]$GameId, $Capacity, $AutosaveEnabled, $OnlyOneSave) {
    if ($AutosaveEnabled -isnot [bool] -or !$AutosaveEnabled -or $OnlyOneSave -isnot [bool] -or $OnlyOneSave -or
        ($Capacity -isnot [int] -and $Capacity -isnot [long]) -or $Capacity -lt 2 -or
        [string]::IsNullOrWhiteSpace($GameId)) { throw 'Expected normal multi-slot autosaves.' }
    $tables = foreach ($inventory in $Before,$After) {
        $table = @{}
        foreach ($save in $inventory) {
            Assert-KmcExactProperties $save @('leaf','gameId','systemSaveTimeTicks','sha256') 'slot'
            if ($save.leaf -isnot [string] -or $save.leaf -cnotmatch '\AAuto_[1-9][0-9]*\.zks\z' -or $table.ContainsKey($save.leaf) -or
                $save.gameId -isnot [string] -or [string]::IsNullOrWhiteSpace($save.gameId) -or
                ($save.systemSaveTimeTicks -isnot [long] -and $save.systemSaveTimeTicks -isnot [int]) -or $save.systemSaveTimeTicks -le 0 -or
                $save.sha256 -isnot [string] -or $save.sha256 -cnotmatch '\A[0-9a-f]{64}\z') { throw 'Invalid or repeated Auto slot.' }
            $table[$save.leaf] = $save
        }
        $table
    }
    $matching = @($tables[0].Values | Where-Object gameId -CEQ $GameId | Sort-Object systemSaveTimeTicks)
    if ($matching.Count -ne $Capacity -or $matching[0].systemSaveTimeTicks -eq $matching[1].systemSaveTimeTicks) {
        throw 'Need a full campaign and a unique oldest Auto slot.'
    }
    if ($tables[0].Count -ne $tables[1].Count) { throw 'Auto slot count changed.' }
    foreach ($old in $tables[0].Values) {
        $new = $tables[1][$old.leaf]
        if ($null -eq $new -or $new.gameId -cne $old.gameId) { throw 'Auto slot or campaign changed.' }
        if ($old.leaf -ceq $matching[0].leaf) {
            if ($new.sha256 -ceq $old.sha256 -or $new.systemSaveTimeTicks -le $matching[-1].systemSaveTimeTicks) {
                throw 'The oldest Auto slot did not rotate.'
            }
        } elseif ($new.sha256 -cne $old.sha256 -or $new.systemSaveTimeTicks -ne $old.systemSaveTimeTicks) {
            throw 'An unselected Auto slot changed.'
        }
    }
    return $matching[0].leaf
}
