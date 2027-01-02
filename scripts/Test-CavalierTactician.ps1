[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 03A focused gate (charter C03A-1 to C03A-3). Offline only; not native evidence.
#  1. The exact production rules and share-holder algorithm (src/KingmakerMountedCombat/Domain/CavalierTacticianRules.cs), compiled
#     from source and driven against a model of the native Kingmaker 2.1.7b feature collection: AddFact of a feat the unit already
#     holds returns that same fact without a rank (teamwork feats have one rank), and RemoveFact of a rank-1 fact removes it. The
#     model first reproduces the native AddFacts capture (an ally's own feat is removed when a share ends), which
#     is why the production algorithm never adopts a fact it did not create.
#  2. The compiled product's registration and variant visibility (scripts/cavalier/CavalierProbe.cs RunTactician) on genuine
#     Kingmaker blueprint and unit types created without the engine, and the share's persistence (CavalierProbe.cs PersistenceChecks):
#     the production share component saved and loaded with the game's save settings and the native PreSave, PostLoad and TurnOn order.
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
    // One feature object per held feat, as FeatureCollection keeps it; Logic is the unit's UnitLogicCollection (native AddTemporaryFeat).
    public sealed class FactObject { static int ids; public readonly int Id = ++ids; public string Feat; public string Source; public string Collection = "features"; public FactObject(string feat, string source) { Feat = feat; Source = source; } }
    public interface IIndependentSource { string Feat { get; } bool Entitled(Unit recipient); void Regrant(Unit recipient); }
    public sealed class Unit
    {
        public readonly string Name;
        public Unit() : this("unit") { }
        public Unit(string name) { Name = name; }
        public readonly List<FactObject> Facts = new List<FactObject>();
        public readonly List<Holder> Holders = new List<Holder>();
        public readonly List<Grant> Grants = new List<Grant>();
        public readonly List<IIndependentSource> Sources = new List<IIndependentSource>();
        // This unit's native companion, if any (UnitDescriptor.Pet).
        public Unit Pet;
        public Unit Master;
        public int Removals;
        public bool LevelUp;
        // Alive, not being destroyed or disposed, in the game state (the production Present).
        public bool Present = true;
        // Native FeatureCollection.AddFact: an existing feature of a rank-1 blueprint is returned unchanged.
        public FactObject NativeAdd(string feat, string source) { var held = Facts.FirstOrDefault(f => f.Feat == feat && f.Collection == "features"); if (held != null) return held; var made = new FactObject(feat, source); Facts.Add(made); return made; }
        // Native UnitLogicCollection.AddFact (FactCollection.AddFact, no override): always a new fact.
        public FactObject NativeAddLogic(string feat, string source) { var made = new FactObject(feat, source); made.Collection = "logic"; Facts.Add(made); return made; }
        // Native FeatureCollection.RemoveFact(Fact): a rank-1 feature is removed.
        public void NativeRemove(FactObject fact) { if (!Facts.Remove(fact)) return; Removals++; foreach (var h in Holders.ToArray()) h.OnLost(fact); }
        // Native FeatureCollection.RemoveFact(blueprint): every fact of that feat in the feature collection.
        public void RemoveByBlueprint(string feat) { foreach (var fact in Facts.Where(f => f.Feat == feat && f.Collection == "features").ToArray()) NativeRemove(fact); }
        // Native UnitHelper.HasFact: the feature collection or Logic.
        public bool Has(string feat) { return Facts.Any(f => f.Feat == feat); }
        public bool HasInFeatures(string feat) { return Facts.Any(f => f.Feat == feat && f.Collection == "features"); }
        public int Count(string feat) { return Facts.Count(f => f.Feat == feat); }
        // The production rule over this unit's facts and share holders. Only a level-up marks its feature (Feature.Source).
        public bool HeldLastingly(string feat) { return CavalierTacticianOwnership.HeldLastingly<FactObject>(Facts.Where(f => f.Feat == feat), Holders.Where(h => h.Feat == feat).Cast<ITacticianHolder<FactObject>>(), f => f.Source == "level-up"); }
        // A grant from another source: the native add, then the production AddFact postfix tells each holder of this unit.
        public FactObject ForeignAdd(string feat, string source) { var fact = NativeAdd(feat, source); if (source == "level-up") fact.Source = source; foreach (var h in Holders.ToArray()) CavalierTacticianHolders.Adopted(h, fact); return fact; }
        public Holder Share(string feat, string source) { var h = new Holder(this, feat, source); Holders.Add(h); h.Activate(); return h; }
        // A level-up copy as native UnitSerialization.Serialize writes it for LevelUpController.RequestPreview and
        // LevelUpPlanUnitHolder.RequestPlan: every fact copied, no share (UnitStripConverter writes the buff collection as {}).
        public Unit CopyForLevelUp() { var copy = new Unit(Name + "-copy"); foreach (var f in Facts) { var c = new FactObject(f.Feat, f.Source); c.Collection = f.Collection; copy.Facts.Add(c); } return copy; }
        // The production strip of a copy (CavalierTacticianHolders.StripCopy) driven by this real unit's holders.
        public int StripCopy(Unit copy) { return CavalierTacticianHolders.StripCopy<FactObject>(Holders.Cast<ITacticianHolder<FactObject>>().ToArray(), carried => copy.Facts.FirstOrDefault(f => f.Feat == carried.Feat && f.Collection == "features"), f => copy.NativeRemove(f)); }
        // Native BlueprintFeatureSelection.CanSelect refuses a feat whose rank is at its Ranks (1 for teamwork); native
        // PrerequisiteFeature.Check is Progression.Features.HasFact.
        public bool CanPickPermanently(string feat) { return !HasInFeatures(feat); }
        public bool MeetsPrerequisiteFeat(string feat) { return HasInFeatures(feat); }
        // Every fact (with identity) and every share (caster, feat, deadline, carried fact): equal strings mean an identical state.
        public string State()
        {
            return Name + "{" + string.Join(",", Facts.Select(f => f.Feat + "#" + f.Id + "@" + f.Collection)) + "|" +
                string.Join(",", Grants.Select(g => "G" + g.Id + ":" + g.Caster + ":" + g.Feat + ":" + g.EndTime + ":" + (g.Holder.Created == null ? "-" : "#" + g.Holder.Created.Id))) + "}";
        }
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
        // The production loop (CavalierTacticianReconciliation.Reconcile) over a model port, as CavalierTacticianService.Reconcile runs it.
        public int Reconciled;
        public void Reconcile() { Reconciled += CavalierTacticianReconciliation.Reconcile<IIndependentSource>(new ReconcilePort(unit, Feat)); }
    }
    public sealed class ReconcilePort : ITacticianReconcilePort<IIndependentSource>
    {
        readonly Unit unit; readonly string feat; public readonly List<string> Faults = new List<string>();
        public ReconcilePort(Unit unit, string feat) { this.unit = unit; this.feat = feat; }
        public bool RecipientPresent() { return unit.Present; }
        public IList<IIndependentSource> Entitled() { return unit.Sources.Where(s => s.Feat == feat && s.Entitled(unit)).ToList(); }
        public bool HasFeat() { return unit.Has(feat); }
        public void Grant(IIndependentSource source) { source.Regrant(unit); }
        public void Fault(IIndependentSource source, System.Exception error) { Faults.Add(error.Message); }
    }
    // Native AddTemporaryFeat (Kingmaker.UnitLogic.FactLogic, a buff on the unit): OnFactActivate adds through Owner.Logic.AddFact only
    // if Owner.GetFact(Feat) is null and records it in m_AppliedFeat; OnFactDeactivate removes m_AppliedFeat.
    public sealed class TemporaryFeat : IIndependentSource
    {
        readonly Unit unit; readonly string feat; public FactObject Applied; public bool Active;
        public string Feat { get { return feat; } }
        public TemporaryFeat(Unit unit, string feat) { this.unit = unit; this.feat = feat; unit.Sources.Add(this); }
        public void Activate() { Active = true; if (!unit.Has(feat)) Applied = unit.NativeAddLogic(feat, "temporary"); }
        public void Deactivate() { Active = false; if (Applied != null) unit.NativeRemove(Applied); Applied = null; unit.Sources.Remove(this); }
        public bool Entitled(Unit recipient) { return CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.TemporaryFeat, Active, false, Active, true, recipient == unit, true, Applied != null && unit.Facts.Contains(Applied)); }
        public void Regrant(Unit recipient) { Applied = unit.NativeAddLogic(feat, "temporary"); }
    }
    // Native ShareFeaturesWithCompanion (Kingmaker.Designers.Mechanics.Facts, a master's fact): OnTurnOn adds each listed feature the
    // master holds (UnitHelper.HasFact) and the pet's feature collection lacks; OnTurnOff removes it from the pet by blueprint.
    public sealed class SharedWithCompanion : IIndependentSource
    {
        readonly Unit master, pet; readonly string feat; public bool TurnedOn;
        public string Feat { get { return feat; } }
        public SharedWithCompanion(Unit master, Unit pet, string feat) { this.master = master; this.pet = pet; this.feat = feat; pet.Sources.Add(this); }
        // The native body, between the production prefix and postfix: a feat the master has only from a share is withheld.
        public void TurnOn()
        {
            TurnedOn = true;
            var real = pet.Master ?? master;
            var withheld = CavalierTacticianOwnership.WithholdFromCompanion<FactObject>(master.Has(feat), pet.HasInFeatures(feat), real.Facts.Where(f => f.Feat == feat), real.Holders.Where(h => h.Feat == feat).Cast<ITacticianHolder<FactObject>>().ToArray());
            if (!pet.HasInFeatures(feat) && master.Has(feat)) { var added = pet.ForeignAdd(feat, "companion"); if (withheld) pet.NativeRemove(added); }
        }
        public void TurnOff() { TurnedOn = false; pet.RemoveByBlueprint(feat); }
        public bool Entitled(Unit recipient) { return CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.FeaturesSharedWithCompanion, TurnedOn, false, TurnedOn, true, recipient == pet, master.HeldLastingly(feat), false); }
        public void Regrant(Unit recipient) { pet.ForeignAdd(feat, "companion"); }
    }
    // One share buff (Stacking.Stack): its caster, feat, native deadline and holder component.
    public sealed class Grant
    {
        static int ids; public readonly int Id = ++ids;
        public Unit Recipient; public string Caster, Feat; public int EndTime; public Holder Holder; public bool Active;
    }
    // A model of the game state the production transaction (CavalierTacticianDelivery.Deliver) runs over, with failure injection that
    // exists only here: per recipient index "null" (a clean native refusal: nothing inserted), "null-insert" (null although a buff was
    // inserted: a stray), "throw" (before anything is applied), "insert-throw" (the buff is inserted and activated, then the call
    // throws: a stray), "inert" (a buff that is not live), "prior" (native returns an existing share).
    public sealed class World
    {
        public readonly List<Unit> Units = new List<Unit>();
        public int Now;
        public Unit Add(string name) { var u = new Unit(name); Units.Add(u); return u; }
        public string State() { return string.Join(" ", Units.Select(u => u.State())); }
        public Grant Apply(Unit recipient, string caster, string feat, int rounds)
        {
            var grant = new Grant { Recipient = recipient, Caster = caster, Feat = feat, EndTime = Now + rounds, Active = true };
            recipient.Grants.Add(grant);
            grant.Holder = recipient.Share(feat, caster);
            return grant;
        }
        public void Expire(Grant grant) { if (!grant.Recipient.Grants.Remove(grant)) return; grant.Active = false; grant.Holder.End(); }
        public TacticianDeliveryResult Cast(string caster, string feat, int rounds, Unit[] recipients, Dictionary<int, string> inject)
        {
            return CavalierTacticianDelivery.Deliver<Unit, Grant>(recipients, new Port(this, caster, feat, rounds, inject ?? new Dictionary<int, string>()));
        }
        public TacticianDeliveryResult CastWith(string caster, string feat, int rounds, Unit[] recipients, int index, string mode)
        {
            var inject = new Dictionary<int, string>(); inject[index] = mode; return Cast(caster, feat, rounds, recipients, inject);
        }
        sealed class Port : ITacticianDeliveryPort<Unit, Grant>
        {
            readonly World world; readonly string caster, feat; readonly int rounds; readonly Dictionary<int, string> inject; int calls;
            public Port(World world, string caster, string feat, int rounds, Dictionary<int, string> inject) { this.world = world; this.caster = caster; this.feat = feat; this.rounds = rounds; this.inject = inject; }
            public IList<Grant> Existing() { return world.Units.SelectMany(u => u.Grants).Where(g => g.Caster == caster).ToList(); }
            public Grant Grant(Unit recipient)
            {
                string mode; var index = calls++;
                if (!inject.TryGetValue(index, out mode)) return world.Apply(recipient, caster, feat, rounds);
                if (mode == "null") return null;
                if (mode == "null-insert") { world.Apply(recipient, caster, feat, rounds); return null; }
                if (mode == "throw") throw new System.InvalidOperationException("injected before application");
                if (mode == "insert-throw") { world.Apply(recipient, caster, feat, rounds); throw new System.InvalidOperationException("injected after insertion"); }
                if (mode == "inert") { var g = new Grant { Recipient = recipient, Caster = caster, Feat = feat, EndTime = world.Now + rounds, Active = false }; g.Holder = new Holder(recipient, feat, caster); recipient.Grants.Add(g); return g; }
                if (mode == "prior") return Existing().First();
                throw new System.ArgumentException(mode);
            }
            public bool Valid(Unit recipient, Grant grant) { return grant.Active && recipient.Grants.Contains(grant) && grant.Holder.Feat == feat && (grant.Holder.Suspended || recipient.Has(feat)); }
            public void Retire(Grant grant) { world.Expire(grant); }
        }
    }
    // Native AddFacts: it records whatever AddFact returned and removes it on deactivation.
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
# Retraining a unit that holds only the temporary copy: the product suspends the carrier around Player.RespecCompanion, so the loose
# features the native respec copies to the rebuilt unit never include it, whatever the native copy rule admits.
$u = New-Object TacticianModel.Unit; $null = $u.NativeAdd('ShieldWall', 'level-up'); $h = $u.Share('Outflank', 'A')
$unprotected = $u.CopyForLevelUp(); $h.Suspend(); $rebuilt = $u.CopyForLevelUp(); $h.Resume()
Check ($unprotected.Has('Outflank') -and -not $rebuilt.Has('Outflank') -and $rebuilt.Has('ShieldWall')) 'C03A-3 respec of a temporary-only holder: the rebuilt unit receives its own loose feat and never the temporary one'
Check ($u.Count('Outflank') -eq 1 -and $h.Created -ne $null) 'C03A-3 respec of a temporary-only holder: the original keeps exactly its share''s fact'
$h.End(); Check (-not $u.Has('Outflank') -and $u.Has('ShieldWall')) 'C03A-3 respec of a temporary-only holder: the share''s end removes only the temporary fact'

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

