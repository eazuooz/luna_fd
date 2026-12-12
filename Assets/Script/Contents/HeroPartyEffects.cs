using System.Collections.Generic;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>Non-stacking party auras remain active until the last living source leaves.</summary>
    public static class HeroPartyEffects
    {
        private static readonly HashSet<HeroUnitLogic> mSources = new HashSet<HeroUnitLogic>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            mSources.Clear();
        }
        public static void Register(HeroUnitLogic source)
        {
            mSources.Add(source);
            Refresh();
        }
        public static void Unregister(HeroUnitLogic source)
        {
            mSources.Remove(source);
            Refresh();
        }
        public static bool Has<T>(EUltState rank, int roundID) where T : HeroUnitLogic
        {
            foreach (HeroUnitLogic source in mSources)
            {
                if (source == null || !(source is T) || !source.IsRankReady || !source.isActiveAndEnabled || source.Data == null
                    || source.Data.RoundID != roundID)
                {
                    continue;
                }

                HeroUnitLogic status = source;
                if (status != null && status.UnitSide == EUnitSide.Allied && LunaCombat.IsInCombat(status) && status.ultState >= rank)
                {
                    return true;
                }
            }
            return false;
        }
        public static float DamageReductionForRound(int roundID) => Has<Dren>(EUltState.ULT1, roundID) ? 0.1f : 0f;
        public static float GoldBonusForRound(int roundID) => Has<Goldy>(EUltState.ULT2, roundID) ? 10f : Has<Goldy>(EUltState.ULT1, roundID) ? 9f
            : Has<Goldy>(EUltState.STAR5, roundID) ? 8f : Has<Goldy>(EUltState.STAR3, roundID) ? 7f : Has<Goldy>(EUltState.STAR1, roundID) ? 6f : 0f;
        public static void Refresh()
        {
            mSources.RemoveWhere(source => source == null);
        }
    }
}
