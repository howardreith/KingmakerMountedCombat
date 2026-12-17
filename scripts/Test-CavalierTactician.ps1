[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 03A focused gate (charter C03A-1 to C03A-3). Offline only; not native evidence.
#  1. The exact production rules and share-holder algorithm (src/KingmakerMountedCombat/Domain/CavalierTacticianRules.cs), compiled
#     from source and driven against a model of the native Kingmaker 2.1.7b feature collection: AddFact of a feat the unit already
#     holds returns that same fact without a rank (teamwork feats have one rank), and RemoveFact of a rank-1 fact removes it. The
#     model first reproduces the native AddFacts/AddFactsFromCaster capture (an ally's own feat is removed when a share ends), which
#     is why the production algorithm never adopts a fact it did not create.
#  2. The compiled product's registration and variant visibility (scripts/cavalier/CavalierProbe.cs RunTactician) on genuine
#     Kingmaker blueprint and unit types created without the engine.
# The live share, recipients, durations, pool, level-up isolation and save behaviour are native scenarios with their own runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rulesPath = Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierTacticianRules.cs'
$publicize = { param($text) $text.Replace('internal static class', 'public static class').Replace('internal sealed class', 'public sealed class').Replace('internal interface', 'public interface').Replace('internal ', 'public ') }
$rules = & $publicize ([IO.File]::ReadAllText($rulesPath))
$model = @'
namespace TacticianModel
{
    using System.Collections.Generic;
    using System.Linq;
    using KingmakerMountedCombat.Domain;
    // One feature object per held feat, as FeatureCollection keeps it.
    public sealed class FactObject { public string Feat; public string Source; public FactObject(string feat, string source) { Feat = feat; Source = source; } }
    public sealed class Unit
    {
        public readonly List<FactObject> Facts = new List<FactObject>();
        public readonly List<Holder> Holders = new List<Holder>();
        public bool LevelUp;
        // Native FeatureCollection.AddFact: an existing feature of a rank-1 blueprint is returned unchanged.
        public FactObject NativeAdd(string feat, string source) { var held = Facts.FirstOrDefault(f => f.Feat == feat); if (held != null) return held; var made = new FactObject(feat, source); Facts.Add(made); return made; }
        // Native FeatureCollection.RemoveFact(Fact): a rank-1 feature is removed.
        public void NativeRemove(FactObject fact) { Facts.Remove(fact); foreach (var h in Holders.ToArray()) h.OnLost(fact); }
        public bool Has(string feat) { return Facts.Any(f => f.Feat == feat); }
        // A grant from another source: the native add, then the production AddFact postfix tells each holder of this unit.
        public FactObject ForeignAdd(string feat, string source) { var fact = NativeAdd(feat, source); foreach (var h in Holders.ToArray()) CavalierTacticianHolders.Adopted(h, fact); return fact; }
        public Holder Share(string feat, string source) { var h = new Holder(this, feat, source); Holders.Add(h); h.Activate(); return h; }
    }
    public sealed class Holder : ITacticianHolder<FactObject>, ITacticianFacts<FactObject>
    {
        readonly Unit unit; public readonly string Feat, Source; bool active; bool mutating;
        public FactObject Created { get; set; }
        public bool Suspended { get; set; }
        public bool Live { get { return active; } }
        public Holder(Unit unit, string feat, string source) { this.unit = unit; Feat = feat; Source = source; }
        public bool HasFeat() { return unit.Has(Feat); }
        public bool Holds(FactObject fact) { return unit.Facts.Contains(fact); }
        public FactObject Add() { mutating = true; try { return unit.NativeAdd(Feat, "share:" + Source); } finally { mutating = false; } }
        public void Remove(FactObject fact) { mutating = true; try { unit.NativeRemove(fact); } finally { mutating = false; } }
        IEnumerable<ITacticianHolder<FactObject>> Peers { get { return unit.Holders.Where(h => h != this && h.Feat == Feat).Cast<ITacticianHolder<FactObject>>().ToArray(); } }
        public void Activate() { active = true; CavalierTacticianHolders.Acquire(this, this, unit.LevelUp); }
        public void End() { active = false; CavalierTacticianHolders.Release(this, this, Peers); unit.Holders.Remove(this); }
        public void Suspend() { CavalierTacticianHolders.Suspend(this, this); }
        public void Resume() { CavalierTacticianHolders.Resume(this, this, Peers); }
        public void OnLost(FactObject fact) { if (mutating || !active || fact.Feat != Feat) return; CavalierTacticianHolders.Lost(this, this, Peers, fact, unit.LevelUp); }
        public void Strip() { CavalierTacticianHolders.Suspend(this, this); }
    }
    // The native share buff (AddFacts / AddFactsFromCaster): it records whatever AddFact returned and removes it on deactivation.
    public sealed class NativeCapture
    {
        readonly Unit unit; FactObject applied;
        public NativeCapture(Unit unit, string feat) { this.unit = unit; applied = unit.NativeAdd(feat, "native"); }
        public void End() { if (applied != null) unit.NativeRemove(applied); applied = null; }
    }
}
'@
if (-not ('TacticianModel.Unit' -as [type])) { Add-Type -TypeDefinition ($rules + [Environment]::NewLine + $model) -Language CSharp }
$R = [KingmakerMountedCombat.Domain.CavalierTacticianRules]

# C03A-1 / C03A-2 tables.
foreach ($level in 1..20) {
    Check ($R::EarnedChoices($level) -eq @(@(1, 9, 17) | Where-Object { $_ -le $level }).Count) "C03A-1 level $level has $($R::EarnedChoices($level)) earned picks"
    Check ($R::DailyUses($level) -eq 1 + [Math]::Floor($level / 5) -and $R::NativeResourceAmount($level) -eq $R::DailyUses($level)) "C03A-2 level $level pool $($R::DailyUses($level)) equals the native resource formula"
    Check ($R::DurationRounds($level) -eq 3 + [Math]::Floor($level / 2)) "C03A-2 level $level shares for $($R::DurationRounds($level)) rounds"
}
Check ((@(1, 9, 17, 20) | ForEach-Object { $R::DurationRounds($_) }) -join ',' -ceq '3,7,11,13') 'C03A-2 durations 3/7/11/13 at levels 1/9/17/20'
Check ((@(1, 9, 17, 20) | ForEach-Object { $R::DailyUses($_) }) -join ',' -ceq '1,2,4,5') 'C03A-2 uses 1/2/4/5 at levels 1/9/17/20'
Check ((@(4, 5, 9, 10, 14, 15, 19, 20) | ForEach-Object { $R::DailyUses($_) }) -join ',' -ceq '1,2,2,3,3,4,4,5') 'C03A-2 pool transitions at 4-5, 9-10, 14-15 and 19-20'
Check (-not $R::IsSwift(8) -and $R::IsSwift(9)) 'C03A-2 standard action through level 8, swift from level 9'
Check ($R::DailyUses(0) -eq 0 -and $R::DurationRounds(0) -eq 0 -and $R::EarnedChoices(0) -eq 0) 'no pool, duration or pick below level 1'
$refusal = [KingmakerMountedCombat.Domain.CavalierTacticianRules+RecipientRefusal]
$cases = [ordered]@{
    'an eligible ally' = @(@($false, $false, $true, $true, $false, $false, $true), 'None')
    'the caster' = @(@($true, $false, $true, $true, $false, $false, $true), 'Caster')
    'a hostile' = @(@($false, $true, $true, $true, $false, $false, $true), 'Hostile')
    'an unconscious ally' = @(@($false, $false, $false, $true, $false, $false, $true), 'Unconscious')
    'an ally beyond 30 feet' = @(@($false, $false, $true, $false, $false, $false, $true), 'OutOfRange')
    'a blinded ally' = @(@($false, $false, $true, $true, $true, $false, $true), 'CannotSee')
    'an ally who cannot see the invisible caster' = @(@($false, $false, $true, $true, $false, $true, $true), 'CannotSee')
    'an ally without line of sight' = @(@($false, $false, $true, $true, $false, $false, $false), 'CannotSee')
}
foreach ($name in $cases.Keys) { $a = $cases[$name][0]; Check ([string]$R::Recipient($a[0], $a[1], $a[2], $a[3], $a[4], $a[5], $a[6]) -ceq $cases[$name][1]) ("C03A-2 recipient rule: " + $name + ' -> ' + $cases[$name][1]) }
Check ($R::MayShare($true, $true) -and -not $R::MayShare($false, $true) -and -not $R::MayShare($true, $false)) 'C03A-1 only a feat earned through Tactician and still held can be shared'

# The native capture, reproduced on the model: this is the behaviour the production design must not have.
$u = New-Object TacticianModel.Unit
$own = $u.NativeAdd('Outflank', 'level-up')
$capture = New-Object TacticianModel.NativeCapture($u, 'Outflank')
$capture.End()
Check (-not $u.Has('Outflank')) 'baseline: a native AddFacts-style share adopts an ally''s own rank-1 feat and removes it when it ends (the defect avoided)'
$u = New-Object TacticianModel.Unit
$c1 = New-Object TacticianModel.NativeCapture($u, 'Outflank'); $c2 = New-Object TacticianModel.NativeCapture($u, 'Outflank'); $c1.End()
Check (-not $u.Has('Outflank')) 'baseline: two native shares of one feat collapse; the first to end removes the feat while the second lasts'

# C03A-3 ownership with the production algorithm.
$u = New-Object TacticianModel.Unit
$h = $u.Share('Outflank', 'A')
Check ($u.Has('Outflank') -and $h.Created -ne $null -and $u.Facts.Count -eq 1) 'C03A-3 an untrained ally receives the feat from the share'
$h.End()
Check (-not $u.Has('Outflank') -and $u.Facts.Count -eq 0) 'C03A-3 the untrained ally loses only the temporary fact when the share ends'

$u = New-Object TacticianModel.Unit
$own = $u.NativeAdd('Outflank', 'level-up')
$h = $u.Share('Outflank', 'A')
Check ($h.Created -eq $null -and $u.Facts.Count -eq 1) 'C03A-3 a pre-trained ally: the share creates nothing and adopts nothing'
$h.End()
Check ($u.Facts.Count -eq 1 -and [object]::ReferenceEquals($u.Facts[0], $own)) 'C03A-3 a pre-trained ally keeps the same permanent fact after expiry'

foreach ($order in @('AB', 'BA')) {
    $u = New-Object TacticianModel.Unit
    $a = $u.Share('Outflank', 'A'); $b = $u.Share('Outflank', 'B')
    Check ($u.Facts.Count -eq 1 -and $a.Created -ne $null -and $b.Created -eq $null) "C03A-3 two sources of the same feat ($order): one fact, one carrier"
    $first, $second = if ($order -eq 'AB') { $a, $b } else { $b, $a }
    $first.End()
    Check ($u.Has('Outflank') -and $u.Facts.Count -eq 1 -and $second.Created -ne $null) "C03A-3 two sources ($order): the first withdrawal keeps the feat and leaves the survivor carrying it"
    $second.End()
    Check (-not $u.Has('Outflank') -and $u.Facts.Count -eq 0) "C03A-3 two sources ($order): the last withdrawal removes the temporary fact on time"
}

$u = New-Object TacticianModel.Unit
$a = $u.Share('Outflank', 'A'); $b = $u.Share('PreciseStrike', 'B')
Check ($u.Has('Outflank') -and $u.Has('PreciseStrike') -and $u.Facts.Count -eq 2) 'C03A-3 different feats from two sources coexist'
$a.End()
Check (-not $u.Has('Outflank') -and $u.Has('PreciseStrike')) 'C03A-3 ending one feat''s share leaves the other source''s feat'
$b.End()

# An independent permanent grant during a share (a level-up pick of the same feat): the level-up suspends the share's fact, the
# pick creates its own, and resuming adopts nothing.
$u = New-Object TacticianModel.Unit
$h = $u.Share('Outflank', 'A')
$u.LevelUp = $true; $h.Suspend()
Check (-not $u.Has('Outflank')) 'level-up isolation: the temporary fact is absent while the controller applies and checks the pick'
$pick = $u.NativeAdd('Outflank', 'level-up')
$u.LevelUp = $false; $h.Resume()
Check ($h.Created -eq $null -and $u.Facts.Count -eq 1 -and [object]::ReferenceEquals($u.Facts[0], $pick)) 'C03A-3 an independent permanent grant during a share: resuming adopts nothing'
$h.End()
Check ($u.Facts.Count -eq 1 -and [object]::ReferenceEquals($u.Facts[0], $pick)) 'C03A-3 the independent permanent grant survives the share''s expiry'

# A level-up without a pick of the shared feat: the share resumes its own fact.
$u = New-Object TacticianModel.Unit
$h = $u.Share('Outflank', 'A'); $u.LevelUp = $true; $h.Suspend(); $u.LevelUp = $false; $h.Resume()
Check ($u.Has('Outflank') -and $h.Created -ne $null) 'level-up isolation: an unrelated level-up restores the temporary fact once'
$h.End(); Check (-not $u.Has('Outflank')) 'the restored temporary fact still ends with its share'

# Respec of a pre-trained ally during a share removes its permanent pick; the share keeps the feat until it ends, never longer.
$u = New-Object TacticianModel.Unit
$own = $u.NativeAdd('Outflank', 'level-up')
$h = $u.Share('Outflank', 'A')
$u.NativeRemove($own)
Check ($u.Has('Outflank') -and $h.Created -ne $null) 'C03A-3 respec removing the permanent pick during a share: the share''s own temporary fact replaces it'
$h.End(); Check (-not $u.Has('Outflank')) 'C03A-3 after respec and expiry no permanent grant remains'

# A foreign native grant that adopts the share's fact and ends first: the share recreates its own; ending the share removes it.
$u = New-Object TacticianModel.Unit
$h = $u.Share('Outflank', 'A'); $foreign = New-Object TacticianModel.NativeCapture($u, 'Outflank'); $foreign.End()
Check ($u.Has('Outflank') -and $h.Created -ne $null -and $u.Facts.Count -eq 1) 'a foreign capture that ends first cannot take the feat while the share lasts'
$h.End(); Check (-not $u.Has('Outflank')) 'the share still ends on time after the foreign capture'

# C03A-3 an independent grant arriving during a share (story action, feature or item grant): it adopts the fact and keeps it.
$u = New-Object TacticianModel.Unit
$h = $u.Share('Outflank', 'A')
$story = $u.ForeignAdd('Outflank', 'story')
Check ($h.Created -eq $null -and $u.Facts.Count -eq 1) 'C03A-3 an independent grant during a share takes ownership of the one fact'
$h.End()
Check ($u.Has('Outflank') -and [object]::ReferenceEquals($u.Facts[0], $story)) 'C03A-3 the independent grant during a share survives the share''s end (either order)'
$u = New-Object TacticianModel.Unit
$h = $u.Share('Outflank', 'A')
$story = $u.ForeignAdd('Outflank', 'item'); $u.NativeRemove($story)
Check ($u.Has('Outflank') -and $h.Created -ne $null) 'C03A-3 an independent grant during a share that ends first: the share recreates its own fact'
$h.End(); Check (-not $u.Has('Outflank')) 'C03A-3 and the share still ends on time'

# A share that starts while a level-up is in progress waits and creates its fact when the level-up ends.
$u = New-Object TacticianModel.Unit
$u.LevelUp = $true
$h = $u.Share('Outflank', 'A')
Check (-not $u.Has('Outflank') -and $h.Suspended) 'level-up isolation: a share applied during a level-up creates nothing until it ends'
$u.LevelUp = $false; $h.Resume()
Check ($u.Has('Outflank') -and $h.Created -ne $null) 'level-up isolation: the waiting share creates its fact once the level-up ends'
$h.End()

# Preview copy: stripped, never resumed.
$u = New-Object TacticianModel.Unit
$h = $u.Share('Outflank', 'A'); $h.Strip()
Check (-not $u.Has('Outflank') -and $h.Suspended) 'level-up preview: the temporary fact is removed from the preview copy'

# Negative mutations of the algorithm's decisions.
$O = [KingmakerMountedCombat.Domain.CavalierTacticianOwnership]
Check ([string]$O::OnRelease($false, $true, $false) -ceq 'Nothing') 'mutation guard: a holder that never created the fact removes nothing'
Check ([string]$O::OnRelease($true, $true, $true) -ceq 'Transfer' -and [string]$O::OnRelease($true, $true, $false) -ceq 'Remove') 'mutation guard: a carrier transfers to a survivor, else removes'
Check (-not $O::CreateOnAcquire($true)) 'mutation guard: an acquiring holder never creates a second fact beside an existing one'
Check (-not $O::RecreateWhenMissing($true, $false, $true)) 'mutation guard: nothing is recreated while a level-up is in progress'

# Registration and variant visibility in the compiled product (genuine Kingmaker types, no engine).
$layout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
$dll = Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw ('Built product missing: ' + $dll) }
$script:resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
    $short = ($eventArgs.Name -split ',')[0]
    if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1
    if ($loaded) { return $loaded }
    $script:resolving[$short] = $true
    try {
        foreach ($dir in @($managed, (Join-Path $managed 'UnityModManager'))) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }
        return $null
    } finally { $script:resolving.Remove($short) } })
[Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll')) | Out-Null
$kmc = [Reflection.Assembly]::LoadFile($dll)
Add-Type -Path (Join-Path $PSScriptRoot 'cavalier\CavalierProbe.cs') -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), (Join-Path $managed 'UnityModManager/0Harmony12.dll'), (Join-Path $managed 'UnityModManager/0Harmony.dll'), 'System.Runtime.Serialization', 'System.Core')
$probeExit = [CavalierChassisProbe]::RunTactician($kmc)
Check ($probeExit -eq 0) 'the compiled product''s Tactician registration and visibility probe passed'

Write-Output ("  Cavalier Tactician: PASS=$($script:pass) FAIL=$($script:fail); offline rules, ownership model and compiled registration, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