# Level-up copies in the native shape: the copy holds the carried fact but no share. Stripping the copy's own holders (above) finds
# none; the real unit's carriers decide (CavalierTacticianHolders.StripCopy).
$u = New-Object TacticianModel.Unit
$own = $u.NativeAdd('ShieldWall', 'level-up')
$h = $u.Share('Outflank', 'A')
$copy = $u.CopyForLevelUp()
Check ($copy.Holders.Count -eq 0 -and $copy.Has('Outflank') -and -not $copy.CanPickPermanently('Outflank') -and $copy.MeetsPrerequisiteFeat('Outflank')) 'level-up copy (native shape): no share, the temporary feat present; before the strip it blocks a permanent pick and meets a prerequisite'
$removed = $u.StripCopy($copy)
Check ($removed -eq 1 -and $copy.CanPickPermanently('Outflank') -and -not $copy.MeetsPrerequisiteFeat('Outflank')) 'level-up copy: after the strip a permanent pick of the shared feat is allowed and a prerequisite only it met is not met'
Check ($copy.Has('ShieldWall') -and $u.Has('Outflank') -and $h.Created -ne $null) 'level-up copy: an independently owned feat stays in the copy; the real unit keeps its share''s fact'
$u = New-Object TacticianModel.Unit
$own = $u.NativeAdd('Outflank', 'level-up')
$h = $u.Share('Outflank', 'A'); $h2 = $u.Share('PreciseStrike', 'A')
$copy = $u.CopyForLevelUp()
$removed = $u.StripCopy($copy)
Check ($removed -eq 1 -and $h.Created -eq $null -and $copy.Has('Outflank') -and -not $copy.Has('PreciseStrike')) 'level-up copy: a feat the recipient owns independently stays (its share carries nothing); only the carried feat leaves'

