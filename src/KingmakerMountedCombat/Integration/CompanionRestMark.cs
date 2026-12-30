using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Mechanics.Components.Fixers;

namespace KingmakerMountedCombat.Integration
{
    /// <summary>
    /// A party rest brings back a finally dead companion only if it carries the game's mark for it
    /// (UnitState.ResurrectOnRest). The native AddResurrectOnRest gives that mark once, when the unit
    /// is created, and the save keeps it. A Horse or Riding Dog that was created before its blueprint
    /// had the component was saved without the mark. The game runs this fixer once for each such saved
    /// unit and remembers that by the component's name; a new unit is noted as fixed when it is made.
    /// It gives the mark and nothing else: a dead companion stays dead until the next real rest.
    /// </summary>
    public sealed class CompanionRestMark : FixUnitOnPostLoad
    {
        public override void OnPostLoad(UnitDescriptor unit)
        {
            if (!unit.State.ResurrectOnRest) unit.State.ResurrectOnRest.Retain();
        }
    }
}
