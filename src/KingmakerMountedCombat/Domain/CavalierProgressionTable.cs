using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // Cavalier charter revision 1 (docs/missions/cavalier/Kingmaker-Cavalier-Charter.md), "Level contract" and "Shared rules
    // for all six orders". The table is plain data with no game type, so the component tests check every level and the
    // blueprint builder binds exactly what it says.
    internal enum CavalierPath { Base, Gendarme }

    internal enum CavalierOrder { Sword, Lion, Cockatrice, Shroud, Paw, Flame }

    // The Kingmaker skills the charter names. The integration maps each to its native StatType.
    internal enum CavalierSkill { Athletics, Mobility, Persuasion, LoreReligion, KnowledgeWorld, LoreNature }

    internal enum CavalierSave { Good, Poor }

    // Every grant of the level table. Implemented grants are bound into the class progression; the others keep a reserved
    // identity (CavalierBlueprintIds) and appear nowhere a player can see until the sprint that implements them.
    internal enum CavalierGrant
    {
        Proficiencies,
        OrderSelection,
        MountBond,
        Challenge,
        TacticianSelection,
        GendarmeCombatPick,
        BaseCombatPick,
        OrderAbility,
        CavaliersCharge,
        Banner,
        GreaterTactician,
        MightyCharge,
        DemandingChallenge,
        GreaterBanner,
        MasterTactician,
        SupremeCharge,
        TransfixingCharge
    }

    internal static class CavalierProgressionTable
    {
        internal const int MaximumLevel = 20;
        internal const int HitDie = 10;
        internal const int SkillRanksPerLevel = 4;
        internal const int OrderSelectionLevel = 1;

        internal static readonly CavalierSkill[] BaseClassSkills = { CavalierSkill.Athletics, CavalierSkill.Mobility, CavalierSkill.Persuasion };
        internal static readonly CavalierOrder[] Orders =
            { CavalierOrder.Sword, CavalierOrder.Lion, CavalierOrder.Cockatrice, CavalierOrder.Shroud, CavalierOrder.Paw, CavalierOrder.Flame };
        internal static readonly int[] OrderAbilityLevels = { 2, 8, 15 };
        internal static readonly int[] BaseCombatPickLevels = { 6, 12, 18 };
        internal static readonly int[] GendarmeCombatPickLevels = { 1, 3, 6, 9, 12, 15, 18, 20 };
        internal static readonly int[] TacticianSelectionLevels = { 1, 9, 17 };

        // The grants implemented so far. Sprint 01: proficiencies, the order choice, the mount bond (through the order) and
        // the base combat picks; everything else keeps its reservation.
        internal static readonly CavalierGrant[] ImplementedGrants =
            { CavalierGrant.Proficiencies, CavalierGrant.OrderSelection, CavalierGrant.MountBond, CavalierGrant.BaseCombatPick, CavalierGrant.Challenge, CavalierGrant.CavaliersCharge, CavalierGrant.DemandingChallenge,
              CavalierGrant.TacticianSelection, CavalierGrant.GreaterTactician, CavalierGrant.MasterTactician,
              CavalierGrant.Banner, CavalierGrant.GreaterBanner, CavalierGrant.MightyCharge, CavalierGrant.SupremeCharge,
              CavalierGrant.GendarmeCombatPick, CavalierGrant.TransfixingCharge };

        // A grant the class progression does not hold itself: the mount bond is each order's own level 1 choice, so the order is
        // resolved before the companion.
        internal static bool RealizedThroughOrder(CavalierGrant grant) => grant == CavalierGrant.MountBond;

        internal static bool IsImplemented(CavalierGrant grant) => Array.IndexOf(ImplementedGrants, grant) >= 0;

        // A grant row the class progression does not bind again: the Challenge feature is granted once at level 1 and each later
        // Challenge row is a use increase the native resource formula derives from the Cavalier class level.
        // Likewise the Banner rows at 10, 15 and 20: the level 5 feature reads the strength from the source's Cavalier level.
        internal static bool RealizedThroughResource(CavalierGrant grant, int level) => (grant == CavalierGrant.Challenge && level > 1) || (grant == CavalierGrant.Banner && level > 5);

        internal static void RequireLevel(int level)
        {
            if (level < 1 || level > MaximumLevel) throw new ArgumentOutOfRangeException(nameof(level), level, "Cavalier levels are 1 to 20.");
        }

        // Full base attack bonus; good Fortitude; poor Reflex and Will.
        internal static int BaseAttackBonus(int level) { RequireLevel(level); return level; }
        internal static int GoodSave(int level) { RequireLevel(level); return 2 + level / 2; }
        internal static int PoorSave(int level) { RequireLevel(level); return level / 3; }
        internal static CavalierSave Fortitude => CavalierSave.Good;
        internal static CavalierSave Reflex => CavalierSave.Poor;
        internal static CavalierSave Will => CavalierSave.Poor;
        internal static int Save(CavalierSave kind, int level) => kind == CavalierSave.Good ? GoodSave(level) : PoorSave(level);

        // B = 1 + floor(L / 4).
        internal static int OrderBonus(int level) { RequireLevel(level); return 1 + level / 4; }

        // Challenge uses per day: 1 + floor((L - 1) / 3), seven at 19.
        internal static int ChallengeUsesPerDay(int level) { RequireLevel(level); return 1 + (level - 1) / 3; }

        internal static IReadOnlyList<CavalierSkill> OrderClassSkills(CavalierOrder order)
        {
            switch (order)
            {
                case CavalierOrder.Sword: return new[] { CavalierSkill.LoreReligion };
                case CavalierOrder.Lion: return new[] { CavalierSkill.KnowledgeWorld };
                case CavalierOrder.Cockatrice: return new CavalierSkill[0];
                case CavalierOrder.Shroud: return new[] { CavalierSkill.LoreReligion };
                case CavalierOrder.Paw: return new[] { CavalierSkill.LoreNature };
                case CavalierOrder.Flame: return new[] { CavalierSkill.KnowledgeWorld, CavalierSkill.LoreNature };
                default: throw new ArgumentOutOfRangeException(nameof(order), order, "Unknown Cavalier order.");
            }
        }

        // The full charter level table for one path, implemented or not. A grant listed twice at one level is two grants.
        internal static IReadOnlyList<CavalierGrant> Grants(CavalierPath path, int level)
        {
            RequireLevel(level);
            var grants = new List<CavalierGrant>();
            if (level == 1) { grants.Add(CavalierGrant.Proficiencies); grants.Add(CavalierGrant.OrderSelection); grants.Add(CavalierGrant.MountBond); }
            if (ChallengeUsesPerDay(level) != (level == 1 ? 0 : ChallengeUsesPerDay(level - 1))) grants.Add(CavalierGrant.Challenge);
            if (Array.IndexOf(OrderAbilityLevels, level) >= 0) grants.Add(CavalierGrant.OrderAbility);
            if (level == 3) grants.Add(CavalierGrant.CavaliersCharge);
            if (level == 5 || level == 10 || level == 15 || level == 20) grants.Add(CavalierGrant.Banner);
            if (level == 11) grants.Add(CavalierGrant.MightyCharge);
            if (level == 12) grants.Add(CavalierGrant.DemandingChallenge);
            if (level == 14) grants.Add(CavalierGrant.GreaterBanner);
            if (path == CavalierPath.Base)
            {
                if (Array.IndexOf(TacticianSelectionLevels, level) >= 0)
                    grants.Add(level == 1 ? CavalierGrant.TacticianSelection : level == 9 ? CavalierGrant.GreaterTactician : CavalierGrant.MasterTactician);
                if (Array.IndexOf(BaseCombatPickLevels, level) >= 0) grants.Add(CavalierGrant.BaseCombatPick);
                if (level == 20) grants.Add(CavalierGrant.SupremeCharge);
            }
            else
            {
                if (Array.IndexOf(GendarmeCombatPickLevels, level) >= 0) grants.Add(CavalierGrant.GendarmeCombatPick);
                if (level == 20) grants.Add(CavalierGrant.TransfixingCharge);
            }
            return grants;
        }

        // Only the implemented grants: what the class progression binds at this level, and what it becomes under the gendarme archetype.
        internal static IReadOnlyList<CavalierGrant> BoundGrants(int level) => BoundGrants(CavalierPath.Base, level);
        internal static IReadOnlyList<CavalierGrant> BoundGrants(CavalierPath path, int level) => Grants(path, level).Where(grant => IsImplemented(grant) && !RealizedThroughOrder(grant) && !RealizedThroughResource(grant, level)).ToArray();
    }

    // Order of the Paw is the one order with an entry rule: the native halfling race, decided by the stable race fact (a
    // Reduce Person on a human changes size, never race). No order is open to an animal companion.
    internal static class CavalierOrderPolicy
    {
        internal static bool RequiresHalfling(CavalierOrder order) => order == CavalierOrder.Paw;

        internal static bool MaySelect(CavalierOrder order, bool isHalflingByRace, bool isPet, bool hasAnyOrder)
        {
            if (isPet || hasAnyOrder) return false;
            return !RequiresHalfling(order) || isHalflingByRace;
        }
    }

    // A pet never takes Cavalier levels, however it is levelled (the native companion rank or Call of the Wild's level-up).
    internal static class CavalierClassEligibility
    {
        internal static bool MayTakeLevel(bool isPet) => !isPet;
    }
}