# R3: one paid cast replaces the caster's previous share as a transaction (CavalierTacticianDelivery, the production algorithm) over
# the model above. R1 is untrained, R2 holds its own permanent Outflank, R3 is untrained.
$newWorld = {
    $w = New-Object TacticianModel.World
    $r1 = $w.Add('R1'); $r2 = $w.Add('R2'); $r3 = $w.Add('R3')
    $script:own2 = $r2.NativeAdd('Outflank', 'level-up')
    $script:r1 = $r1; $script:r2 = $r2; $script:r3 = $r3
    $w
}
$all = { [TacticianModel.Unit[]]@($script:r1, $script:r2, $script:r3) }
$outcome = { param($result) [string]$result.Outcome }

# Same-feat recast: the carried fact is continuous (never removed and re-added, never duplicated) and passes to the new share.
$w = & $newWorld
$first = $w.Cast('A', 'Outflank', 3, (& $all), $null)
$carried = $r1.Facts[0]
$w.Now = 2
$removalsBefore = $r1.Removals
$again = $w.Cast('A', 'Outflank', 3, (& $all), $null)
Check ((& $outcome $first) -ceq 'Delivered' -and (& $outcome $again) -ceq 'Delivered' -and $again.Prior -eq 3 -and $again.Staged -eq 3 -and $again.Retired -eq 3 -and $again.Unwound -eq 0) ('R3 same-feat recast: delivered, three prior shares replaced (' + $again.Describe() + ')')
Check ($r1.Removals -eq $removalsBefore -and $r1.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($r1.Facts[0], $carried) -and $r1.Grants.Count -eq 1 -and [object]::ReferenceEquals($r1.Grants[0].Holder.Created, $carried)) 'R3 same-feat recast: the untrained recipient keeps the same fact without a gap; the new share carries it'
Check ($r1.Grants[0].EndTime -eq 5 -and $r2.Grants[0].EndTime -eq 5 -and $r3.Grants[0].EndTime -eq 5) 'R3 same-feat recast: every new share has the new deadline (now + rounds)'
Check ($r2.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($r2.Facts[0], $own2) -and $r2.Grants[0].Holder.Created -eq $null) 'R3 same-feat recast: the pre-trained recipient keeps its own fact, never carried'
$w.Expire($r1.Grants[0]); $w.Expire($r2.Grants[0])
Check (-not $r1.Has('Outflank') -and $r2.Facts.Count -eq 1 -and [object]::ReferenceEquals($r2.Facts[0], $own2)) 'R3 same-feat recast: at expiry only the temporary fact ends; the permanent pick survives'

# Different-feat recast: the new feat is created, the prior feat ends with the prior share only.
$w = & $newWorld
$null = $w.Cast('A', 'Outflank', 3, (& $all), $null)
$w.Now = 1
$diff = $w.Cast('A', 'PreciseStrike', 7, (& $all), $null)
Check ((& $outcome $diff) -ceq 'Delivered' -and $diff.Retired -eq 3 -and -not $r1.Has('Outflank') -and $r1.Has('PreciseStrike') -and $r1.Grants.Count -eq 1 -and $r1.Grants[0].Feat -ceq 'PreciseStrike' -and $r1.Grants[0].EndTime -eq 8) 'R3 different-feat recast: the new feat arrives with its deadline and the previous share''s feat ends'
Check ($r2.Has('Outflank') -and [object]::ReferenceEquals(($r2.Facts | Where-Object { $_.Feat -ceq 'Outflank' }), $own2) -and $r2.Has('PreciseStrike')) 'R3 different-feat recast: the pre-trained recipient keeps its own Outflank'

