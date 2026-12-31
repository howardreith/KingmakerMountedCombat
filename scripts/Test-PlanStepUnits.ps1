# The one piece of a native plan run that reads the plan's own steps before anything happens in the game (Diagnostics/PlanStepUnits.cs): compiled as it is,
# with the game's own Newtonsoft.Json, and tried on every step of every plan. Offline; needs no game. Run 51930865509 and every companion plan of that
# commit ended there: a picture's label was read as a yes or no, which no other offline check could see.
param([string]$Managed = 'C:/Program Files (x86)/Steam/steamapps/common/Pathfinder Kingmaker/Kingmaker_Data/Managed')
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$json = Join-Path $Managed 'Newtonsoft.Json.dll'; [void][Reflection.Assembly]::LoadFrom($json)
$source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/PlanStepUnits.cs')).Replace('internal static', 'public static')
if (-not ('KingmakerMountedCombat.Diagnostics.PlanStepUnits' -as [type])) { Add-Type -TypeDefinition $source -ReferencedAssemblies $json, 'System.Core', 'System' }
function Get-Named([string]$Step) { return @([KingmakerMountedCombat.Diagnostics.PlanStepUnits]::Named([Newtonsoft.Json.Linq.JObject]::Parse($Step)) | ForEach-Object { [string]$_.ToString() }) }
$steps = 0; $seats = 0
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'runtime/cavalier-plans') -Filter '*.json' | Where-Object { $_.Name -cne 'manifest.json' }) {
    foreach ($step in (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($file.FullName))).steps) {
        $id = [string]$step.id; $has = @($step.PSObject.Properties.Name); $steps++
        try { $named = @(Get-Named (ConvertTo-Json $step -Depth 20 -Compress)) } catch { throw "$($file.Name) step ${id}: $($_.Exception.Message)" }
        $expected = @(foreach ($key in 'actor','target','unit','taker') { if ($has -ccontains $key) { [string]$step.$key } })
        if ([string]$step.do -ceq 'observe' -and $has -ccontains 'seat') { $seats++; $expected += @($step.units | ForEach-Object { [string]$_ }) }
        if ([string]$step.do -ceq 'mount' -and ($has -ccontains 'loses' -or $has -ccontains 'traced')) { $expected += [string]$step.actor + 'Mount' }
        if (($named -join '|') -cne ($expected -join '|')) { throw "$($file.Name) step $id is about '$($named -join ', ')', not '$($expected -join ', ')'." }
    }
}
if ($steps -lt 1000 -or $seats -lt 100) { throw "Only $steps steps and $seats seats were read." }
Write-Output "Plan steps: $steps read, $seats of them seats"
