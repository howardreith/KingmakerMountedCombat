[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 08A focused gate (charter C08A-1 to C08A-3). Offline only; not native evidence.
# The compiled product registers the class in a library of genuine Kingmaker objects and offers it in the genuine class list. The genuine
# LevelUpController takes all twelve class and order paths from level 1 to 20, and every level is compared with a table transcribed from
# the charter (scripts/cavalier/CavalierCatalogProbe.cs). The cases around it (CavalierCatalogCases.cs) cover the offer and its refusals,
# the level-up screen with choices taken back, the character sheet, saving and the removal check; CavalierCatalogSafety.cs covers an offer
# that ends during a level-up, a real switch-off during one, patches that stand or fall together, a rewritten class list, class rows a screen kept, the dungeon's class boon and the action bars.
# An order without its abilities is reported as INCOMPLETE, apart from failures, and the gate then exits with 3: it never passes without all six.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
# The table of old and new texts is written from the source and must match it.
& (Join-Path $PSScriptRoot 'New-CavalierTextTable.ps1') -Check
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
# The identities of main at the start of Sprint 04: a save or another mod can name any of them.
$prior = [string[]][IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'cavalier\fixtures\prior-identities-607afd67.txt'))
# The lab's read-only dump of the native blueprints, where the icon donors are looked up when it is present.
$dump = [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..\..\KingmakerBuffPlannerLab\native-blueprints-2.1.7b\extracted'))
$service = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\CavalierClassService.cs'))
$switch = [regex]::Matches($service, 'internal static readonly bool OfferedInOrdinaryPlay = (true|false);')
if ($switch.Count -ne 1) { throw 'The public switch is not the one line it must be.' }
# A patch only the Cavalier needs goes through the policy that can leave it out, whichever order adds it.
$patches = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\MountedPatchController.cs'))
$hard = @([regex]::Matches($patches, 'PatchExact\(typeof[^;]*?nameof\(PatchMethods\.(Cavalier|Tactician|SaveActions|ApplyChargeArmor)\w*') | ForEach-Object { $_.Value.Substring(0, 90) })
if ($hard.Count -ne 0 -or [regex]::Matches($patches, 'PatchCavalier\((null|CavalierPatchPolicy\.\w+), typeof').Count -lt 24) { throw ('A Cavalier patch would stop Mounted Combat: ' + ($hard -join '; ')) }
# Patches that depend on each other name one group, and the group is settled after the last registration.
$groups = @{}; [regex]::Matches($patches, 'PatchCavalier\(CavalierPatchPolicy\.(\w+), typeof') | ForEach-Object { $groups[$_.Groups[1].Value]++ }
if ($groups.Tactician -ne 8 -or $groups.BonusFeat -ne 2 -or $groups.ChargeDamage -ne 1 -or $groups.StealGlory -ne 2 -or
    [regex]::Matches($patches, 'PatchCavalier\([^;]*?nameof\(PatchMethods\.Tactician').Count -ne 8 -or
    ((@([regex]::Matches($patches, 'PatchCavalier\(CavalierPatchPolicy\.StealGlory, typeof\(UnitCombatEngagementController\), "(\w+)"') | ForEach-Object { $_.Groups[1].Value }) | Sort-Object) -join ',') -cne 'ForceAttackOfOpportunity,Tick' -or
    $patches.LastIndexOf('CavalierPatchPolicy.Settle();') -lt $patches.LastIndexOf('PatchCavalier(CavalierPatchPolicy.')) { throw 'Cavalier patches that depend on each other are not registered as one group.' }
# An unload is refused while a level that needs the mod is open, before the class is withdrawn and anything is disposed.
$root = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\CompositionRoot.cs')); $unload = $root.IndexOf('public void Dispose()')
$open = $root.IndexOf('if (CavalierLevelSessions.Pending())', $unload); if ($open -lt 0 -or $open -gt $root.IndexOf('cavalierClass.WithdrawPrivatePublication', $unload)) { throw 'An unload does not wait for an open level.' }
. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCatalogProbe.cs, CavalierCatalogCases.cs, CavalierCatalogSafety.cs
# The product holds the six order pictures of the art manifest, byte for byte, each a readable 64 pixel picture on transparency, and no master.
Add-Type -AssemblyName System.Drawing
$art = @(([IO.File]::ReadAllText((Join-Path $repoRoot 'assets-source\cavalier-orders\manifest.json')) | ConvertFrom-Json).files | Where-Object { $_.path -like 'src/*' })
$held = @($kmc.GetManifestResourceNames() | Where-Object { $_ -match 'CavalierOrder' })
if ($art.Count -ne 6 -or $held.Count -ne 6) { throw ('Not six order pictures: ' + $art.Count + ' in the manifest, ' + $held.Count + ' in the product.') }
foreach ($file in $art) {
    $buffer = New-Object IO.MemoryStream; $stream = $kmc.GetManifestResourceStream('KingmakerMountedCombat.Assets.' + ($file.path -split '/')[-1])
    if ($null -eq $stream) { throw ('The product lacks ' + $file.path) }
    $stream.CopyTo($buffer); $sha = [Security.Cryptography.SHA256]::Create().ComputeHash($buffer.ToArray())
    if (([BitConverter]::ToString($sha) -replace '-').ToLowerInvariant() -cne $file.sha256) { throw ('Not the picture of the manifest: ' + $file.path) }
    $picture = New-Object Drawing.Bitmap $buffer
    if ($picture.Width -ne 64 -or $picture.Height -ne 64 -or $picture.GetPixel(0, 0).A -ne 0 -or $picture.GetPixel(32, 4).A -ne 255) { throw ('Not a 64 pixel ring on transparency: ' + $file.path) }
    $picture.Dispose()
}
Write-Output '  The product embeds the six order pictures of the art manifest.'
Write-Output ('  The public switch is ' + $(if ($switch[0].Groups[1].Value -ceq 'true') { 'ON: ordinary play offers the class once it validates' } else { 'OFF: ordinary play never offers the class' }))
try { exit ([CavalierChassisProbe]::RunCatalog($kmc, $dump, $prior)) }
catch { Write-Output $_.Exception.ToString(); exit 1 }
