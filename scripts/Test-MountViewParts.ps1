[CmdletBinding()]
param([string]$Managed = 'C:/Program Files (x86)/Steam/steamapps/common/Pathfinder Kingmaker/Kingmaker_Data/Managed')
# A ridden mount never takes its rider's parts for its own (src/KingmakerMountedCombat/Integration/MountViewParts.cs). Offline, no native evidence:
#  1. the class as it is, on stand-ins that follow the game's rules (tests/MountViewParts): the vanished rider without the repair, and not with it;
#  2. what it reads from the game by name or token is there, because a missing field would make the repair silently do nothing;
#  3. it is told when a pair joins and parts, and its three hooks are registered.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot; $script:fail = 0; $script:pass = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$csc = @(& $vswhere -latest -products * -find 'MSBuild/**/Roslyn/csc.exe')[0]
if (-not $csc) { throw 'The C# compiler of the build tools was not found.' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('kmc-mountviewparts-' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($work)
try {
    $exe = Join-Path $work 'trial.exe'
    $said = & $csc /nologo /langversion:7.3 /warn:0 "/out:$exe" (Join-Path $root 'tests/MountViewParts/MountViewPartsTemplate.cs') (Join-Path $root 'src/KingmakerMountedCombat/Integration/MountViewParts.cs')
    if ($LASTEXITCODE -ne 0) { throw ('The trial does not compile: ' + ($said -join ' ')) }
    $lines = @(& $exe); $code = $LASTEXITCODE; $lines; Check ($code -eq 0) 'every trial of the class'
} finally { Remove-Item -LiteralPath $work -Recurse -Force }
[AppDomain]::CurrentDomain.add_ReflectionOnlyAssemblyResolve({ param($sender, $asked) $path = Join-Path $Managed (($asked.Name -split ',')[0] + '.dll'); if (Test-Path -LiteralPath $path) { [Reflection.Assembly]::ReflectionOnlyLoadFrom($path) } else { [Reflection.Assembly]::ReflectionOnlyLoad($asked.Name) } })
$game = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $Managed 'Assembly-CSharp.dll')); $own = [Reflection.BindingFlags]'Instance,NonPublic,Public,DeclaredOnly'
foreach ($field in @('Kingmaker.View.EntityViewBase','m_Colliders','List`1'), @('Kingmaker.Visual.MaterialEffects.StandardMaterialController','m_Materials','List`1'), @('Kingmaker.Visual.MaterialEffects.StandardMaterialController','m_MaterialSettings','Dictionary`2')) {
    $found = $game.GetType($field[0], $true).GetField($field[1], $own); Check ($null -ne $found -and -not $found.IsPublic -and $found.FieldType.Name -ceq $field[2]) "the game keeps $($field[0].Split('.')[-1]).$($field[1])"
}
$body = $game.GetType('Kingmaker.View.EntityViewBase', $true).GetField('m_Colliders', $own).FieldType.GetGenericArguments()[0]
Check ($body.FullName -ceq 'UnityEngine.Collider' -and $body.GetProperty('enabled').CanWrite -and $body.GetProperty('enabled').PropertyType.Name -ceq 'Boolean') 'what a view lists for clicks can be switched on and off'
$hooks = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Integration/MountedPatchController.cs'))
foreach ($hook in @('Kingmaker.Visual.BloodyFaceController','UpdateRenderers',0x06000E6B,'ViewBleedsPostfix','Bleeds'), @('Kingmaker.View.EntityViewBase','UpdateCachedRenderersAndColliders',0x06001768,'ViewListedPostfix','Listed'), @('Kingmaker.Visual.MaterialEffects.StandardMaterialController','ReinitMaterials',0x06001180,'ViewGatheredPostfix','Gathered')) {
    $method = $game.ManifestModule.ResolveMethod($hook[2]); $token = '0x{0:X8}' -f $hook[2]
    Check ($method.Name -ceq $hook[1] -and $method.DeclaringType.FullName -ceq $hook[0] -and $hooks.Contains("PatchExact(typeof($($hook[0])), `"$($hook[1])`", $token,") -and
        $hooks -cmatch "void $($hook[3])\([^)]*\) => MountViewParts\.$($hook[4])\(__instance\);") "the hook behind $($hook[1])"
}
Check ($hooks -cmatch 'ViewListingPrefix\(Kingmaker\.View\.EntityViewBase __instance, bool updateVisibility\) => MountViewParts\.Listing\(__instance, updateVisibility\);' -and
    (@($game.ManifestModule.ResolveMethod(0x06001768).GetParameters() | ForEach-Object { $_.Name }) -join ',') -ceq 'updateVisibility') 'the hook before UpdateCachedRenderersAndColliders names the game''s own argument'
$pair = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Integration/KingmakerMountedPairRuntime.cs'))
Check ($pair -cmatch 'riderAttachmentLease\.Acquire\(riderView\.transform, positionAnchor\);[\s\S]{0,300}?MountViewParts\.Joined\(mountView, riderView\);') 'a pair that joins is told'
Check ($pair -cmatch 'riderAttachmentLease\.Restore\(\);[\s\S]{0,700}?MountViewParts\.Parted\(mountView, ') 'a pair that parts is told'
Write-Output "MOUNT VIEW PARTS CONTRACT PASS=$($script:pass) FAIL=$($script:fail)"
if ($script:fail -ne 0) { exit 1 }