# Failures leave exactly the prior state: same fact objects, same carriers, same deadlines; the new shares are removed.
$failures = @(
    @(0, 'null-insert', 'PreciseStrike', 'a first-recipient null that left a share inserted'),
    @(2, 'null-insert', 'Outflank', 'a later null that left a share inserted after two earlier grants (same feat)'),
    @(1, 'throw', 'PreciseStrike', 'an exception after partial delivery'),
    @(1, 'insert-throw', 'Outflank', 'an exception after the native application inserted its buff (same feat)'),
    @(2, 'insert-throw', 'PreciseStrike', 'an exception after the native application inserted its buff (different feat)'),
    @(1, 'inert', 'PreciseStrike', 'a grant that is not live on its recipient'),
    @(0, 'prior', 'Outflank', 'the native returning an existing share')
)
foreach ($case in $failures) {
    $w = & $newWorld
    $null = $w.Cast('A', 'Outflank', 3, (& $all), $null)
    $w.Now = 1
    $before = $w.State()
    $facts = @($w.Units | ForEach-Object { $_.Facts } | ForEach-Object { $_ })
    $failed = $w.CastWith('A', $case[2], 7, (& $all), $case[0], $case[1])
    $after = $w.State()
    $expectUnwound = @{ 'null-insert' = $case[0] + 1; 'throw' = $case[0]; 'insert-throw' = $case[0] + 1; 'inert' = $case[0] + 1; 'prior' = 0 }[$case[1]]
    Check ((& $outcome $failed) -ceq 'Failed' -and $failed.FailedAt -eq $case[0] -and $failed.Retired -eq 0 -and $failed.Unwound -eq $expectUnwound -and $failed.Faults.Count -eq 0) ('R3 ' + $case[3] + ': the cast fails at recipient ' + $case[0] + ', retires nothing and unwinds ' + $expectUnwound + ' new share(s) (' + $failed.Describe() + ')')
    $sameObjects = @($w.Units | ForEach-Object { $_.Facts } | ForEach-Object { $_ }).Count -eq $facts.Count -and (@($facts | Where-Object { $f = $_; -not @($w.Units | Where-Object { $_.Facts.Contains($f) }) }).Count -eq 0)
    Check ($after -ceq $before -and $sameObjects) ('R3 ' + $case[3] + ': every prior share, carried fact and deadline is exactly as before (' + $after + ')')
}

# A clean native refusal (null, nothing inserted) skips only that recipient, as native ContextActionApplyBuff does; the others
# still receive the share and the previous share is replaced.
$w = & $newWorld
$null = $w.Cast('A', 'Outflank', 3, (& $all), $null)
$w.Now = 1
$skipFirst = $w.CastWith('A', 'PreciseStrike', 7, (& $all), 0, 'null')
Check ((& $outcome $skipFirst) -ceq 'Delivered' -and $skipFirst.NativeRefused.Count -eq 1 -and $skipFirst.NativeRefused[0] -eq 0 -and $skipFirst.Staged -eq 2 -and $skipFirst.Retired -eq 3 -and $skipFirst.Unwound -eq 0) ('R3 first-recipient native refusal: that recipient is skipped and the cast is delivered to the others (' + $skipFirst.Describe() + ')')
Check ($r1.Grants.Count -eq 0 -and $r1.Facts.Count -eq 0 -and $r2.Grants.Count -eq 1 -and $r2.Grants[0].Feat -ceq 'PreciseStrike' -and $r2.Grants[0].EndTime -eq 8 -and $r3.Grants.Count -eq 1 -and $r3.Has('PreciseStrike') -and -not $r3.Has('Outflank')) 'R3 first-recipient native refusal: the refused recipient keeps no share of this caster; the others hold the new feat with the new deadline'
$w = & $newWorld
$null = $w.Cast('A', 'Outflank', 3, (& $all), $null)
$carried3 = $r3.Facts[0]
$skipLater = $w.CastWith('A', 'Outflank', 3, (& $all), 1, 'null')
Check ((& $outcome $skipLater) -ceq 'Delivered' -and $skipLater.NativeRefused.Count -eq 1 -and $skipLater.NativeRefused[0] -eq 1 -and $skipLater.Staged -eq 2) ('R3 a later native refusal after an earlier grant: only that recipient is skipped (' + $skipLater.Describe() + ')')
Check ($r1.Count('Outflank') -eq 1 -and $r2.Grants.Count -eq 0 -and [object]::ReferenceEquals($r2.Facts[0], $own2) -and [object]::ReferenceEquals($r3.Facts[0], $carried3)) 'R3 a later native refusal: the refused recipient keeps its own pick; the others keep the same fact without a gap'
$w = & $newWorld
$null = $w.Cast('A', 'Outflank', 3, (& $all), $null)
$inject = New-Object 'System.Collections.Generic.Dictionary[int,string]'; 0..2 | ForEach-Object { $inject[$_] = 'null' }
$allRefused = $w.Cast('A', 'PreciseStrike', 3, (& $all), $inject)
Check ((& $outcome $allRefused) -ceq 'NoRecipients' -and $allRefused.NativeRefused.Count -eq 3 -and $allRefused.Staged -eq 0 -and $allRefused.Retired -eq 3 -and $allRefused.Failure -eq $null -and -not $r1.Has('Outflank') -and -not $r3.Has('Outflank') -and $r2.Facts.Count -eq 1) ('R3 every recipient refused natively: NoRecipients, and the previous share is replaced as for no eligible recipient (' + $allRefused.Describe() + ')')

