# Q12 examines the installed loader sequence recorded by RuntimeLoaderInventory.
# UnityModManager 0.33.0 builds modEntries with TopoSort and activates in that order.
# The public hire's class list and version inventory are separate required observations.
# Version is the product version of the candidate under test, from its own package.
function Test-KmcCavalierInstalledOrder($Inventory, [string]$Version) {
    if ($Version -cnotmatch '^\d+\.\d+\.\d+\z') { return $false }
    if ($Inventory -isnot [pscustomobject] -or $Inventory.capturedInNativeProcess -isnot [bool] -or
        !$Inventory.capturedInNativeProcess -or $Inventory.modEntries -isnot [array] -or $Inventory.loadedAssemblies -isnot [array]) { return $false }
    $partners = [ordered]@{
        CallOfTheWild = '1.14.4c-2.1'
        KingmakerGunslinger = '0.0.140'
        KingmakerMountedCombat = $Version
        ProperFlanking2 = '1.2.3-2.1'
    }
    $i = 0
    foreach ($mod in $Inventory.modEntries) {
        if ($mod -isnot [pscustomobject] -or $mod.id -isnot [string]) { return $false }
        if (!$partners.Contains($mod.id)) { continue }
        if ($i -ge $partners.Count -or $mod.id -cne @($partners.Keys)[$i] -or
            $mod.enabled -isnot [bool] -or !$mod.enabled -or $mod.active -isnot [bool] -or !$mod.active -or
            $mod.version -isnot [string] -or $mod.version -cne $partners[$mod.id]) { return $false }
        $i++
    }
    if ($i -ne $partners.Count) { return $false }
    $identities = @{
        UnityModManager = @('54059519-2754-445a-b5ee-fdb9326336e2','63e5baf7b1738e4091b5fd17ccb738ecdb4d1dbf246061dfd55dc52835d52691')
        CallOfTheWild = @('8caab254-aacf-4811-8093-44b9184e6e53','4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915')
        KingmakerGunslinger = @('842d73db-a49f-459f-9b47-ca80cf0f273a','00ef67570d30e4ff9c54a2ad2027393660436d5724bcee2bb99e4c5718e966fd')
        ProperFlanking20 = @('980f03cb-a29f-4ed1-9903-086f5ab23328','b12baf538f0568b51c3b0e26d8d061d0cc3ad61a18b3e63c8b008c439b8a2666')
    }
    foreach ($name in $identities.Keys) {
        $found = @($Inventory.loadedAssemblies | Where-Object { $_.name -eq $name })
        if ($found.Count -ne 1 -or $found[0] -isnot [pscustomobject]) { return $false }
        $dll = $found[0]
        if ($dll.name -isnot [string] -or $dll.name -cne $name -or $dll.dynamic -isnot [bool] -or $dll.dynamic -or
            $dll.mvid -isnot [string] -or $dll.mvid -cne $identities[$name][0] -or
            $dll.sha256 -isnot [string] -or $dll.sha256 -cne $identities[$name][1]) { return $false }
    }
    return $true
}
