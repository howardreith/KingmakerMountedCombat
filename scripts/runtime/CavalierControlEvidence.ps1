# The feature identities (guid|rank|source|name) are a multiset. Only the single known Gunslinger addition is admitted; every other property must agree.
function Test-KmcCavalierControlUnchanged($Before, $After) {
    if ($null -eq $Before -or $null -eq $After) { return $false }
    $ordinal = [StringComparison]::Ordinal
    if ([string]::Equals(($Before | ConvertTo-Json -Depth 6 -Compress), ($After | ConvertTo-Json -Depth 6 -Compress), $ordinal)) { return $true }
    $explainedName = 'KMG_ExpandedSummoning_AlignmentMode_Feature'; $explainedGuid = '3ade320ab096401b9da60c6279701458'
    $explainedIdentity = $explainedGuid + '|1||' + $explainedName
    foreach ($side in @($Before, $After)) {
        foreach ($required in @('features', 'featureIdentities', 'featureCount')) { if ($null -eq $side.PSObject.Properties[$required]) { return $false } }
        if ($side.featureIdentities -isnot [System.Array] -or $side.features -isnot [System.Array]) { return $false }
        if (@($side.featureIdentities | Where-Object { $_ -isnot [string] -or ([string]$_).Split('|').Count -ne 4 }).Count -ne 0 -or @($side.features | Where-Object { $_ -isnot [string] }).Count -ne 0) { return $false }
        # Identities, names and count agree: the identities' name parts equal the names as a multiset.
        if (@($side.featureIdentities).Count -ne @($side.features).Count -or @($side.features).Count -ne [long]$side.featureCount) { return $false }
        $idNames = [string[]]@(@($side.featureIdentities) | ForEach-Object { ([string]$_).Split('|')[3] }); [Array]::Sort($idNames, [StringComparer]::Ordinal)
        $names = [string[]]@($side.features); [Array]::Sort($names, [StringComparer]::Ordinal)
        for ($index = 0; $index -lt $names.Count; $index++) { if (-not [string]::Equals($idNames[$index], $names[$index], $ordinal)) { return $false } }
    }
    $beforeIds = [string[]]@($Before.featureIdentities); $afterIds = [string[]]@($After.featureIdentities)
    $beforeNames = [string[]]@($Before.features); $afterNames = [string[]]@($After.features)
    # No prior instance of the explained blueprint (by guid or name, any rank or source); exactly one after, by identity and by name.
    if (@($beforeIds | Where-Object { $_.StartsWith($explainedGuid + '|', $ordinal) -or $_.EndsWith('|' + $explainedName, $ordinal) }).Count -ne 0 -or
        @($beforeNames | Where-Object { [string]::Equals($_, $explainedName, $ordinal) }).Count -ne 0) { return $false }
    if (@($afterIds | Where-Object { [string]::Equals($_, $explainedIdentity, $ordinal) }).Count -ne 1 -or
        @($afterNames | Where-Object { [string]::Equals($_, $explainedName, $ordinal) }).Count -ne 1) { return $false }
    $restIds = [string[]]@($afterIds | Where-Object { -not [string]::Equals($_, $explainedIdentity, $ordinal) }); [Array]::Sort($restIds, [StringComparer]::Ordinal)
    $sortedBefore = [string[]]$beforeIds.Clone(); [Array]::Sort($sortedBefore, [StringComparer]::Ordinal)
    if ($restIds.Count -ne $sortedBefore.Count) { return $false }
    for ($index = 0; $index -lt $restIds.Count; $index++) { if (-not [string]::Equals($restIds[$index], $sortedBefore[$index], $ordinal)) { return $false } }
    $restNames = [string[]]@($afterNames | Where-Object { -not [string]::Equals($_, $explainedName, $ordinal) })
    if ($restNames.Count -ne $beforeNames.Count -or [long]$After.featureCount -ne [long]$Before.featureCount + 1) { return $false }
    for ($index = 0; $index -lt $restNames.Count; $index++) { if (-not [string]::Equals($restNames[$index], $beforeNames[$index], $ordinal)) { return $false } }
    if (@($After.PSObject.Properties).Count -ne @($Before.PSObject.Properties).Count) { return $false }
    foreach ($property in @($Before.PSObject.Properties)) {
        if ($property.Name -cin @('features', 'featureIdentities', 'featureCount')) { continue }
        $other = $After.PSObject.Properties[$property.Name]
        if ($null -eq $other -or -not [string]::Equals(($property.Value | ConvertTo-Json -Depth 6 -Compress), ($other.Value | ConvertTo-Json -Depth 6 -Compress), $ordinal)) { return $false }
    }
    return $true
}