# A second caster sharing the same feat is never touched by the first caster's recasts, successful or failed.
$w = & $newWorld
$b = $w.Cast('B', 'Outflank', 11, [TacticianModel.Unit[]]@($r1), $null)
$bGrant = $r1.Grants[0]; $bFact = $bGrant.Holder.Created
$null = $w.Cast('A', 'Outflank', 3, [TacticianModel.Unit[]]@($r1, $r3), $null)
Check ($r1.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($bGrant.Holder.Created, $bFact) -and $r1.Grants.Count -eq 2) 'R3 second caster: B''s share carries the one fact; A''s share of the same feat creates nothing'
$w.Now = 1
$null = $w.Cast('A', 'Outflank', 3, [TacticianModel.Unit[]]@($r1, $r3), $null)
Check ($r1.Count('Outflank') -eq 1 -and $r1.Grants.Contains($bGrant) -and $bGrant.EndTime -eq 11 -and [object]::ReferenceEquals($bGrant.Holder.Created, $bFact) -and $r1.Grants.Count -eq 2) 'R3 second caster: A''s same-feat recast leaves B''s share, its deadline and its carried fact'
$before = $w.State()
$failed = $w.CastWith('A', 'PreciseStrike', 3, [TacticianModel.Unit[]]@($r1, $r3), 1, 'insert-throw')
Check ((& $outcome $failed) -ceq 'Failed' -and $w.State() -ceq $before) 'R3 second caster: A''s failed recast restores A''s own shares and leaves B''s untouched'
$null = $w.Cast('A', 'PreciseStrike', 3, [TacticianModel.Unit[]]@($r1, $r3), $null)
Check ($r1.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($r1.Facts[0], $bFact) -and $r1.Has('PreciseStrike') -and $bGrant.EndTime -eq 11 -and -not $r3.Has('Outflank') -and $r3.Has('PreciseStrike')) 'R3 second caster: A''s different-feat recast ends only A''s Outflank; B''s Outflank continues'
$w.Expire($bGrant)
Check (-not $r1.Has('Outflank') -and $r1.Has('PreciseStrike')) 'R3 second caster: B''s expiry ends its Outflank on time; A''s PreciseStrike stays'
# The other order: A carries, B shares the same feat, A recasts a different feat: the fact passes to B without a gap.
$w = & $newWorld
$null = $w.Cast('A', 'Outflank', 3, [TacticianModel.Unit[]]@($r1), $null)
$aFact = $r1.Facts[0]
$null = $w.Cast('B', 'Outflank', 11, [TacticianModel.Unit[]]@($r1), $null)
$bGrant = @($r1.Grants | Where-Object { $_.Caster -ceq 'B' })[0]
$removalsBefore = $r1.Removals
$null = $w.Cast('A', 'PreciseStrike', 3, [TacticianModel.Unit[]]@($r1), $null)
Check ($r1.Removals -eq $removalsBefore -and $r1.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($bGrant.Holder.Created, $aFact) -and $bGrant.EndTime -eq 11) 'R3 second caster: when A''s carrying share is replaced, B''s live share takes the same fact without a gap'

# A valid cast with no eligible recipient is not a failure: it still replaces the caster's previous share.
$w = & $newWorld
$null = $w.Cast('A', 'Outflank', 3, (& $all), $null)
$none = $w.Cast('A', 'PreciseStrike', 3, [TacticianModel.Unit[]]@(), $null)
Check ((& $outcome $none) -ceq 'NoRecipients' -and $none.Retired -eq 3 -and $none.Staged -eq 0 -and -not $r1.Has('Outflank') -and $r2.Has('Outflank') -and @($w.Units | ForEach-Object { $_.Grants } | ForEach-Object { $_ }).Count -eq 0) 'R3 a valid cast with no eligible recipient: outcome NoRecipients (not Failed); the previous share is replaced'
$fresh = (New-Object TacticianModel.World).Cast('A', 'Outflank', 3, [TacticianModel.Unit[]]@(), $null)
Check ((& $outcome $fresh) -ceq 'NoRecipients' -and $fresh.Prior -eq 0 -and $fresh.Retired -eq 0) 'R3 a first cast with no eligible recipient: NoRecipients with nothing to replace'

# R3 independent add-if-absent grants with native sources (see the model's TemporaryFeat and SharedWithCompanion), both grant orders
# and both withdrawal orders. The gap the R3 limit recorded: without reconciliation the last case would leave the source empty.
foreach ($withdraw in @('share-first', 'source-first')) {
    # Share first, then the native AddTemporaryFeat (skips: the share's fact is present).
    $w = New-Object TacticianModel.World; $u = $w.Add('R')
    $g = $w.Apply($u, 'A', 'Outflank', 3)
    $temp = New-Object TacticianModel.TemporaryFeat($u, 'Outflank'); $temp.Activate()
    Check ($temp.Applied -eq $null -and $u.Count('Outflank') -eq 1) "R3 AddTemporaryFeat after a share ($withdraw): the native source skips its grant while the share's fact exists"
    if ($withdraw -eq 'share-first') {
        $w.Expire($g)
        Check ($u.Count('Outflank') -eq 1 -and $temp.Applied -ne $null -and $u.Facts.Contains($temp.Applied) -and $temp.Applied.Collection -ceq 'logic' -and $g.Holder.Reconciled -eq 1) 'R3 AddTemporaryFeat after a share, share ends first: the source''s own grant is made in Logic and recorded as its m_AppliedFeat'
        $temp.Deactivate()
        Check (-not $u.Has('Outflank')) 'R3 AddTemporaryFeat after a share, then the source ends: its recorded grant is removed natively; nothing remains'
    } else {
        $temp.Deactivate()
        Check ($u.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($u.Facts[0], $g.Holder.Created)) 'R3 AddTemporaryFeat after a share, source ends first: the share keeps its own fact'
        $w.Expire($g)
        Check (-not $u.Has('Outflank') -and $g.Holder.Reconciled -eq 0) 'R3 AddTemporaryFeat after a share, source ended first: nothing is reconciled for a source that is gone'
    }
    # The native AddTemporaryFeat first (its fact in Logic), then the share.
    $w = New-Object TacticianModel.World; $u = $w.Add('R')
    $temp = New-Object TacticianModel.TemporaryFeat($u, 'Outflank'); $temp.Activate()
    $g = $w.Apply($u, 'A', 'Outflank', 3)
    Check ($g.Holder.Created -eq $null -and $u.Count('Outflank') -eq 1) "R3 AddTemporaryFeat before a share ($withdraw): the share sees the Logic fact and creates no duplicate"
    if ($withdraw -eq 'share-first') {
        $w.Expire($g)
        Check ($u.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($u.Facts[0], $temp.Applied)) 'R3 AddTemporaryFeat before a share, share ends first: the source''s fact is untouched'
        $temp.Deactivate(); Check (-not $u.Has('Outflank')) 'R3 AddTemporaryFeat before a share: the source removes its own fact at its end'
    } else {
        $temp.Deactivate()
        Check ($u.Count('Outflank') -eq 1 -and $g.Holder.Created -ne $null) 'R3 AddTemporaryFeat before a share, source ends first: the share recreates its own fact'
        $w.Expire($g); Check (-not $u.Has('Outflank')) 'R3 AddTemporaryFeat before a share, source ended first: the share''s fact ends on time'
    }
    # Native ShareFeaturesWithCompanion: the master holds Outflank, the pet is the share's recipient.
    $w = New-Object TacticianModel.World; $m = $w.Add('M'); $p = $w.Add('P')
    $null = $m.NativeAdd('Outflank', 'level-up')
    $g = $w.Apply($p, 'A', 'Outflank', 3)
    $companion = New-Object TacticianModel.SharedWithCompanion($m, $p, 'Outflank'); $companion.TurnOn()
    Check ($p.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($p.Facts[0], $g.Holder.Created)) "R3 ShareFeaturesWithCompanion after a share ($withdraw): the native source adds nothing to the pet"
    if ($withdraw -eq 'share-first') {
        $w.Expire($g)
        Check ($p.Count('Outflank') -eq 1 -and $p.Facts[0].Source -ceq 'companion' -and $g.Holder.Reconciled -eq 1) 'R3 ShareFeaturesWithCompanion after a share, share ends first: the source''s grant is made as its OnTurnOn makes it'
        $companion.TurnOff(); Check (-not $p.Has('Outflank')) 'R3 ShareFeaturesWithCompanion: its OnTurnOff then removes the reconciled grant natively'
    } else {
        $companion.TurnOff()
        Check ($p.Count('Outflank') -eq 1 -and $g.Holder.Created -ne $null -and $p.Facts[0].Source -clike 'share:*') 'R3 ShareFeaturesWithCompanion after a share, source off first: its by-blueprint removal takes the share''s fact and the share recreates it'
        $w.Expire($g); Check (-not $p.Has('Outflank') -and $g.Holder.Reconciled -eq 0) 'R3 ShareFeaturesWithCompanion after a share, source off first: nothing reconciled at the share''s end'
    }
    $w = New-Object TacticianModel.World; $m = $w.Add('M'); $p = $w.Add('P')
    $null = $m.NativeAdd('Outflank', 'level-up')
    $companion = New-Object TacticianModel.SharedWithCompanion($m, $p, 'Outflank'); $companion.TurnOn()
    $g = $w.Apply($p, 'A', 'Outflank', 3)
    Check ($g.Holder.Created -eq $null -and $p.Count('Outflank') -eq 1) "R3 ShareFeaturesWithCompanion before a share ($withdraw): the share creates nothing"
    if ($withdraw -eq 'share-first') {
        $w.Expire($g); Check ($p.Count('Outflank') -eq 1 -and $p.Facts[0].Source -ceq 'companion') 'R3 ShareFeaturesWithCompanion before a share, share ends first: the source''s fact stays'
        $companion.TurnOff(); Check (-not $p.Has('Outflank')) 'R3 ShareFeaturesWithCompanion before a share: the source removes its fact at TurnOff'
    } else {
        $companion.TurnOff(); Check ($p.Count('Outflank') -eq 1 -and $g.Holder.Created -ne $null) 'R3 ShareFeaturesWithCompanion before a share, source off first: the share recreates its own fact'
        $w.Expire($g); Check (-not $p.Has('Outflank')) 'R3 ShareFeaturesWithCompanion before a share, source off first: the share''s fact ends on time'
    }
}
# Reconcile only while the source's own native conditions hold.
$w = New-Object TacticianModel.World; $m = $w.Add('M'); $p = $w.Add('P')
$mOwn = $m.NativeAdd('Outflank', 'level-up')
$g = $w.Apply($p, 'A', 'Outflank', 3)
$companion = New-Object TacticianModel.SharedWithCompanion($m, $p, 'Outflank'); $companion.TurnOn()
$m.NativeRemove($mOwn)
$w.Expire($g)
Check (-not $p.Has('Outflank') -and $g.Holder.Reconciled -eq 0) 'R3 ShareFeaturesWithCompanion whose master no longer holds the feat: nothing is reconciled'
# Two valid add-if-absent sources: the first grants, the second skips, as their native activation would.
$w = New-Object TacticianModel.World; $u = $w.Add('R')
$g = $w.Apply($u, 'A', 'Outflank', 3)
$t1 = New-Object TacticianModel.TemporaryFeat($u, 'Outflank'); $t1.Activate(); $t2 = New-Object TacticianModel.TemporaryFeat($u, 'Outflank'); $t2.Activate()
$w.Expire($g)
Check ($u.Count('Outflank') -eq 1 -and $t1.Applied -ne $null -and $t2.Applied -eq $null) 'R3 two valid add-if-absent sources: exactly one grant, by the first'
# F1 (Pro's second review): a master whose only copy of the feat is a live share's is not an independent holder. The native source is
# Sacred Huntsmaster Tactics (e1f437048db80164792155102375b62c), the one 2.1.7b blueprint with ShareFeaturesWithCompanion; it lists
# exactly the eleven shared feats and stays on throughout.
function New-CompanionPair([switch]$Off) {
    $script:w = New-Object TacticianModel.World; $script:m = $w.Add('M'); $script:p = $w.Add('P'); $m.Pet = $p; $p.Master = $m
    $script:s = New-Object TacticianModel.SharedWithCompanion($m, $p, 'Outflank'); if (-not $Off) { $s.TurnOn() }
}
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 7); $gp = $w.Apply($p, 'A', 'Outflank', 3)
$w.Expire($gp); Check (-not $p.Has('Outflank') -and $m.Has('Outflank')) 'F1 pet share ends first: the temporary-only master entitles the pet to nothing while its own share lasts'
$w.Expire($gm); Check (-not $p.Has('Outflank') -and -not $m.Has('Outflank')) 'F1 pet share ends first: a temporary-only master leaves no permanent pet feat'
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 3); $gp = $w.Apply($p, 'A', 'Outflank', 7)
$w.Expire($gm); Check ($p.Count('Outflank') -eq 1 -and $gp.Holder.Created -ne $null) 'F1 master share ends first: the pet keeps its own share''s fact'
$w.Expire($gp); Check (-not $p.Has('Outflank') -and -not $m.Has('Outflank')) 'F1 master share ends first: nothing permanent remains on either'
foreach ($order in 'pet,master', 'master,pet') {
    New-CompanionPair; $gm = $w.Apply($m, 'A', 'Outflank', 3); $gp = $w.Apply($p, 'A', 'Outflank', 3)
    foreach ($who in $order.Split(',')) { $w.Expire($(if ($who -eq 'pet') { $gp } else { $gm })) }
    Check (-not $p.Has('Outflank') -and -not $m.Has('Outflank')) "F1 both shares end on one tick ($order): nothing permanent remains"
}
New-CompanionPair; $null = $w.Cast('A', 'Outflank', 3, @($m, $p), $null); $null = $w.Cast('A', 'Outflank', 5, @($m), $null)
Check (-not $p.Has('Outflank') -and $m.Count('Outflank') -eq 1) 'F1 a recast that no longer includes the pet leaves it without the feat while the master is shared'
$null = $w.Cast('A', 'ShieldWall', 5, @($m, $p), $null); Check (-not $m.Has('Outflank') -and -not $p.Has('Outflank')) 'F1 a recast of another feat leaves no Outflank on either'
# The same source turned on (a load, an area change, a level-up commit) while the master holds the feat only through a share: the
# native OnTurnOn itself would copy it to the pet.
New-CompanionPair -Off; $gm = $w.Apply($m, 'B', 'Outflank', 7); $s.TurnOn()
Check (-not $p.Has('Outflank')) 'F1 the native source turned on during a master-only share copies nothing temporary to the pet'
$w.Expire($gm); Check (-not $p.Has('Outflank')) 'F1 the native source turned on during a master-only share: nothing remains after it'
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 7); $gp = $w.Apply($p, 'A', 'Outflank', 3); $s.TurnOff(); $s.TurnOn()
Check ($p.Count('Outflank') -eq 1 -and $gp.Holder.Created -ne $null) 'F1 reload during both shares: the pet''s share still carries exactly one fact'
$w.Expire($gp); $s.TurnOff(); $s.TurnOn(); $w.Expire($gm); Check (-not $p.Has('Outflank')) 'F1 reload after the pet share ended and before the master share ends: nothing permanent'
# The native level-up preview turns its copy of the master on before the copy is stripped: the copy holds the shared fact, no share, and
# refers to the real pet.
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 7); $copy = $m.CopyForLevelUp()
$preview = New-Object TacticianModel.SharedWithCompanion($copy, $p, 'Outflank'); $preview.TurnOn()
Check ($copy.Has('Outflank') -and -not $p.Has('Outflank')) 'F1 a level-up preview of a share-only master gives the real pet nothing'
$null = $m.StripCopy($copy); $w.Expire($gm); Check (-not $p.Has('Outflank')) 'F1 a cancelled level-up preview leaves nothing on the real pet after the share'
New-CompanionPair -Off; $null = $m.NativeAdd('Outflank', 'level-up'); $gm = $w.Apply($m, 'B', 'Outflank', 7); $copy = $m.CopyForLevelUp()
$preview = New-Object TacticianModel.SharedWithCompanion($copy, $p, 'Outflank'); $preview.TurnOn()
Check ($p.Count('Outflank') -eq 1) 'F1 control, a preview of a trained master keeps the native behaviour'
# Controls: independent ownership keeps its native effect, and a share never removes it.
New-CompanionPair -Off; $null = $m.NativeAdd('Outflank', 'level-up'); $s.TurnOn(); $gm = $w.Apply($m, 'B', 'Outflank', 7); $gp = $w.Apply($p, 'A', 'Outflank', 3)
$w.Expire($gp); $w.Expire($gm); Check ($p.Count('Outflank') -eq 1 -and $p.Facts[0].Source -ceq 'companion' -and $m.Count('Outflank') -eq 1) 'F1 control, trained master: master and pet keep their independent feats'
New-CompanionPair; $own = $p.NativeAdd('Outflank', 'level-up'); $gm = $w.Apply($m, 'B', 'Outflank', 7); $gp = $w.Apply($p, 'A', 'Outflank', 3)
$w.Expire($gp); $w.Expire($gm); Check ($p.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($p.Facts[0], $own)) 'F1 control, trained pet: its own feat is untouched'
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 9); $gp = $w.Apply($p, 'A', 'Outflank', 3); $gp2 = $w.Apply($p, 'C', 'Outflank', 6)
$w.Expire($gp); Check ($p.Count('Outflank') -eq 1 -and $gp2.Holder.Created -ne $null) 'F1 control, a genuine second share on the pet carries the fact on'
$w.Expire($gp2); $w.Expire($gm); Check (-not $p.Has('Outflank')) 'F1 control, a genuine second share: nothing remains after the last one'
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 7); $gp = $w.Apply($p, 'A', 'Outflank', 3); $null = $m.ForeignAdd('Outflank', 'level-up')
$w.Expire($gp); Check ($p.Count('Outflank') -eq 1 -and $p.Facts[0].Source -ceq 'companion') 'F1 control, a permanent grant adopted the master''s fact: the master is independent and the pet receives the native grant'
$w.Expire($gm); Check ($m.Count('Outflank') -eq 1 -and $p.Count('Outflank') -eq 1) 'F1 control, adopted fact: both independent feats stay after the shares'
# KI09C3: a feat that reaches the pet or its master late, while shares run, by the three ways it can come.
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 7); $gp = $w.Apply($p, 'A', 'Outflank', 3); $gift = $p.ForeignAdd('Outflank', 'another mod')
Check ($gp.Holder.Created -eq $null -and $p.Count('Outflank') -eq 1) 'KI09C3 a feat given to the pet itself during its share takes the one fact over'
$w.Expire($gp); $w.Expire($gm); Check ($p.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($p.Facts[0], $gift) -and -not $m.Has('Outflank')) 'KI09C3 and stays when both shares end; the master keeps nothing'
New-CompanionPair; $gp = $w.Apply($p, 'A', 'Outflank', 3); $null = $m.ForeignAdd('Outflank', 'another mod'); $w.Expire($gp)
Check ($m.Has('Outflank') -and -not $p.Has('Outflank')) 'KI09C3 a feat given to the master without a source of the game: the pet has nothing when its share ends'
$s.TurnOff(); $s.TurnOn(); Check ($p.Count('Outflank') -eq 1) 'KI09C3 and has it from the next time the game turns the companion''s sharing on'
New-CompanionPair; $gp = $w.Apply($p, 'A', 'Outflank', 3); $null = $m.ForeignAdd('Outflank', 'another mod'); $s.TurnOff(); $s.TurnOn(); $w.Expire($gp); $early = $p.Has('Outflank'); $s.TurnOff(); $s.TurnOn()
Check (-not $early -and $p.Count('Outflank') -eq 1) 'KI09C3 a sharing turned on while the share still runs does not count: the first one after the share''s end gives the feat'
New-CompanionPair; $gp = $w.Apply($p, 'A', 'Outflank', 3); $null = $m.ForeignAdd('Outflank', 'level-up'); $w.Expire($gp)
Check ($p.Count('Outflank') -eq 1 -and $p.Facts[0].Source -ceq 'companion') 'KI09C3 a feat the master learns by level-up during the pet''s share is the pet''s as soon as that share ends'
$w = New-Object TacticianModel.World; $m = $w.Add('M'); $p = $w.Add('P'); $m.Pet = $p; $p.Master = $m; $gp = $w.Apply($p, 'A', 'Outflank', 3); $null = $m.ForeignAdd('Outflank', 'level-up'); $w.Expire($gp)
Check ($m.Has('Outflank') -and -not $p.Has('Outflank')) 'KI09C3 a master without companion sharing passes nothing on'
# R3.1 (Pro's third review): what the share's end grants the pet is an ordinary feature that no temporary source of the master retires,
# so only a feat the master holds lastingly (a level-up pick or class feature) entitles it. Natively a master's temporary grant that
# arrives while the companion source is already on gives the pet nothing (the first case), and the share must not change that.
New-CompanionPair; $v = $m.NativeAddLogic('Outflank', 'Vanguard'); $m.NativeRemove($v)
Check (-not $p.Has('Outflank')) 'R3.1 native control: a temporary grant to the master alone gives the pet nothing'
New-CompanionPair; $gp = $w.Apply($p, 'A', 'Outflank', 3); $v = $m.NativeAddLogic('Outflank', 'Vanguard')
$w.Expire($gp); Check (-not $p.Has('Outflank') -and $m.Has('Outflank')) 'R3.1 the pet share ends during the master''s temporary grant: no pet feat, and the master keeps its own'
$m.NativeRemove($v); Check (-not $p.Has('Outflank') -and -not $m.Has('Outflank')) 'R3.1 the pet has no stale feat after both sources end'
New-CompanionPair; $v = $m.NativeAddLogic('Outflank', 'Vanguard'); $gp = $w.Apply($p, 'A', 'Outflank', 3); $w.Expire($gp); $m.NativeRemove($v)
Check (-not $p.Has('Outflank')) 'R3.1 the same with the temporary grant before the share'
New-CompanionPair; $gp = $w.Apply($p, 'A', 'Outflank', 3); $item = New-Object TacticianModel.NativeCapture($m, 'Outflank'); $w.Expire($gp); $item.End()
Check (-not $p.Has('Outflank') -and -not $m.Has('Outflank')) 'R3.1 a temporary AddFacts grant (an item or buff; its fact is in the feature collection) leaves the pet nothing'
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 9); $gp = $w.Apply($p, 'A', 'Outflank', 3); $v = $m.NativeAddLogic('Outflank', 'Vanguard')
$w.Expire($gp); $w.Expire($gm); $m.NativeRemove($v); Check (-not $p.Has('Outflank') -and -not $m.Has('Outflank')) 'R3.1 a share and a temporary grant together on the master leave the pet nothing'
New-CompanionPair; $gp = $w.Apply($p, 'A', 'Outflank', 3); $gp2 = $w.Apply($p, 'C', 'Outflank', 6); $v = $m.NativeAddLogic('Outflank', 'Vanguard')
$w.Expire($gp); Check ($p.Count('Outflank') -eq 1 -and $gp2.Holder.Created -ne $null) 'R3.1 an overlapping second share keeps the pet''s feat'
$w.Expire($gp2); $m.NativeRemove($v); Check (-not $p.Has('Outflank')) 'R3.1 nothing remains after the overlapping share and the temporary grant'
New-CompanionPair; $null = $m.NativeAdd('Outflank', 'level-up'); $gp = $w.Apply($p, 'A', 'Outflank', 3); $v = $m.NativeAddLogic('Outflank', 'Vanguard')
$w.Expire($gp); $m.NativeRemove($v); Check ($p.Count('Outflank') -eq 1 -and $p.Facts[0].Source -ceq 'companion') 'R3.1 control, a trained master also under a temporary grant: the pet keeps the native feat'
New-CompanionPair; $own = $p.NativeAdd('Outflank', 'level-up'); $gp = $w.Apply($p, 'A', 'Outflank', 3); $v = $m.NativeAddLogic('Outflank', 'Vanguard')
$w.Expire($gp); $m.NativeRemove($v); Check ($p.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($p.Facts[0], $own)) 'R3.1 control, a pet-owned feat is untouched'
New-CompanionPair; $relay = $p.NativeAddLogic('Outflank', 'Vanguard'); $gp = $w.Apply($p, 'A', 'Outflank', 3); $w.Expire($gp)
Check ($p.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($p.Facts[0], $relay)) 'R3.1 control, the pet''s own paid native relay outlasts the share'
$p.NativeRemove($relay); Check (-not $p.Has('Outflank')) 'R3.1 control, and ends with its own source'
New-CompanionPair -Off; $v = $m.NativeAddLogic('Outflank', 'Vanguard'); $s.TurnOn(); $copy = $p.Facts[0]; $gp = $w.Apply($p, 'A', 'Outflank', 3); $w.Expire($gp)
Check ($p.Count('Outflank') -eq 1 -and [object]::ReferenceEquals($p.Facts[0], $copy)) 'R3.1 control, what a genuine native activation copied from a temporary grant stays native (never ours to remove)'
# A native activation the pet's share suppressed while the master held only a temporary grant: natively the pet would have kept that copy
# until the source turned off, with no link to the grant. Nothing of a matching lifetime can be owed, so the pet gets nothing from us and
# the native source decides again when it is next turned on.
New-CompanionPair -Off; $v = $m.NativeAddLogic('Outflank', 'Vanguard'); $gp = $w.Apply($p, 'A', 'Outflank', 3); $s.TurnOn(); $w.Expire($gp)
Check (-not $p.Has('Outflank') -and $m.Has('Outflank')) 'R3.1 limit, an activation suppressed during a temporary-only grant: the pet receives nothing when its share ends'
$s.TurnOff(); $s.TurnOn(); Check ($p.Count('Outflank') -eq 1 -and $p.Facts[0].Source -ceq 'companion') 'R3.1 limit, and the native source copies again, natively, at its next activation'
# A master's own add-if-absent source skipped while the share existed: when the share ends the master holds its temporary grant again.
# No native companion activation happened, so the pet receives nothing.
New-CompanionPair; $gm = $w.Apply($m, 'B', 'Outflank', 7); $temp = New-Object TacticianModel.TemporaryFeat($m, 'Outflank'); $temp.Activate(); $gp = $w.Apply($p, 'A', 'Outflank', 3)
$w.Expire($gp); Check (-not $p.Has('Outflank')) 'F1 deferred source: nothing while the master''s only fact is the share''s'
$w.Expire($gm); Check ($temp.Applied -ne $null -and $m.Has('Outflank') -and -not $p.Has('Outflank')) 'R3.1 deferred source: the master''s own temporary source is granted; the pet receives nothing from it'
$temp.Deactivate(); Check (-not $m.Has('Outflank') -and -not $p.Has('Outflank')) 'R3.1 deferred source: nothing remains on either after the temporary source ends'
# A recipient that is dead, being destroyed or out of the game state receives no reconciled grant.
$w = New-Object TacticianModel.World; $u = $w.Add('R')
$g = $w.Apply($u, 'A', 'Outflank', 3)
$temp = New-Object TacticianModel.TemporaryFeat($u, 'Outflank'); $temp.Activate()
$u.Present = $false
$w.Expire($g)
Check (-not $u.Has('Outflank') -and $temp.Applied -eq $null -and $g.Holder.Reconciled -eq 0) 'R3 a recipient that is no longer present (dead, destroyed or disposed, or outside the game state) is not reconciled'
# A same-feat recast over a skipped source: no gap and no reconciliation until the last share ends.
$w = New-Object TacticianModel.World; $u = $w.Add('R')
$null = $w.Cast('A', 'Outflank', 3, [TacticianModel.Unit[]]@($u), $null)
$temp = New-Object TacticianModel.TemporaryFeat($u, 'Outflank'); $temp.Activate()
$null = $w.Cast('A', 'Outflank', 3, [TacticianModel.Unit[]]@($u), $null)
Check ($temp.Applied -eq $null -and $u.Count('Outflank') -eq 1 -and $u.Removals -eq 0) 'R3 a same-feat recast over a skipped AddTemporaryFeat keeps the share''s fact continuous'
$w.Expire($u.Grants[0])
Check ($u.Count('Outflank') -eq 1 -and $temp.Applied -ne $null) 'R3 the last share''s end hands the entitlement to the still-active AddTemporaryFeat'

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
